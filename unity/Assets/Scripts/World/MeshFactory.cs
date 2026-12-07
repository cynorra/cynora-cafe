using System.Collections.Generic;
using UnityEngine;

namespace TarlaKafe.World
{
    /// <summary>Generated meshes that Unity's primitives do not offer: rounded boxes, gable roofs and tapered towers.</summary>
    public static class MeshFactory
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static Mesh RoundedBox(Vector3 size, float radius)
        {
            string key = $"box{size.x:F3},{size.y:F3},{size.z:F3},{radius:F3}";
            if (Cache.TryGetValue(key, out var mesh) && mesh != null) return mesh;

            var half = size * 0.5f;
            radius = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)));
            var inner = half - Vector3.one * radius;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            // axis, u and v with cross(u, v) == axis, so every face winds outward.
            var faces = new[]
            {
                new[] { Vector3.right, Vector3.up, Vector3.forward }, new[] { Vector3.left, Vector3.forward, Vector3.up },
                new[] { Vector3.up, Vector3.forward, Vector3.right }, new[] { Vector3.down, Vector3.right, Vector3.forward },
                new[] { Vector3.forward, Vector3.right, Vector3.up }, new[] { Vector3.back, Vector3.up, Vector3.right }
            };

            foreach (var face in faces)
            {
                var n = face[0];
                var u = face[1];
                var v = face[2];
                float hu = Mathf.Abs(Vector3.Dot(u, half)), hv = Mathf.Abs(Vector3.Dot(v, half)), hn = Mathf.Abs(Vector3.Dot(n, half));
                var us = Steps(hu, radius);
                var vs = Steps(hv, radius);
                int start = vertices.Count;
                foreach (float b in vs)
                {
                    foreach (float a in us)
                    {
                        var p = n * hn + u * a + v * b;
                        var core = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y),
                            Mathf.Clamp(p.z, -inner.z, inner.z));
                        var normal = (p - core).normalized;
                        if (normal == Vector3.zero) normal = n;
                        vertices.Add(core + normal * radius);
                        normals.Add(normal);
                        uvs.Add(new Vector2((a + hu) / (2f * hu), (b + hv) / (2f * hv)));
                    }
                }
                for (int j = 0; j < vs.Length - 1; j++)
                {
                    for (int i = 0; i < us.Length - 1; i++)
                    {
                        int q = start + j * us.Length + i;
                        triangles.AddRange(new[] { q, q + 1, q + us.Length + 1, q, q + us.Length + 1, q + us.Length });
                    }
                }
            }

            mesh = new Mesh { name = key };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            Cache[key] = mesh;
            return mesh;
        }

        private static float[] Steps(float half, float radius)
        {
            float a = half - radius * 0.35f, b = half - radius;
            return new[] { -half, -a, -b, b, a, half };
        }

        /// <summary>Triangular prism: base centred at the origin, ridge along z.</summary>
        public static Mesh Gable(float width, float height, float depth)
        {
            string key = $"gable{width:F3},{height:F3},{depth:F3}";
            if (Cache.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            float w = width / 2f, d = depth / 2f;
            Vector3 a = new Vector3(-w, 0f, -d), b = new Vector3(w, 0f, -d), c = new Vector3(0f, height, -d);
            Vector3 e = new Vector3(-w, 0f, d), f = new Vector3(w, 0f, d), g = new Vector3(0f, height, d);
            var tris = new List<Vector3> { a, c, b, e, f, g, a, e, g, a, g, c, b, c, g, b, g, f, a, b, f, a, f, e };
            return Cache[key] = Flat(tris, key);
        }

        /// <summary>Tapered column standing on the origin.</summary>
        public static Mesh Frustum(float bottomRadius, float topRadius, float height, int sides)
        {
            string key = $"frustum{bottomRadius:F3},{topRadius:F3},{height:F3},{sides}";
            if (Cache.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            var tris = new List<Vector3>();
            var top = new Vector3(0f, height, 0f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 b0 = d0 * bottomRadius, b1 = d1 * bottomRadius, t0 = top + d0 * topRadius, t1 = top + d1 * topRadius;
                tris.AddRange(new[] { b0, t0, t1, b0, t1, b1, top, t1, t0 });
            }
            return Cache[key] = Flat(tris, key);
        }

        private static Mesh Flat(List<Vector3> corners, string name)
        {
            var indices = new int[corners.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(corners);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.SetUVs(0, new Vector2[corners.Count]);
            return mesh;
        }
    }
}
