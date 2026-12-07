using System.Collections.Generic;
using System.Linq;
using DungeonMaster.Core.Hex;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonMaster.Game.Unity.Map
{
    /// <summary>
    /// 3D-доска: каждый кадр рисует состояние <see cref="MapViewModel"/> на столе (плоскость XZ) —
    /// клетки-плитки, проходы, фишки логова/ловушек/отряда и полупрозрачные подсветки.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        private const float TileHeight = 0.18f;
        private const float TileScale = 0.94f;
        private const float OverlayLift = 0.012f;
        private const float TableSize = 80f;
        private const float TableThickness = 0.4f;

        // Подсветки смешиваются в линейном цветовом пространстве и выглядят плотнее, чем их альфа: держим её низкой.
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private static readonly Color TableColor = new Color(0.27f, 0.17f, 0.11f);
        private static readonly Color FrontierColor = new Color(1f, 1f, 1f, 0.025f);
        private static readonly Color CellColor = new Color(0.42f, 0.39f, 0.36f);
        private static readonly Color PassageColor = new Color(0.78f, 0.66f, 0.46f);
        private static readonly Color LairColor = new Color(0.42f, 0.2f, 0.55f);
        private static readonly Color LairCore = new Color(0.95f, 0.78f, 0.25f);
        private static readonly Color TrapColor = new Color(0.85f, 0.2f, 0.18f);
        private static readonly Color HighlightColor = new Color(0.3f, 0.85f, 0.4f, 0.18f);
        private static readonly Color HoverColor = new Color(0.3f, 0.85f, 0.4f, 0.4f);
        private static readonly Color GhostColor = new Color(0.78f, 0.66f, 0.46f, 0.6f);
        private static readonly Color SpawnColor = new Color(1f, 0.5f, 0.08f, 0.3f);
        private static readonly Color PartyColor = new Color(0.98f, 0.9f, 0.3f);

        [SerializeField]
        [Tooltip("Непрозрачный материал (URP Lit): стол, плитки, фишки.")]
        private Material litMaterial;

        [SerializeField]
        [Tooltip("Полупрозрачный материал (URP Unlit Transparent): подсветки.")]
        private Material overlayMaterial;

        private readonly Dictionary<Color, MaterialPropertyBlock> blocks = new Dictionary<Color, MaterialPropertyBlock>();
        private MaterialPropertyBlock spawnBlock;
        private Mesh prism;
        private Mesh flat;
        private Mesh cube;
        private Mesh cylinder;

        public MapViewModel Model { get; private set; }

        public Material LitMaterial => litMaterial;

        public Material OverlayMaterial => overlayMaterial;

        public void Bind(MapViewModel model) => Model = model;

        private void Awake()
        {
            prism = HexMeshes.CreatePrism();
            flat = HexMeshes.CreateFlat();
            cube = BuiltinMesh(PrimitiveType.Cube);
            cylinder = BuiltinMesh(PrimitiveType.Cylinder);
        }

        private void OnDestroy()
        {
            Destroy(prism);
            Destroy(flat);
        }

        private void LateUpdate()
        {
            if (litMaterial == null || overlayMaterial == null)
            {
                return;
            }

            DrawLit(cube, Matrix4x4.TRS(
                new Vector3(0f, -TableThickness / 2f, 0f), Quaternion.identity,
                new Vector3(TableSize, TableThickness, TableSize)), TableColor);

            var map = Model?.Map;
            if (map == null)
            {
                return;
            }

            foreach (var coord in map.GetFrontier())
            {
                DrawOverlay(flat, HexMatrix(coord, OverlayLift, TileScale), FrontierColor);
            }

            foreach (var cell in map.Cells)
            {
                var center = HexWorld.ToWorld(cell.Coord);
                DrawLit(prism, Matrix4x4.TRS(center, Quaternion.identity, new Vector3(TileScale, TileHeight, TileScale)),
                    cell.IsLair ? LairColor : CellColor);
                DrawPassages(center, cell.Exits, false);

                if (cell.IsLair)
                {
                    DrawToken(center, 0.3f, 0.35f, LairCore);
                }

                if (Model.ShowsTrap(cell))
                {
                    DrawToken(center, 0.24f, 0.12f, TrapColor);
                }
            }

            // Кандидаты на вход отряда мягко пульсируют (своя MaterialPropertyBlock: цвет меняется каждый кадр).
            spawnBlock ??= new MaterialPropertyBlock();
            var spawnColor = SpawnColor;
            spawnColor.a *= 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f);
            spawnBlock.SetColor(BaseColorId, spawnColor);
            foreach (var coord in Model.SpawnCandidates)
            {
                DrawOverlay(flat, HexMatrix(coord, SurfaceHeight(coord) + OverlayLift * 2f, TileScale), spawnBlock);
            }

            foreach (var coord in Model.Highlights)
            {
                DrawOverlay(flat, HexMatrix(coord, SurfaceHeight(coord) + OverlayLift * 3f, TileScale), HighlightColor);
            }

            var hover = Model.Hover;
            if (hover.HasValue && Model.Highlights.Contains(hover.Value))
            {
                DrawOverlay(flat, HexMatrix(hover.Value, SurfaceHeight(hover.Value) + OverlayLift * 4f, TileScale), HoverColor);
                if (Model.GhostExits.HasValue)
                {
                    DrawPassages(HexWorld.ToWorld(hover.Value, SurfaceHeight(hover.Value) - TileHeight), Model.GhostExits.Value, true);
                }
            }

            if (Model.PartyPosition.HasValue)
            {
                var center = HexWorld.ToWorld(Model.PartyPosition.Value);
                DrawToken(center, 0.34f, 0.7f, PartyColor);
            }
        }

        private float SurfaceHeight(HexCoord coord)
        {
            return Model.Map.TryGetCell(coord, out _) ? TileHeight : 0f;
        }

        private void DrawPassages(Vector3 center, HexEdges exits, bool ghost)
        {
            const float width = 0.3f;
            const float height = 0.04f;
            var top = center + Vector3.up * (TileHeight + height / 2f);
            foreach (var direction in exits.Directions())
            {
                var offset = HexWorld.EdgeOffset(direction, TileScale);
                var matrix = Matrix4x4.TRS(top + offset / 2f, Quaternion.LookRotation(offset),
                    new Vector3(width, height, offset.magnitude));
                if (ghost)
                {
                    DrawOverlay(cube, matrix, GhostColor);
                }
                else
                {
                    DrawLit(cube, matrix, PassageColor);
                }
            }

            var hub = Matrix4x4.TRS(top, Quaternion.identity, new Vector3(width, height / 2f, width));
            if (ghost)
            {
                DrawOverlay(cylinder, hub, GhostColor);
            }
            else
            {
                DrawLit(cylinder, hub, PassageColor);
            }
        }

        /// <summary>Фишка-цилиндр, стоящая на плитке.</summary>
        private void DrawToken(Vector3 center, float radius, float height, Color color)
        {
            var position = center + Vector3.up * (TileHeight + height / 2f);
            DrawLit(cylinder, Matrix4x4.TRS(position, Quaternion.identity, new Vector3(radius * 2f, height / 2f, radius * 2f)), color);
        }

        private static Matrix4x4 HexMatrix(HexCoord coord, float height, float scale)
        {
            return Matrix4x4.TRS(HexWorld.ToWorld(coord, height), Quaternion.identity, new Vector3(scale, 1f, scale));
        }

        private void DrawLit(Mesh mesh, Matrix4x4 matrix, Color color)
        {
            var parameters = new RenderParams(litMaterial)
            {
                matProps = Block(color),
                shadowCastingMode = ShadowCastingMode.On,
                receiveShadows = true,
            };
            Graphics.RenderMesh(parameters, mesh, 0, matrix);
        }

        private void DrawOverlay(Mesh mesh, Matrix4x4 matrix, Color color) => DrawOverlay(mesh, matrix, Block(color));

        private void DrawOverlay(Mesh mesh, Matrix4x4 matrix, MaterialPropertyBlock block)
        {
            var parameters = new RenderParams(overlayMaterial)
            {
                matProps = block,
                shadowCastingMode = ShadowCastingMode.Off,
            };
            Graphics.RenderMesh(parameters, mesh, 0, matrix);
        }

        private MaterialPropertyBlock Block(Color color)
        {
            if (!blocks.TryGetValue(color, out var block))
            {
                block = new MaterialPropertyBlock();
                block.SetColor(BaseColorId, color);
                blocks[color] = block;
            }

            return block;
        }

        private static Mesh BuiltinMesh(PrimitiveType type)
        {
            var primitive = GameObject.CreatePrimitive(type);
            var mesh = primitive.GetComponent<MeshFilter>().sharedMesh;
            Destroy(primitive);
            return mesh;
        }
    }
}
