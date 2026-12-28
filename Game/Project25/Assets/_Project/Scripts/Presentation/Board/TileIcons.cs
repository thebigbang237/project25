using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Presentation.Board
{
    /// <summary>
    /// Flat icon meshes for the special tiles, built in code so they need no art files and take the theme's
    /// colours. Each lies in the XZ plane, about 0.5 units across, facing up. Placeholder shapes: an artist can
    /// replace any of them with a kit part of the same meaning later.
    /// </summary>
    public static class TileIcons
    {
        private static readonly Dictionary<TileType, Mesh> Cache = new Dictionary<TileType, Mesh>();

        /// <summary>The icon for a tile type, or null when the type has none (mystery tiles show a "?").</summary>
        public static Mesh For(TileType type)
        {
            Mesh mesh;
            if (Cache.TryGetValue(type, out mesh) && mesh != null) return mesh;

            var b = new Builder();
            switch (type)
            {
                case TileType.Boost: // two arrowheads pointing up the route
                    b.Triangle(-0.22f, -0.24f, 0f, -0.02f, 0.22f, -0.24f);
                    b.Triangle(-0.22f, 0.00f, 0f, 0.22f, 0.22f, 0.00f);
                    break;
                case TileType.Trap: // two arrowheads pointing back
                    b.Triangle(-0.22f, 0.24f, 0.22f, 0.24f, 0f, 0.02f);
                    b.Triangle(-0.22f, 0.00f, 0.22f, 0.00f, 0f, -0.22f);
                    break;
                case TileType.RollAgain: // a circular arrow
                    b.Arc(0.13f, 0.23f, 50f, 330f, 14);
                    b.Triangle(0.03f, 0.30f, 0.03f, 0.06f, 0.26f, 0.19f);
                    break;
                case TileType.Shield:
                    b.Fan(-0.21f, 0.22f, 0.21f, 0.22f, 0.21f, -0.02f, 0f, -0.27f, -0.21f, -0.02f);
                    break;
                case TileType.Safe: // a tick
                    b.Line(-0.22f, 0.00f, -0.07f, -0.16f, 0.09f);
                    b.Line(-0.07f, -0.16f, 0.23f, 0.20f, 0.09f);
                    break;
                case TileType.Swap: // one arrow each way
                    b.Line(-0.24f, 0.12f, 0.06f, 0.12f, 0.08f);
                    b.Triangle(0.04f, 0.25f, 0.26f, 0.12f, 0.04f, -0.01f);
                    b.Line(0.24f, -0.12f, -0.06f, -0.12f, 0.08f);
                    b.Triangle(-0.04f, 0.01f, -0.04f, -0.25f, -0.26f, -0.12f);
                    break;
                default:
                    return null;
            }

            mesh = b.ToMesh("TileIcon " + type);
            Cache[type] = mesh;
            return mesh;
        }

        private sealed class Builder
        {
            private readonly List<Vector3> _vertices = new List<Vector3>();
            private readonly List<int> _triangles = new List<int>();

            public void Triangle(float ax, float az, float bx, float bz, float cx, float cz)
            {
                int i = _vertices.Count;
                _vertices.Add(new Vector3(ax, 0f, az));
                _vertices.Add(new Vector3(bx, 0f, bz));
                _vertices.Add(new Vector3(cx, 0f, cz));
                // Both windings, so the icon shows whichever way the points were listed.
                _triangles.Add(i); _triangles.Add(i + 1); _triangles.Add(i + 2);
                _triangles.Add(i); _triangles.Add(i + 2); _triangles.Add(i + 1);
            }

            public void Fan(params float[] xz)
            {
                for (int i = 2; i + 3 < xz.Length; i += 2)
                {
                    Triangle(xz[0], xz[1], xz[i], xz[i + 1], xz[i + 2], xz[i + 3]);
                }
            }

            public void Line(float ax, float az, float bx, float bz, float width)
            {
                var along = new Vector2(bx - ax, bz - az).normalized;
                var side = new Vector2(-along.y, along.x) * (width * 0.5f);
                Fan(ax + side.x, az + side.y, bx + side.x, bz + side.y, bx - side.x, bz - side.y, ax - side.x, az - side.y);
            }

            public void Arc(float inner, float outer, float fromDegrees, float toDegrees, int segments)
            {
                for (int i = 0; i < segments; i++)
                {
                    float a = Mathf.Deg2Rad * Mathf.Lerp(fromDegrees, toDegrees, i / (float)segments);
                    float c = Mathf.Deg2Rad * Mathf.Lerp(fromDegrees, toDegrees, (i + 1) / (float)segments);
                    // Angles are measured clockwise from "up the board" so the arrowhead sits at the top right.
                    Fan(Mathf.Sin(a) * inner, Mathf.Cos(a) * inner, Mathf.Sin(a) * outer, Mathf.Cos(a) * outer,
                        Mathf.Sin(c) * outer, Mathf.Cos(c) * outer, Mathf.Sin(c) * inner, Mathf.Cos(c) * inner);
                }
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_vertices);
                mesh.SetTriangles(_triangles, 0);
                var normals = new Vector3[_vertices.Count];
                for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
                mesh.normals = normals;
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
