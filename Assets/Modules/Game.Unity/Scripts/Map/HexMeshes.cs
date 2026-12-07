using System.Collections.Generic;
using UnityEngine;

namespace DungeonMaster.Game.Unity.Map
{
    /// <summary>Процедурные меши доски: гексагональная призма (y 0..1, радиус 1) и плоский гекс (y = 0).</summary>
    public static class HexMeshes
    {
        public static Mesh CreatePrism()
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            // Верхняя грань.
            AddCap(vertices, normals, triangles, 1f);

            // Боковые грани: по 4 вершины на сторону, чтобы нормали были плоскими.
            for (var i = 0; i < 6; i++)
            {
                var a = HexWorld.CornerOffset(i);
                var b = HexWorld.CornerOffset((i + 1) % 6);
                var normal = ((a + b) * 0.5f).normalized;
                var start = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(b + Vector3.up);
                vertices.Add(a + Vector3.up);
                for (var k = 0; k < 4; k++)
                {
                    normals.Add(normal);
                }

                AddQuad(triangles, start, normal, vertices);
            }

            return Build("HexPrism", vertices, normals, triangles);
        }

        public static Mesh CreateFlat()
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            AddCap(vertices, normals, triangles, 0f);
            return Build("HexFlat", vertices, normals, triangles);
        }

        private static void AddCap(List<Vector3> vertices, List<Vector3> normals, List<int> triangles, float y)
        {
            var center = vertices.Count;
            vertices.Add(new Vector3(0f, y, 0f));
            normals.Add(Vector3.up);
            for (var i = 0; i < 6; i++)
            {
                vertices.Add(HexWorld.CornerOffset(i) + new Vector3(0f, y, 0f));
                normals.Add(Vector3.up);
            }

            for (var i = 0; i < 6; i++)
            {
                var a = center + 1 + i;
                var b = center + 1 + (i + 1) % 6;
                AddTriangleFacing(triangles, vertices, center, a, b, Vector3.up);
            }
        }

        private static void AddQuad(List<int> triangles, int start, Vector3 normal, List<Vector3> vertices)
        {
            AddTriangleFacing(triangles, vertices, start, start + 1, start + 2, normal);
            AddTriangleFacing(triangles, vertices, start, start + 2, start + 3, normal);
        }

        /// <summary>Треугольник с обходом по часовой стрелке, если смотреть со стороны <paramref name="normal"/> (лицевая сторона в Unity).</summary>
        private static void AddTriangleFacing(List<int> triangles, List<Vector3> vertices, int a, int b, int c, Vector3 normal)
        {
            var cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            if (Vector3.Dot(cross, normal) > 0f)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }
            else
            {
                triangles.Add(a);
                triangles.Add(c);
                triangles.Add(b);
            }
        }

        private static Mesh Build(string name, List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
