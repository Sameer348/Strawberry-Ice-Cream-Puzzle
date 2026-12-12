using System;
using System.Collections.Generic;
using UnityEngine;

namespace IceCreamWorld.Procedural
{
    /// <summary>
    /// Builds smooth, vertex-coloured meshes from simple parts (lathe profiles,
    /// spheres, rounded boxes, tori). Every prop in the game is assembled from
    /// these parts, so all 3D content is original and generated in code.
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> _v = new();
        readonly List<Vector3> _n = new();
        readonly List<Color> _c = new();
        readonly List<int> _t = new();

        public Matrix4x4 Transform = Matrix4x4.identity;

        public int VertexCount => _v.Count;

        public MeshBuilder At(Vector3 pos, Quaternion rot, Vector3 scale)
        {
            Transform = Matrix4x4.TRS(pos, rot, scale);
            return this;
        }

        public MeshBuilder At(Vector3 pos) => At(pos, Quaternion.identity, Vector3.one);
        public MeshBuilder Reset() { Transform = Matrix4x4.identity; return this; }

        static readonly bool Linear = QualitySettings.activeColorSpace == ColorSpace.Linear;

        int AddVertex(Vector3 p, Vector3 n, Color c)
        {
            _v.Add(Transform.MultiplyPoint3x4(p));
            _n.Add(Transform.MultiplyVector(n).normalized);
            // Palette colours are authored in sRGB; vertex colours are not converted
            // by Unity, so convert here when the project renders in linear space.
            _c.Add(Linear ? c.linear : c);
            return _v.Count - 1;
        }

        void Tri(int a, int b, int c) { _t.Add(a); _t.Add(b); _t.Add(c); }

        /// <summary>
        /// Revolves a profile (x = radius, y = height, bottom to top) around Y.
        /// </summary>
        public MeshBuilder Lathe(IList<Vector2> profile, int segments, Func<float, float, Color> color,
            bool capBottom = false, bool capTop = false, Func<float, float, float> radiusMod = null)
        {
            int rows = profile.Count;
            // profile normals (smoothed between neighbouring segments)
            var pn = new Vector2[rows];
            for (int i = 0; i < rows; i++)
            {
                Vector2 a = profile[Mathf.Max(0, i - 1)];
                Vector2 b = profile[Mathf.Min(rows - 1, i + 1)];
                Vector2 tan = (b - a).normalized;
                pn[i] = new Vector2(tan.y, -tan.x);
            }

            int start = _v.Count;
            for (int i = 0; i < rows; i++)
            {
                float v = rows == 1 ? 0 : i / (float)(rows - 1);
                for (int s = 0; s <= segments; s++)
                {
                    float u = s / (float)segments;
                    float ang = u * Mathf.PI * 2f;
                    float cos = Mathf.Cos(ang), sin = Mathf.Sin(ang);
                    float r = profile[i].x * (radiusMod?.Invoke(u, v) ?? 1f);
                    var p = new Vector3(cos * r, profile[i].y, sin * r);
                    var n = new Vector3(cos * pn[i].x, pn[i].y, sin * pn[i].x);
                    AddVertex(p, n, color(u, v));
                }
            }
            int cols = segments + 1;
            for (int i = 0; i < rows - 1; i++)
            for (int s = 0; s < segments; s++)
            {
                int a = start + i * cols + s;
                int b = a + 1;
                int c = a + cols;
                int d = c + 1;
                Tri(a, c, b);
                Tri(b, c, d);
            }

            if (capBottom && profile[0].x > 0.0001f) Cap(profile[0], segments, color(0, 0), false, radiusMod);
            if (capTop && profile[rows - 1].x > 0.0001f) Cap(profile[rows - 1], segments, color(0, 1), true, radiusMod);
            return this;
        }

        void Cap(Vector2 ring, int segments, Color col, bool top, Func<float, float, float> radiusMod)
        {
            var n = top ? Vector3.up : Vector3.down;
            int centre = AddVertex(new Vector3(0, ring.y, 0), n, col);
            int first = _v.Count;
            for (int s = 0; s <= segments; s++)
            {
                float u = s / (float)segments;
                float ang = u * Mathf.PI * 2f;
                float r = ring.x * (radiusMod?.Invoke(u, top ? 1 : 0) ?? 1f);
                AddVertex(new Vector3(Mathf.Cos(ang) * r, ring.y, Mathf.Sin(ang) * r), n, col);
            }
            for (int s = 0; s < segments; s++)
            {
                if (top) Tri(centre, first + s + 1, first + s);
                else Tri(centre, first + s, first + s + 1);
            }
        }

        /// <summary>UV sphere; deform(dir) scales the radius per direction (for bumpy scoops etc.).</summary>
        public MeshBuilder Sphere(Vector3 centre, Vector3 radii, int rings, int segments,
            Func<Vector3, Color> color, Func<Vector3, float> deform = null)
        {
            int start = _v.Count;
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= segments; s++)
                {
                    float u = s / (float)segments;
                    float theta = u * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), -Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    float k = deform?.Invoke(dir) ?? 1f;
                    var p = centre + Vector3.Scale(dir * k, radii);
                    var nrm = new Vector3(dir.x / radii.x, dir.y / radii.y, dir.z / radii.z).normalized;
                    AddVertex(p, nrm, color(dir));
                }
            }
            int cols = segments + 1;
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < segments; s++)
            {
                int a = start + r * cols + s;
                int b = a + 1, c = a + cols, d = c + 1;
                Tri(a, c, b);
                Tri(b, c, d);
            }
            if (deform != null) RecalcNormals(start, _v.Count);
            return this;
        }

        public MeshBuilder Sphere(Vector3 centre, float radius, Color color, int rings = 12, int segments = 16) =>
            Sphere(centre, Vector3.one * radius, rings, segments, _ => color);

        /// <summary>Box with rounded edges (radius r), subdivided n times per face.</summary>
        public MeshBuilder RoundedBox(Vector3 centre, Vector3 size, float radius, Func<Vector3, Color> color, int n = 6)
        {
            radius = Mathf.Min(radius, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.5f - 0.0001f);
            Vector3 half = size * 0.5f;
            Vector3 inner = half - Vector3.one * radius;
            Vector3[] normals = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            foreach (var fn in normals)
            {
                Vector3 axisA = fn.y != 0 ? Vector3.right : Vector3.up;
                Vector3 axisB = Vector3.Cross(fn, axisA);
                int start = _v.Count;
                for (int i = 0; i <= n; i++)
                for (int j = 0; j <= n; j++)
                {
                    float a = i / (float)n * 2 - 1, b = j / (float)n * 2 - 1;
                    var p = Vector3.Scale(fn + axisA * a + axisB * b, half);
                    var clamped = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                    var d = p - clamped;
                    var nrm = d.sqrMagnitude > 1e-8f ? d.normalized : fn;
                    var pos = clamped + nrm * radius;
                    AddVertex(centre + pos, nrm, color(pos));
                }
                for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    int a = start + i * (n + 1) + j;
                    int b = a + 1, c = a + (n + 1), d = c + 1;
                    Tri(a, c, b);
                    Tri(b, c, d);
                }
            }
            return this;
        }

        public MeshBuilder RoundedBox(Vector3 centre, Vector3 size, float radius, Color color, int n = 4) =>
            RoundedBox(centre, size, radius, _ => color, n);

        public MeshBuilder Torus(Vector3 centre, float major, float minor, int segU, int segV, Func<float, float, Color> color, float arc = 1f)
        {
            int start = _v.Count;
            for (int i = 0; i <= segU; i++)
            {
                float u = i / (float)segU;
                float a = u * Mathf.PI * 2f * arc;
                var ringC = new Vector3(Mathf.Cos(a) * major, 0, Mathf.Sin(a) * major);
                for (int j = 0; j <= segV; j++)
                {
                    float v = j / (float)segV;
                    float b = v * Mathf.PI * 2f;
                    var nrm = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                    AddVertex(centre + ringC + nrm * minor, nrm, color(u, v));
                }
            }
            int cols = segV + 1;
            for (int i = 0; i < segU; i++)
            for (int j = 0; j < segV; j++)
            {
                int a = start + i * cols + j;
                int b = a + 1, c = a + cols, d = c + 1;
                Tri(a, b, c);
                Tri(b, d, c);
            }
            return this;
        }

        public MeshBuilder Cylinder(Vector3 bottomCentre, float radius, float height, Color color, int segments = 20, bool caps = true)
        {
            var old = Transform;
            Transform = old * Matrix4x4.Translate(bottomCentre);
            Lathe(new[] { new Vector2(radius, 0), new Vector2(radius, height) }, segments, (_, _) => color, caps, caps);
            Transform = old;
            return this;
        }

        /// <summary>Flat extruded shape from a 2D outline in the XY plane (for stars, hearts, signs).</summary>
        public MeshBuilder Extrude(IList<Vector2> outline, float depth, Color color)
        {
            int n = outline.Count;
            Vector2 c = Vector2.zero;
            foreach (var p in outline) c += p;
            c /= n;
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? -depth / 2 : depth / 2;
                var nrm = side == 0 ? Vector3.back : Vector3.forward;
                int centre = AddVertex(new Vector3(c.x, c.y, z), nrm, color);
                int first = _v.Count;
                foreach (var p in outline) AddVertex(new Vector3(p.x, p.y, z), nrm, color);
                for (int i = 0; i < n; i++)
                {
                    int a = first + i, b = first + (i + 1) % n;
                    // outline is counter-clockwise; Unity front faces are clockwise
                    if (side == 0) Tri(centre, b, a); else Tri(centre, a, b);
                }
            }
            for (int i = 0; i < n; i++)
            {
                var p0 = outline[i];
                var p1 = outline[(i + 1) % n];
                var edge = (p1 - p0).normalized;
                var nrm = new Vector3(edge.y, -edge.x, 0);
                int a = AddVertex(new Vector3(p0.x, p0.y, -depth / 2), nrm, color);
                int b = AddVertex(new Vector3(p1.x, p1.y, -depth / 2), nrm, color);
                int d = AddVertex(new Vector3(p0.x, p0.y, depth / 2), nrm, color);
                int e = AddVertex(new Vector3(p1.x, p1.y, depth / 2), nrm, color);
                Tri(a, b, d);
                Tri(b, e, d);
            }
            return this;
        }

        void RecalcNormals(int from, int to)
        {
            var acc = new Vector3[to - from];
            for (int i = 0; i < _t.Count; i += 3)
            {
                int a = _t[i], b = _t[i + 1], c = _t[i + 2];
                if (a < from || a >= to) continue;
                var fn = Vector3.Cross(_v[b] - _v[a], _v[c] - _v[a]);
                acc[a - from] += fn; acc[b - from] += fn; acc[c - from] += fn;
            }
            // weld seam normals by position so spheres stay smooth
            var byPos = new Dictionary<Vector3Int, Vector3>();
            for (int i = from; i < to; i++)
            {
                var key = Vector3Int.RoundToInt(_v[i] * 1000f);
                byPos.TryGetValue(key, out var sum);
                byPos[key] = sum + acc[i - from];
            }
            for (int i = from; i < to; i++)
            {
                var key = Vector3Int.RoundToInt(_v[i] * 1000f);
                var nrm = byPos[key];
                if (nrm.sqrMagnitude > 1e-12f) _n[i] = nrm.normalized;
            }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (_v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(_v);
            m.SetNormals(_n);
            m.SetColors(_c);
            m.SetTriangles(_t, 0);
            m.RecalculateBounds();
            m.UploadMeshData(false);
            return m;
        }
    }
}
