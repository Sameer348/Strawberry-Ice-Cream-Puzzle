using System.Collections.Generic;
using IceCreamWorld.Procedural;
using UnityEngine;

namespace IceCreamWorld.Props
{
    /// <summary>Original procedural kitchen tools, containers, machines and dessert vessels.</summary>
    public static class KitchenMeshes
    {
        static List<Vector2> P(params float[] rh)
        {
            var l = new List<Vector2>();
            for (int i = 0; i < rh.Length; i += 2) l.Add(new Vector2(rh[i], rh[i + 1]));
            return l;
        }

        // ---------- containers ----------

        public static Mesh Bowl(Color c) => Prop.CachedMesh("bowl_" + ColorUtility.ToHtmlStringRGB(c), b =>
        {
            var inner = Palette.Lighten(c, 0.55f);
            // outer wall up, lip, inner wall down (one continuous profile)
            var prof = P(0, 0, 0.16f, 0, 0.3f, 0.06f, 0.38f, 0.2f, 0.4f, 0.24f, 0.37f, 0.245f, 0.35f, 0.2f, 0.27f, 0.08f, 0.14f, 0.035f, 0, 0.03f);
            b.Lathe(prof, 36, (u, v) => v < 0.5f ? (Mathf.Repeat(u * 12, 1) < 0.5f && v > 0.25f && v < 0.4f ? Palette.Lighten(c, 0.3f) : c) : inner);
            return b;
        });

        /// <summary>Liquid / mixture surface disc for bowls, cups and moulds (tinted at runtime).</summary>
        public static Mesh LiquidDisc() => Prop.CachedMesh("liquid_disc", b =>
            b.Lathe(P(0, 0, 1, 0, 1, 0.02f, 0, 0.02f), 32, (_, _) => Color.white, false, false));

        public static Mesh LiquidColumn() => Prop.CachedMesh("liquid_column", b =>
            b.Lathe(P(0, 0, 1, 0, 1, 1, 0, 1), 24, (_, _) => Color.white));

        public static Mesh MilkBottle() => Prop.CachedMesh("milk_bottle", b =>
        {
            var glass = Palette.White;
            var label = Palette.Sky;
            var prof = P(0, 0, 0.1f, 0, 0.11f, 0.02f, 0.11f, 0.22f, 0.07f, 0.3f, 0.05f, 0.34f, 0.05f, 0.37f);
            b.Lathe(prof, 28, (_, v) => v > 0.25f && v < 0.55f ? label : glass, true);
            b.Cylinder(new Vector3(0, 0.36f, 0), 0.058f, 0.04f, Palette.Strawberry, 20);
            return b;
        });

        public static Mesh Carton(Color band, string key) => Prop.CachedMesh("carton_" + key, b =>
        {
            b.RoundedBox(new Vector3(0, 0.15f, 0), new Vector3(0.16f, 0.3f, 0.16f), 0.025f,
                p => p.y > -0.02f && p.y < 0.06f ? band : Palette.White, 4);
            // gable top
            b.At(new Vector3(0, 0.31f, 0), Quaternion.identity, new Vector3(1, 1, 1))
                .RoundedBox(Vector3.zero, new Vector3(0.155f, 0.05f, 0.04f), 0.015f, Palette.White, 2);
            return b;
        });

        public static Mesh Jar(Color content, string key) => Prop.CachedMesh("jar_" + key, b =>
        {
            var prof = P(0, 0, 0.1f, 0, 0.11f, 0.03f, 0.11f, 0.2f, 0.09f, 0.23f);
            b.Lathe(prof, 24, (_, v) => v < 0.7f ? content : Palette.Lighten(content, 0.5f), true);
            b.Cylinder(new Vector3(0, 0.22f, 0), 0.095f, 0.045f, Palette.Strawberry, 24);
            return b;
        });

        public static Mesh Tub(string key, Color rim) => Prop.CachedMesh("tub_" + key, b =>
        {
            var prof = P(0, 0, 0.15f, 0, 0.18f, 0.18f, 0.19f, 0.2f, 0.17f, 0.2f, 0.16f, 0.06f, 0, 0.06f);
            b.Lathe(prof, 32, (u, v) => v < 0.55f ? (Mathf.Repeat(u * 10, 1) < 0.5f ? Palette.White : rim) : Palette.White);
            return b;
        });

        public static Mesh SqueezeBottle(Color c, string key) => Prop.CachedMesh("squeeze_" + key, b =>
        {
            var prof = P(0, 0, 0.07f, 0, 0.08f, 0.02f, 0.08f, 0.2f, 0.06f, 0.24f, 0.03f, 0.26f);
            b.Lathe(prof, 24, (_, v) => v > 0.2f && v < 0.6f ? Palette.Lighten(c, 0.6f) : c, true);
            b.Lathe(P(0.03f, 0.26f, 0.012f, 0.33f, 0.005f, 0.34f), 12, (_, _) => Palette.White, false, true);
            return b;
        });

        public static Mesh SprinkleShaker() => Prop.CachedMesh("shaker", b =>
        {
            b.Lathe(P(0, 0, 0.07f, 0, 0.075f, 0.02f, 0.075f, 0.17f), 24,
                (u, v) => Palette.Rainbow[Mathf.FloorToInt(Mathf.Repeat(u * 6 + v * 3, 6))], true);
            b.Lathe(P(0.075f, 0.17f, 0.075f, 0.21f, 0.05f, 0.24f, 0, 0.245f), 24, (_, _) => Palette.Steel, false, true);
            return b;
        });

        public static Mesh Basket() => Prop.CachedMesh("basket", b =>
        {
            var w = Palette.Hex("#D8A25E");
            var w2 = Palette.Hex("#C08544");
            b.Lathe(P(0, 0, 0.26f, 0, 0.32f, 0.16f, 0.33f, 0.18f, 0.3f, 0.18f, 0.24f, 0.03f, 0, 0.03f), 32,
                (u, v) => (Mathf.Repeat(u * 16, 1) < 0.5f) ^ (Mathf.Repeat(v * 8, 1) < 0.5f) ? w : w2);
            b.At(new Vector3(0, 0.16f, 0), Quaternion.Euler(90, 0, 0), Vector3.one)
                .Torus(Vector3.zero, 0.3f, 0.018f, 24, 6, (_, _) => w2, 0.5f);
            return b;
        });

        public static Mesh Sink() => Prop.CachedMesh("sink", b =>
        {
            b.RoundedBox(Vector3.zero, new Vector3(0.8f, 0.1f, 0.55f), 0.05f, Palette.Steel, 3);
            b.RoundedBox(new Vector3(0, 0.05f, 0), new Vector3(0.68f, 0.06f, 0.43f), 0.04f, Palette.Hex("#9DD3F0"), 3);
            b.Cylinder(new Vector3(0, 0.05f, 0.24f), 0.03f, 0.35f, Palette.Steel, 12);
            b.At(new Vector3(0, 0.4f, 0.24f), Quaternion.Euler(90, 0, 0), Vector3.one).Torus(new Vector3(0, 0, -0.08f), 0.08f, 0.025f, 12, 8, (_, _) => Palette.Steel, 0.5f);
            return b;
        });

        // ---------- tools ----------

        public static Mesh Board() => Prop.CachedMesh("board", b =>
        {
            b.RoundedBox(Vector3.zero, new Vector3(0.7f, 0.05f, 0.45f), 0.03f,
                p => Color.Lerp(Palette.Wood, Palette.Hex("#E8B87A"), Mathf.PerlinNoise(p.x * 3, p.z * 30)), 4);
            return b;
        });

        public static Mesh Knife() => Prop.CachedMesh("knife", b =>
        {
            var blade = new List<Vector2> { new(0, 0), new(0.3f, 0), new(0.34f, 0.03f), new(0.3f, 0.07f), new(0, 0.07f) };
            b.At(new Vector3(0, 0, 0), Quaternion.identity, Vector3.one).Extrude(blade, 0.012f, Palette.Steel);
            b.Reset().RoundedBox(new Vector3(-0.08f, 0.035f, 0), new Vector3(0.16f, 0.05f, 0.03f), 0.015f, Palette.Strawberry, 3);
            return b;
        });

        public static Mesh Spoon() => Prop.CachedMesh("spoon", b =>
        {
            b.At(Vector3.zero, Quaternion.identity, new Vector3(1, 0.4f, 1.3f)).Sphere(Vector3.zero, 0.06f, Palette.Steel, 8, 12);
            b.Reset().At(new Vector3(0, 0.01f, 0.06f), Quaternion.Euler(-80, 0, 0), Vector3.one)
                .Cylinder(Vector3.zero, 0.012f, 0.32f, Palette.Strawberry, 10);
            return b;
        });

        public static Mesh Scooper() => Prop.CachedMesh("scooper", b =>
        {
            b.Sphere(Vector3.zero, new Vector3(0.07f, 0.05f, 0.07f), 8, 14, _ => Palette.Steel);
            b.At(new Vector3(0, 0.03f, 0), Quaternion.Euler(0, 0, -60), Vector3.one)
                .Cylinder(Vector3.zero, 0.02f, 0.3f, Palette.Mint, 12);
            return b;
        });

        public static Mesh Whisk() => Prop.CachedMesh("whisk", b =>
        {
            for (int i = 0; i < 4; i++)
            {
                b.At(new Vector3(0, 0.12f, 0), Quaternion.Euler(0, i * 45, 90), new Vector3(1.2f, 0.65f, 1))
                    .Torus(Vector3.zero, 0.1f, 0.006f, 20, 4, (_, _) => Palette.Steel, 1f);
            }
            b.Reset().Cylinder(new Vector3(0, 0.2f, 0), 0.022f, 0.22f, Palette.Strawberry, 12);
            return b;
        });

        public static Mesh Stick() => Prop.CachedMesh("pop_stick", b =>
            b.RoundedBox(new Vector3(0, 0.1f, 0), new Vector3(0.04f, 0.2f, 0.01f), 0.009f, Palette.Wood, 3));

        // ---------- dessert vessels ----------

        public static Mesh Cone(string type) => Prop.CachedMesh("cone_" + type, b =>
        {
            Color a, c;
            switch (type)
            {
                case "cone_chocolate": a = Palette.Hex("#7A4A33"); c = Palette.Hex("#5C3424"); break;
                case "cone_sugar": a = Palette.Hex("#F7D08A"); c = Palette.Hex("#EAB86A"); break;
                case "cone_waffle": a = Palette.Waffle; c = Palette.WaffleDark; break;
                default: a = Palette.Hex("#F2C27E"); c = Palette.Hex("#DDA35E"); break;
            }
            var prof = P(0, 0, 0.015f, 0.02f, 0.11f, 0.36f, 0.125f, 0.38f, 0.125f, 0.42f, 0.1f, 0.42f, 0.0f, 0.41f);
            bool grid = type != "cone_sugar";
            b.Lathe(prof, 32, (u, v) =>
            {
                if (v > 0.55f) return Palette.Shade(a, 1.05f);
                if (!grid) return Mathf.Repeat(v * 10, 1) < 0.3f ? c : a;
                float g1 = Mathf.Repeat(u * 12 + v * 6, 1), g2 = Mathf.Repeat(u * 12 - v * 6, 1);
                return g1 < 0.16f || g2 < 0.16f ? c : a;
            });
            return b;
        });

        public static Mesh Cup(string style) => Prop.CachedMesh("cup_" + style, b =>
        {
            Color main = style switch
            {
                "cup_polka" => Palette.Strawberry,
                "cup_stripes" => Palette.Sky,
                _ => Palette.Hex("#FFFFFF"),
            };
            var inner = Palette.Cream;
            var prof = P(0, 0, 0.13f, 0, 0.14f, 0.01f, 0.18f, 0.28f, 0.19f, 0.3f, 0.175f, 0.3f, 0.165f, 0.27f, 0.125f, 0.03f, 0, 0.03f);
            b.Lathe(prof, 36, (u, v) =>
            {
                if (v > 0.6f) return inner;
                if (style == "cup_polka")
                {
                    float du = Mathf.Repeat(u * 10 + Mathf.Floor(v * 8) * 0.5f, 1) - 0.5f, dv = Mathf.Repeat(v * 8, 1) - 0.5f;
                    return du * du + dv * dv < 0.07f ? Palette.White : main;
                }
                if (style == "cup_stripes") return Mathf.Repeat(u * 9, 1) < 0.5f ? main : Palette.White;
                return v > 0.15f && v < 0.3f ? Palette.Strawberry : main;
            });
            return b;
        });

        public static Mesh SundaeGlass() => Prop.CachedMesh("sundae_glass", b =>
        {
            var prof = P(0, 0, 0.16f, 0, 0.16f, 0.02f, 0.03f, 0.04f, 0.025f, 0.16f, 0.12f, 0.24f, 0.2f, 0.4f, 0.21f, 0.5f, 0.2f, 0.5f, 0.19f, 0.41f, 0.11f, 0.255f, 0.0f, 0.24f);
            b.Lathe(prof, 36, (_, _) => Palette.Glass);
            return b;
        });

        public static Mesh DisplayPan() => Prop.CachedMesh("display_pan", b =>
            b.RoundedBox(Vector3.zero, new Vector3(0.75f, 0.12f, 0.5f), 0.03f, Palette.Steel, 3));

        public static Mesh PopsicleShape(string shape) => Prop.CachedMesh("pop_" + shape, b =>
        {
            switch (shape)
            {
                case "rocket":
                    b.Lathe(P(0.07f, 0, 0.08f, 0.05f, 0.08f, 0.2f, 0.05f, 0.28f, 0, 0.32f), 24, (_, _) => Color.white, true);
                    break;
                case "star":
                    {
                        var o = new List<Vector2>();
                        for (int i = 0; i < 10; i++)
                        {
                            float a = Mathf.PI / 2 + i * Mathf.PI / 5;
                            float r = i % 2 == 0 ? 0.15f : 0.075f;
                            o.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r + 0.15f));
                        }
                        b.Extrude(o, 0.06f, Color.white);
                        break;
                    }
                case "heart":
                    {
                        var o = new List<Vector2>();
                        for (int i = 0; i < 40; i++)
                        {
                            float t = i / 40f * Mathf.PI * 2;
                            float x = 16 * Mathf.Pow(Mathf.Sin(t), 3);
                            float y = 13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t);
                            o.Add(new Vector2(x * 0.009f, y * 0.009f + 0.15f));
                        }
                        o.Reverse();
                        b.Extrude(o, 0.06f, Color.white);
                        break;
                    }
                default:
                    b.RoundedBox(new Vector3(0, 0.15f, 0), new Vector3(0.16f, 0.3f, 0.06f), 0.06f, Color.white, 6);
                    break;
            }
            return b;
        });

        public static Mesh MoldTray(int cavities) => Prop.CachedMesh("mold_tray_" + cavities, b =>
        {
            float w = 0.28f * cavities + 0.08f;
            b.RoundedBox(new Vector3(0, -0.02f, 0), new Vector3(w, 0.04f, 0.2f), 0.02f, Palette.Hex("#BEEAF7"), 3);
            return b;
        });

        public static Mesh MoldShell() => Prop.CachedMesh("mold_shell", b =>
        {
            var c = new Color(0.75f, 0.92f, 1f, 0.45f);
            b.RoundedBox(new Vector3(0, 0.16f, 0), new Vector3(0.22f, 0.34f, 0.1f), 0.05f, c, 4);
            return b;
        });

        // ---------- machines ----------

        public static Mesh IceCreamMachine() => Prop.CachedMesh("ic_machine", b =>
        {
            var body = Palette.Strawberry;
            var trim = Palette.Cream;
            b.RoundedBox(new Vector3(0, 0.35f, 0), new Vector3(0.7f, 0.7f, 0.5f), 0.12f,
                p => p.y > 0.2f ? trim : body, 6);
            // hopper on top
            b.At(new Vector3(0, 0.7f, 0)).Lathe(P(0.12f, 0, 0.2f, 0.18f, 0.21f, 0.2f, 0.19f, 0.2f, 0.11f, 0.03f, 0, 0.03f), 28,
                (_, v) => v < 0.6f ? Palette.Steel : Palette.Hex("#B8C4D2"));
            // window
            b.Reset().RoundedBox(new Vector3(0, 0.38f, 0.25f), new Vector3(0.38f, 0.24f, 0.02f), 0.06f, Palette.Hex("#BFE7FF"), 3);
            // nozzle
            b.Cylinder(new Vector3(0, 0.08f, 0.24f), 0.05f, 0.08f, Palette.Steel, 16);
            // feet
            b.RoundedBox(new Vector3(-0.25f, 0.01f, 0), new Vector3(0.12f, 0.04f, 0.4f), 0.02f, Palette.Cocoa, 2);
            b.RoundedBox(new Vector3(0.25f, 0.01f, 0), new Vector3(0.12f, 0.04f, 0.4f), 0.02f, Palette.Cocoa, 2);
            return b;
        });

        public static Mesh BigButton(Color c) => Prop.CachedMesh("bigbutton_" + ColorUtility.ToHtmlStringRGB(c), b =>
        {
            b.Cylinder(Vector3.zero, 0.09f, 0.03f, Palette.Cream, 24);
            b.At(new Vector3(0, 0.03f, 0), Quaternion.identity, new Vector3(1, 0.5f, 1)).Sphere(Vector3.zero, 0.07f, c, 8, 16);
            return b;
        });

        public static Mesh FreezerBody() => Prop.CachedMesh("freezer_body", b =>
        {
            b.RoundedBox(new Vector3(0, 0.55f, 0), new Vector3(0.9f, 1.1f, 0.7f), 0.1f, p => p.z > 0.3f ? Palette.Hex("#E6F7FF") : Palette.Sky, 5);
            b.RoundedBox(new Vector3(0, 0.55f, 0.33f), new Vector3(0.74f, 0.94f, 0.06f), 0.05f, Palette.Hex("#D2EEFF"), 3);
            return b;
        });

        public static Mesh FreezerDoor() => Prop.CachedMesh("freezer_door", b =>
        {
            // hinge at local origin (left edge)
            b.RoundedBox(new Vector3(0.4f, 0.55f, 0.03f), new Vector3(0.8f, 1.0f, 0.06f), 0.06f, p => p.y > 0.3f ? Palette.White : Palette.Hex("#F3FBFF"), 4);
            b.RoundedBox(new Vector3(0.7f, 0.6f, 0.09f), new Vector3(0.05f, 0.3f, 0.05f), 0.02f, Palette.Strawberry, 2);
            // snowflake badge
            for (int i = 0; i < 3; i++)
                b.At(new Vector3(0.4f, 0.75f, 0.065f), Quaternion.Euler(0, 0, i * 60), Vector3.one)
                    .RoundedBox(Vector3.zero, new Vector3(0.18f, 0.025f, 0.01f), 0.01f, Palette.Sky, 2);
            return b;
        });

        public static Mesh BlenderBase() => Prop.CachedMesh("blender_base", b =>
        {
            b.RoundedBox(new Vector3(0, 0.09f, 0), new Vector3(0.32f, 0.18f, 0.32f), 0.06f, Palette.Mint, 4);
            b.At(new Vector3(0, 0.1f, 0.165f), Quaternion.Euler(90, 0, 0), Vector3.one).Cylinder(Vector3.zero, 0.035f, 0.02f, Palette.Strawberry, 16);
            return b;
        });

        public static Mesh BlenderJar() => Prop.CachedMesh("blender_jar", b =>
        {
            b.Lathe(P(0.1f, 0, 0.13f, 0.05f, 0.16f, 0.4f, 0.17f, 0.42f), 28, (_, _) => Palette.Glass);
            return b;
        });

        public static Mesh BlenderBlade() => Prop.CachedMesh("blender_blade", b =>
        {
            for (int i = 0; i < 4; i++)
                b.At(Vector3.zero, Quaternion.Euler(i % 2 == 0 ? 15 : -15, i * 90, 0), Vector3.one)
                    .RoundedBox(new Vector3(0.05f, 0, 0), new Vector3(0.1f, 0.01f, 0.03f), 0.005f, Palette.Steel, 2);
            return b;
        });

        public static Mesh Pedestal(Color c) => Prop.CachedMesh("pedestal_" + ColorUtility.ToHtmlStringRGB(c), b =>
        {
            b.Lathe(P(0, 0, 0.3f, 0, 0.32f, 0.03f, 0.32f, 0.06f, 0.3f, 0.08f, 0, 0.08f), 40,
                (u, _) => Mathf.Repeat(u * 16, 1) < 0.5f ? c : Palette.Lighten(c, 0.4f));
            return b;
        });
    }
}
