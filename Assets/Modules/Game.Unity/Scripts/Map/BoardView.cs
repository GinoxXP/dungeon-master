using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using DungeonMaster.Core.Hex;
using DungeonMaster.Game.Unity.Presentation;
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
        // Пешки стоят по кругу вне фишки ловушки (радиус 0,24) в центре гекса.
        private const float PawnRingRadius = 0.45f;
        private const float PawnBaseRadius = 0.16f;
        private const float PawnBaseHeight = 0.07f;
        private const float PawnBodyRadius = 0.085f;
        private const float PawnBodyHeight = 0.42f;
        private const float PawnHeadRadius = 0.125f;
        private const float PawnHopHeight = 0.3f;
        private const float PawnFallDuration = 0.5f;
        // Пешка игрока (босса) крупнее героев и стоит в центре логова на сокровище.
        private const float BossScale = 1.4f;
        private const float HoardHeight = 0.1f;
        private const float HitDuration = 0.25f;
        private static readonly Color BossColor = new Color(0.55f, 0.08f, 0.12f);
        private static readonly Color CrownColor = new Color(0.98f, 0.8f, 0.25f);

        private readonly Dictionary<int, PawnVisual> pawnVisuals = new Dictionary<int, PawnVisual>();
        private readonly BossVisual boss = new BossVisual();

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
        private Mesh sphere;

        public MapViewModel Model { get; private set; }

        public Material LitMaterial => litMaterial;

        public Material OverlayMaterial => overlayMaterial;

        public void Bind(MapViewModel model)
        {
            if (Model != null)
            {
                Model.BossDamaged -= OnBossDamaged;
            }

            Model = model;
            boss.Reset();
            if (Model != null)
            {
                Model.BossDamaged += OnBossDamaged;
            }
        }

        /// <summary>Точка над головой пешки героя (с учётом анимации шага); null — пешки нет на доске.</summary>
        public Vector3? HeroHeadWorldPosition(int heroId)
        {
            if (!pawnVisuals.TryGetValue(heroId, out var pawn))
            {
                return null;
            }

            var height = TileHeight + pawn.Hop + (1f - pawn.Fall) * (PawnBaseHeight + PawnBodyHeight + PawnHeadRadius * 2.4f)
                + pawn.Fall * PawnHeadRadius * 3f;
            return pawn.Position + Vector3.up * height;
        }

        /// <summary>Точка над головой пешки игрока (для всплывающих чисел урона); null — карты нет.</summary>
        public Vector3? BossHeadWorldPosition
        {
            get
            {
                var coord = Model?.BossCoord;
                if (!coord.HasValue)
                {
                    return null;
                }

                var height = TileHeight + HoardHeight + (PawnBaseHeight + PawnBodyHeight + PawnHeadRadius * 2.4f) * BossScale;
                return HexWorld.ToWorld(coord.Value) + Vector3.up * height;
            }
        }

        private void Awake()
        {
            prism = HexMeshes.CreatePrism();
            flat = HexMeshes.CreateFlat();
            cube = BuiltinMesh(PrimitiveType.Cube);
            cylinder = BuiltinMesh(PrimitiveType.Cylinder);
            sphere = BuiltinMesh(PrimitiveType.Sphere);
        }

        private void OnDestroy()
        {
            foreach (var pawn in pawnVisuals.Values)
            {
                pawn.Kill();
            }

            pawnVisuals.Clear();
            Bind(null);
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
                    // Сокровищница — низкий золотой постамент, на котором стоит пешка игрока.
                    DrawToken(center, 0.3f, HoardHeight, LairCore);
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

            SyncPawns();
            foreach (var pawn in pawnVisuals.Values)
            {
                DrawPawn(pawn);
            }

            DrawBoss();
        }

        private void OnBossDamaged(int damage)
        {
            // Удар: пешка вздрагивает в случайную сторону и вспыхивает светлым.
            boss.HitTween?.Kill();
            var direction = Random.insideUnitCircle.normalized;
            var push = new Vector3(direction.x, 0f, direction.y) * 0.08f;
            boss.Shake = Vector3.zero;
            boss.Flash = 1f;
            boss.HitTween = DOTween.Sequence()
                .Join(DOTween.Punch(() => boss.Shake, v => boss.Shake = v, push, HitDuration, 12, 0.6f))
                .Join(DOTween.To(() => boss.Flash, f => boss.Flash = f, 0f, HitDuration).SetEase(Ease.OutQuad))
                .SetUpdate(true);
        }

        private void DrawBoss()
        {
            var coord = Model.BossCoord;
            if (!coord.HasValue)
            {
                return;
            }

            if (Model.IsBossDead && !boss.IsDead)
            {
                boss.IsDead = true;
                boss.FallTween?.Kill();
                boss.FallTween = DOTween.To(() => boss.Fall, f => boss.Fall = f, 1f, PawnFallDuration)
                    .SetEase(Ease.OutBounce)
                    .SetUpdate(true);
            }
            else if (!Model.IsBossDead && boss.IsDead)
            {
                boss.Reset();
            }

            var color = Color.Lerp(BossColor, Color.white, boss.Flash * 0.6f);
            if (boss.IsDead)
            {
                color = Color.Lerp(color, Color.black, 0.45f);
            }

            var position = HexWorld.ToWorld(coord.Value) + Vector3.up * HoardHeight + boss.Shake;
            var root = DrawPawnShape(position, 0f, boss.Fall, Vector3.right, color, BossScale);

            // Корона: золотой обруч на голове.
            var crownY = PawnBaseHeight + PawnBodyHeight + PawnHeadRadius * 1.5f;
            DrawLit(cylinder, root * Matrix4x4.TRS(new Vector3(0f, crownY, 0f), Quaternion.identity,
                new Vector3(PawnHeadRadius * 1.7f, 0.04f, PawnHeadRadius * 1.7f)), CrownColor);
        }

        /// <summary>
        /// Сверяет анимируемые пешки с моделью: новые ставит на место, сменившие гекс плавно переводит,
        /// погибших роняет. Модель меняется дискретно (по событиям журнала), анимация живёт только здесь.
        /// </summary>
        private void SyncPawns()
        {
            var pawns = Model.Pawns;
            foreach (var id in pawnVisuals.Keys.ToList())
            {
                if (!pawns.Any(p => p.HeroId == id))
                {
                    pawnVisuals[id].Kill();
                    pawnVisuals.Remove(id);
                }
            }

            foreach (var pawn in pawns)
            {
                var offset = SlotOffset(pawn.Slot, pawns.Count);
                if (!pawnVisuals.TryGetValue(pawn.HeroId, out var visual))
                {
                    visual = new PawnVisual
                    {
                        Slot = pawn.Slot,
                        Coord = pawn.Coord,
                        Position = HexWorld.ToWorld(pawn.Coord) + offset,
                    };
                    pawnVisuals[pawn.HeroId] = visual;
                }

                if (visual.Coord != pawn.Coord)
                {
                    visual.Coord = pawn.Coord;
                    MovePawn(visual, HexWorld.ToWorld(pawn.Coord) + offset, Model.MoveDuration);
                }

                if (pawn.IsDead && !visual.IsDead)
                {
                    visual.IsDead = true;
                    DropPawn(visual, offset, Model.MoveDuration > 0f ? PawnFallDuration : 0f);
                }
            }
        }

        private static void MovePawn(PawnVisual visual, Vector3 target, float duration)
        {
            visual.Move?.Kill();
            visual.Hop = 0f;
            if (duration <= 0f)
            {
                visual.Position = target;
                return;
            }

            // Пешку переставляют рукой: плавно по прямой с небольшим подскоком посередине пути.
            var from = visual.Position;
            visual.Move = DOTween.To(() => 0f, t =>
                {
                    visual.Position = Vector3.LerpUnclamped(from, target, t);
                    visual.Hop = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * PawnHopHeight;
                }, 1f, duration)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true);
        }

        private static void DropPawn(PawnVisual visual, Vector3 offset, float duration)
        {
            // Пешка стоит у края гекса, поэтому падает вбок (по касательной к кругу пешек) — чтобы лежать на своём гексе.
            visual.FallAxis = offset.sqrMagnitude > 0.0001f ? offset.normalized : Vector3.forward;
            visual.FallTween?.Kill();
            if (duration <= 0f)
            {
                visual.Fall = 1f;
                return;
            }

            visual.FallTween = DOTween.To(() => visual.Fall, f => visual.Fall = f, 1f, duration)
                .SetEase(Ease.OutBounce)
                .SetUpdate(true);
        }

        /// <summary>
        /// Смещение пешки от центра гекса: пешки отряда стоят по кругу, не друг в друге и не на фишке ловушки
        /// (поэтому даже одиночная пешка сдвинута от центра).
        /// </summary>
        private static Vector3 SlotOffset(int slot, int count)
        {
            var angle = Mathf.PI / 4f + slot * 2f * Mathf.PI / Mathf.Max(1, count);
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * PawnRingRadius;
        }

        private void DrawPawn(PawnVisual pawn)
        {
            var color = HeroColors.ForSlot(pawn.Slot);
            if (pawn.IsDead)
            {
                color = Color.Lerp(color, Color.black, 0.45f);
            }

            DrawPawnShape(pawn.Position, pawn.Hop, pawn.Fall, pawn.FallAxis, color, 1f);
        }

        /// <summary>
        /// Пешка: основание, тело и голова; падая, поворачивается вокруг основания.
        /// Возвращает матрицу основания пешки (в её масштабе) — для украшений вроде короны.
        /// </summary>
        private Matrix4x4 DrawPawnShape(Vector3 position, float hop, float fall, Vector3 fallAxis, Color color, float scale)
        {
            // Лежащую пешку чуть приподнимаем, чтобы голова не проваливалась в плитку.
            var pivot = position + Vector3.up * (TileHeight + hop + fall * PawnHeadRadius * scale);
            var rotation = Quaternion.AngleAxis(fall * 90f, fallAxis);
            var root = Matrix4x4.TRS(pivot, rotation, Vector3.one * scale);

            DrawLit(cylinder, root * Matrix4x4.TRS(new Vector3(0f, PawnBaseHeight / 2f, 0f), Quaternion.identity,
                new Vector3(PawnBaseRadius * 2f, PawnBaseHeight / 2f, PawnBaseRadius * 2f)), color);
            DrawLit(cylinder, root * Matrix4x4.TRS(new Vector3(0f, PawnBaseHeight + PawnBodyHeight / 2f, 0f), Quaternion.identity,
                new Vector3(PawnBodyRadius * 2f, PawnBodyHeight / 2f, PawnBodyRadius * 2f)), color);
            DrawLit(sphere, root * Matrix4x4.TRS(new Vector3(0f, PawnBaseHeight + PawnBodyHeight + PawnHeadRadius * 0.7f, 0f),
                Quaternion.identity, Vector3.one * (PawnHeadRadius * 2f)), color);
            return root;
        }

        private sealed class BossVisual
        {
            public Vector3 Shake;
            public float Flash;
            public bool IsDead;
            public float Fall;
            public Tween HitTween;
            public Tween FallTween;

            public void Reset()
            {
                HitTween?.Kill();
                FallTween?.Kill();
                Shake = Vector3.zero;
                Flash = 0f;
                IsDead = false;
                Fall = 0f;
            }
        }

        private sealed class PawnVisual
        {
            public int Slot;
            public HexCoord Coord;
            public Vector3 Position;
            public float Hop;
            public bool IsDead;
            public float Fall;
            public Vector3 FallAxis = Vector3.right;
            public Tween Move;
            public Tween FallTween;

            public void Kill()
            {
                Move?.Kill();
                FallTween?.Kill();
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
