using System.Collections.Generic;
using IceCreamWorld.Procedural;
using UnityEngine;

namespace IceCreamWorld.Props
{
    /// <summary>Original procedural food models: fruit, scoops, toppings.</summary>
    public static class FoodMeshes
    {
        static List<Vector2> Profile(params float[] rh)
        {
            var l = new List<Vector2>();
            for (int i = 0; i < rh.Length; i += 2) l.Add(new Vector2(rh[i], rh[i + 1]));
            return l;
        }

        // ---------- fruit ----------

        public static Mesh Strawberry() => Prop.CachedMesh("strawberry", b =>
        {
            var red = Palette.Hex("#F0384E");
            var seed = Palette.Hex("#FFE07A");
            var prof = Profile(0, 0, 0.05f, 0.02f, 0.11f, 0.08f, 0.15f, 0.16f, 0.16f, 0.22f, 0.13f, 0.27f, 0.06f, 0.29f, 0, 0.29f);
            b.Lathe(prof, 28, (u, v) =>
            {
                // staggered seed dots
                float su = Mathf.Repeat(u * 14 + (Mathf.Floor(v * 9) % 2) * 0.5f, 1f);
                float sv = Mathf.Repeat(v * 9, 1f);
                bool isSeed = v > 0.08f && v < 0.85f && Mathf.Abs(su - 0.5f) < 0.12f && Mathf.Abs(sv - 0.5f) < 0.16f;
                return isSeed ? seed : Color.Lerp(red, Palette.Hex("#FF5A6E"), v);
            });
            // leafy crown: flattened star-shaped lathe
            b.At(new Vector3(0, 0.285f, 0)).Lathe(Profile(0.0f, 0f, 0.15f, 0.01f, 0.0f, 0.04f), 30,
                (_, _) => Palette.Leaf, radiusMod: (u, _) => 0.55f + 0.45f * Mathf.Abs(Mathf.Cos(u * Mathf.PI * 5)));
            b.Reset().Cylinder(new Vector3(0, 0.3f, 0), 0.015f, 0.07f, Palette.Hex("#3FA552"), 8);
            return b;
        });

        public static Mesh StrawberrySlice() => Prop.CachedMesh("strawberry_slice", b =>
        {
            var rim = Palette.Hex("#F0384E");
            var inner = Palette.Hex("#FFB3C0");
            // half-heart shaped slab seen from the front
            var outline = new List<Vector2>();
            for (int i = 0; i <= 20; i++)
            {
                float t = i / 20f * Mathf.PI;
                float x = Mathf.Cos(t) * 0.13f * (0.75f + 0.25f * Mathf.Sin(t));
                float y = Mathf.Sin(t) * 0.12f;
                outline.Add(new Vector2(x, y + 0.02f));
            }
            outline.Add(new Vector2(0, -0.12f)); // already counter-clockwise
            b.Extrude(outline, 0.04f, rim);
            b.At(new Vector3(0, 0, -0.021f), Quaternion.identity, new Vector3(0.82f, 0.8f, 1f)).Extrude(outline, 0.002f, inner);
            b.At(new Vector3(0, 0, 0.021f), Quaternion.identity, new Vector3(0.82f, 0.8f, 1f)).Extrude(outline, 0.002f, inner);
            return b;
        });

        public static Mesh Banana() => Prop.CachedMesh("banana", b =>
        {
            var yellow = Palette.Hex("#FFE15A");
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                float ang = Mathf.Lerp(-50, 50, t) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Sin(ang) * 0.32f, -Mathf.Cos(ang) * 0.32f + 0.32f, 0);
                float r = 0.07f * Mathf.Sin(Mathf.Lerp(0.25f, 0.75f, t) * Mathf.PI);
                b.Sphere(p, Vector3.one * Mathf.Max(0.03f, r), 8, 12, _ => yellow);
            }
            b.Cylinder(new Vector3(0.24f, 0.11f, 0), 0.015f, 0.05f, Palette.Hex("#6B5A2E"), 6);
            return b;
        });

        public static Mesh RoundFruit(string key, Color skin, Color leaf, float r = 0.14f, float squash = 0.95f, bool dimples = false) =>
            Prop.CachedMesh("fruit_" + key, b =>
            {
                b.Sphere(Vector3.up * r * squash, new Vector3(r, r * squash, r), 14, 20,
                    d => dimples ? Color.Lerp(skin, Palette.Shade(skin, 0.9f), Mathf.PerlinNoise(d.x * 9 + 3, d.z * 9 + d.y * 4)) : skin);
                b.Cylinder(new Vector3(0, r * squash * 2 - 0.01f, 0), 0.012f, 0.04f, Palette.Hex("#6B5A2E"), 6);
                b.At(new Vector3(0.03f, r * squash * 2 + 0.02f, 0), Quaternion.Euler(0, 0, -35), new Vector3(1.6f, 0.4f, 0.8f))
                    .Sphere(Vector3.zero, 0.035f, leaf, 6, 8);
                return b;
            });

        public static Mesh Orange() => RoundFruit("orange", Palette.Hex("#FF9A2E"), Palette.Leaf, 0.14f, 0.95f, true);
        public static Mesh Lemon() => RoundFruit("lemon", Palette.Hex("#FFE14D"), Palette.Leaf, 0.12f, 0.8f, true);
        public static Mesh Mango() => RoundFruit("mango", Palette.Hex("#FFB43A"), Palette.Leaf, 0.15f, 1.15f);
        public static Mesh Pistachio() => RoundFruit("pistachio", Palette.Hex("#C9D98A"), Palette.Hex("#9ACD62"), 0.07f, 1.2f);
        public static Mesh Blueberry() => Prop.CachedMesh("blueberry", b =>
            b.Sphere(Vector3.up * 0.05f, 0.05f, Palette.Hex("#5B5BD6"), 8, 12));

        public static Mesh Watermelon() => Prop.CachedMesh("watermelon_slice", b =>
        {
            var outline = new List<Vector2>();
            for (int i = 0; i <= 16; i++)
            {
                float t = Mathf.Lerp(Mathf.PI * 1.15f, Mathf.PI * 1.85f, i / 16f);
                outline.Add(new Vector2(Mathf.Cos(t) * 0.22f, Mathf.Sin(t) * 0.22f + 0.22f));
            }
            outline.Add(new Vector2(0, 0.24f));
            b.Extrude(outline, 0.06f, Palette.Hex("#3FAF5A"));
            b.At(new Vector3(0, 0.02f, 0), Quaternion.identity, new Vector3(0.85f, 0.85f, 1.05f)).Extrude(outline, 0.06f, Palette.Hex("#FF5468"));
            return b;
        });

        public static Mesh Cherry() => Prop.CachedMesh("cherry", b =>
        {
            b.Sphere(Vector3.up * 0.055f, 0.06f, Palette.Hex("#E0213A"), 10, 14);
            b.At(new Vector3(0.01f, 0.1f, 0), Quaternion.Euler(0, 0, -15), Vector3.one)
                .Cylinder(Vector3.zero, 0.008f, 0.1f, Palette.Hex("#4E8A2E"), 6);
            return b;
        });

        // ---------- ice cream ----------

        /// <summary>White scoop (tinted at runtime) with a soft drippy rim.</summary>
        public static Mesh Scoop() => Prop.CachedMesh("scoop", b =>
        {
            b.Sphere(new Vector3(0, 0.1f, 0), new Vector3(0.14f, 0.12f, 0.14f), 16, 24, _ => Color.white, d =>
            {
                float ripple = 1 + 0.04f * Mathf.Sin(Mathf.Atan2(d.z, d.x) * 7) * Mathf.Clamp01(-d.y * 3 + 0.4f);
                float top = 1 + 0.03f * Mathf.PerlinNoise(d.x * 4 + 2, d.z * 4);
                return ripple * top;
            });
            // rim ring where the scoop meets cone/cup
            b.Torus(new Vector3(0, 0.03f, 0), 0.115f, 0.03f, 24, 8, (_, _) => Color.white);
            return b;
        });

        /// <summary>Gelato heap for a display pan (tinted at runtime).</summary>
        public static Mesh GelatoHeap() => Prop.CachedMesh("gelato_heap", b =>
            b.Sphere(Vector3.zero, new Vector3(0.32f, 0.13f, 0.22f), 12, 24, _ => Color.white,
                d => 1 + 0.08f * Mathf.Sin(d.x * 12 + d.z * 7) * Mathf.Clamp01(d.y * 2)));

        public static Mesh WhippedCream() => Prop.CachedMesh("whipped", b =>
        {
            var prof = Profile(0.13f, 0, 0.13f, 0.03f, 0.1f, 0.08f, 0.07f, 0.13f, 0.04f, 0.18f, 0.012f, 0.22f, 0, 0.225f);
            b.Lathe(prof, 32, (_, v) => Color.Lerp(Palette.White, Palette.Cream, 1 - v), true, false,
                (u, v) => 1 + 0.18f * Mathf.Cos(u * Mathf.PI * 16 + v * 9));
            return b;
        });

        public static Mesh Sprinkle() => Prop.CachedMesh("sprinkle", b =>
            b.RoundedBox(Vector3.zero, new Vector3(0.012f, 0.012f, 0.04f), 0.006f, Color.white, 2));

        public static Mesh ChocoChip() => Prop.CachedMesh("chocochip", b =>
            b.Lathe(Profile(0.022f, 0, 0.018f, 0.012f, 0.006f, 0.026f, 0, 0.03f), 10, (_, _) => Palette.Hex("#4A2A1E"), true));

        public static Mesh Nut() => Prop.CachedMesh("nut", b =>
            b.Sphere(Vector3.zero, new Vector3(0.025f, 0.018f, 0.02f), 6, 8, _ => Palette.Hex("#C9925A"),
                d => 1 + 0.15f * Mathf.PerlinNoise(d.x * 5 + 1, d.y * 5 + d.z * 3)));

        public static Mesh FruitCube(string key, Color c) => Prop.CachedMesh("fruitcube_" + key, b =>
            b.RoundedBox(Vector3.zero, Vector3.one * 0.05f, 0.012f, c, 2));

        public static Mesh Wafer() => Prop.CachedMesh("wafer", b =>
        {
            var light = Palette.Hex("#F4CE8A");
            var dark = Palette.Hex("#D9A25C");
            b.RoundedBox(new Vector3(0, 0.12f, 0), new Vector3(0.05f, 0.24f, 0.022f), 0.008f,
                p => Mathf.Repeat(p.y * 40f, 1f) < 0.3f ? dark : light, 6);
            return b;
        });

        public static Mesh WaferRoll() => Prop.CachedMesh("wafer_roll", b =>
        {
            var light = Palette.Hex("#F4CE8A");
            var choc = Palette.Hex("#6B3A28");
            b.Lathe(Profile(0.018f, 0, 0.018f, 0.22f), 12, (u, v) => Mathf.Repeat(u * 3 + v * 6, 1f) < 0.35f ? choc : light, true, true);
            return b;
        });

        public static Mesh ChocolatePiece() => Prop.CachedMesh("choc_piece", b =>
        {
            var c = Palette.Hex("#5A3222");
            b.RoundedBox(Vector3.zero, new Vector3(0.09f, 0.025f, 0.07f), 0.01f, c, 3);
            b.RoundedBox(new Vector3(-0.022f, 0.014f, 0), new Vector3(0.035f, 0.008f, 0.06f), 0.004f, Palette.Shade(c, 1.15f), 2);
            b.RoundedBox(new Vector3(0.022f, 0.014f, 0), new Vector3(0.035f, 0.008f, 0.06f), 0.004f, Palette.Shade(c, 1.15f), 2);
            return b;
        });

        public static Mesh SauceBlob() => Prop.CachedMesh("sauce_blob", b =>
        {
            // flat drippy disc that sits on top of a dessert (tinted at runtime)
            b.Lathe(Profile(0.0f, 0.012f, 0.13f, 0.008f, 0.14f, 0.0f), 32, (_, _) => Color.white, false, false,
                (u, _) => 1 + 0.18f * Mathf.Max(0, Mathf.Sin(u * Mathf.PI * 7)));
            return b;
        });

        public static Mesh Drop() => Prop.CachedMesh("drop", b =>
            b.Sphere(Vector3.zero, new Vector3(0.03f, 0.04f, 0.03f), 8, 10, _ => Color.white));

        public static Mesh Star() => Prop.CachedMesh("star", b =>
        {
            var o = new List<Vector2>();
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2 + i * Mathf.PI / 5;
                float r = i % 2 == 0 ? 0.1f : 0.045f;
                o.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
            }
            return b.Extrude(o, 0.03f, Color.white);
        });

        public static Mesh Heart() => Prop.CachedMesh("heart", b =>
        {
            var o = new List<Vector2>();
            for (int i = 0; i < 40; i++)
            {
                float t = i / 40f * Mathf.PI * 2;
                float x = 16 * Mathf.Pow(Mathf.Sin(t), 3);
                float y = 13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t);
                o.Add(new Vector2(x, y) * 0.005f);
            }
            o.Reverse(); // parametric heart runs clockwise
            return b.Extrude(o, 0.03f, Color.white);
        });
    }
}
