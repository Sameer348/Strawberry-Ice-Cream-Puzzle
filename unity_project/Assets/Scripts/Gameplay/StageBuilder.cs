using IceCreamWorld.Bridge;
using IceCreamWorld.Characters;
using IceCreamWorld.Procedural;
using IceCreamWorld.Props;
using UnityEngine;

namespace IceCreamWorld.Gameplay
{
    /// <summary>
    /// Builds the room for each mode: a candy-coloured shop interior for the
    /// studios and lab, a gelato corner, and an outdoor park for the truck.
    /// Unlocked shop / truck decorations are added from the owned items.
    /// Counter top is at y = 0; the camera looks from -Z towards +Z.
    /// </summary>
    public static class StageBuilder
    {
        struct Theme
        {
            public Color WallA, WallB, Floor, Counter, Trim;
        }

        static Theme ThemeFor(string mode) => mode switch
        {
            GameModes.StrawberryLab => new Theme { WallA = Palette.Hex("#FFE1EA"), WallB = Palette.Hex("#FFD0DD"), Floor = Palette.Hex("#F7C6D3"), Counter = Palette.Hex("#FFFFFF"), Trim = Palette.Strawberry },
            GameModes.ConeStudio => new Theme { WallA = Palette.Hex("#FFEBD6"), WallB = Palette.Hex("#FFDDBD"), Floor = Palette.Hex("#F2C9A0"), Counter = Palette.Hex("#FFF9F0"), Trim = Palette.WaffleDark },
            GameModes.CupStudio => new Theme { WallA = Palette.Hex("#E0F3FF"), WallB = Palette.Hex("#CBE9FF"), Floor = Palette.Hex("#BFDDF2"), Counter = Palette.Hex("#FFFFFF"), Trim = Palette.Sky },
            GameModes.SundaeStudio => new Theme { WallA = Palette.Hex("#F1E6FF"), WallB = Palette.Hex("#E5D3FF"), Floor = Palette.Hex("#D8C4F2"), Counter = Palette.Hex("#FFFFFF"), Trim = Palette.Lilac },
            GameModes.PopsicleFactory => new Theme { WallA = Palette.Hex("#FFF6CC"), WallB = Palette.Hex("#FFEDA3"), Floor = Palette.Hex("#F2DD8F"), Counter = Palette.Hex("#FFFFFF"), Trim = Palette.Hex("#FFB13B") },
            _ => new Theme { WallA = Palette.Hex("#E3FAEF"), WallB = Palette.Hex("#CFF5E2"), Floor = Palette.Hex("#BCE8D2"), Counter = Palette.Hex("#FFFFFF"), Trim = Palette.Hex("#3FBF8A") },
        };

        public static void Build(LevelContext ctx, bool outdoorTruck)
        {
            var root = ctx.Stage;
            var th = ThemeFor(ctx.Mode);

            // Counter (shared by every mode)
            var counterMesh = Prop.CachedMesh("counter_" + ColorUtility.ToHtmlStringRGB(th.Trim) + outdoorTruck, b =>
            {
                b.RoundedBox(new Vector3(0, -0.47f, 0.45f), new Vector3(3.4f, 0.9f, 1.5f), 0.06f,
                    p => p.y > 0.4f ? th.Counter : (Mathf.Repeat(p.x * 2.5f, 1) < 0.5f ? th.Trim : Palette.Lighten(th.Trim, 0.5f)), 4);
                b.RoundedBox(new Vector3(0, -0.015f, 0.45f), new Vector3(3.45f, 0.04f, 1.55f), 0.02f, th.Counter, 2);
                return b;
            });
            Prop.Make("Counter", counterMesh, root);

            if (outdoorTruck) BuildTruckScene(ctx, th);
            else BuildRoom(ctx, th);

            // Spots on the counter (kept within the portrait camera's width)
            ctx.Spots["left"] = new Vector3(-0.36f, 0, 0.05f);
            ctx.Spots["centre"] = new Vector3(0, 0, 0.05f);
            ctx.Spots["right"] = new Vector3(0.36f, 0, 0.05f);
            ctx.Spots["backLeft"] = new Vector3(-0.42f, 0, 0.55f);
            ctx.Spots["back"] = new Vector3(0, 0, 0.6f);
            ctx.Spots["backRight"] = new Vector3(0.45f, 0, 0.55f);
            ctx.Spots["present"] = new Vector3(0, 0.08f, 0.2f);
            ctx.Spots["customer"] = new Vector3(0, -0.5f, 1.55f);
            ctx.Spots["customerEnter"] = new Vector3(-2.2f, -0.5f, 1.8f);
            ctx.Spots["customerExit"] = new Vector3(2.2f, -0.5f, 1.8f);

            if (!outdoorTruck)
            {
                ctx.Chef = CharacterBuilder.Build(CharacterBuilder.Chef, root);
                ctx.Chef.transform.position = new Vector3(0.78f, -0.92f, 1.9f);
                ctx.Chef.transform.rotation = Quaternion.Euler(0, 200, 0);
                ctx.Chef.SetMood(Mood.Wave, 1.6f);
            }
        }

        static Mesh P2(string key, System.Func<MeshBuilder, MeshBuilder> f) => Prop.CachedMesh(key, f);

        static void BuildRoom(LevelContext ctx, Theme th)
        {
            var root = ctx.Stage;
            var floor = P2("floor_" + ColorUtility.ToHtmlStringRGB(th.Floor), b =>
                b.RoundedBox(new Vector3(0, -0.97f, 1.5f), new Vector3(8f, 0.1f, 6f), 0.02f,
                    p => (Mathf.FloorToInt(p.x * 2.5f + 100) + Mathf.FloorToInt(p.z * 2.5f + 100)) % 2 == 0 ? th.Floor : Palette.Lighten(th.Floor, 0.45f), 2));
            Prop.Make("Floor", floor, root, null, Prop.Col.None, false);

            var wall = P2("wall_" + ColorUtility.ToHtmlStringRGB(th.WallA), b =>
            {
                b.RoundedBox(new Vector3(0, 1.1f, 2.6f), new Vector3(8f, 4.4f, 0.1f), 0.02f,
                    p => p.y < -0.9f ? th.Trim : (Mathf.Repeat(p.x * 2f, 1) < 0.5f ? th.WallA : th.WallB), 2);
                // window with sky
                b.RoundedBox(new Vector3(-0.7f, 1.35f, 2.54f), new Vector3(1.0f, 0.8f, 0.04f), 0.08f, Palette.White, 3);
                b.RoundedBox(new Vector3(-0.7f, 1.35f, 2.52f), new Vector3(0.86f, 0.66f, 0.03f), 0.06f, Palette.Hex("#BFE9FF"), 3);
                b.RoundedBox(new Vector3(-0.7f, 1.35f, 2.5f), new Vector3(0.04f, 0.66f, 0.03f), 0.01f, Palette.White, 2);
                // shelf with jars
                b.RoundedBox(new Vector3(0.75f, 1.0f, 2.45f), new Vector3(1.1f, 0.05f, 0.22f), 0.02f, Palette.Wood, 2);
                for (int i = 0; i < 4; i++)
                {
                    var c = Palette.Rainbow[(i * 2) % Palette.Rainbow.Length];
                    b.At(new Vector3(0.38f + i * 0.25f, 1.03f, 2.45f), Quaternion.identity, Vector3.one * 0.7f)
                        .Lathe(new System.Collections.Generic.List<Vector2> { new(0, 0), new(0.1f, 0), new(0.11f, 0.03f), new(0.11f, 0.2f), new(0.08f, 0.24f), new(0, 0.24f) }, 16,
                            (_, v) => v < 0.75f ? c : Palette.White);
                }
                b.Reset();
                return b;
            });
            Prop.Make("Wall", wall, root, null, Prop.Col.None, false);

            // Side walls for depth on wide tablets
            var side = P2("side_" + ColorUtility.ToHtmlStringRGB(th.WallB), b =>
            {
                b.RoundedBox(new Vector3(-2.4f, 1.1f, 1f), new Vector3(0.1f, 4.4f, 3.4f), 0.02f, th.WallB, 2);
                b.RoundedBox(new Vector3(2.4f, 1.1f, 1f), new Vector3(0.1f, 4.4f, 3.4f), 0.02f, th.WallB, 2);
                return b;
            });
            Prop.Make("SideWalls", side, root, null, Prop.Col.None, false);

            if (ctx.Mode == GameModes.GelatoTruck) BuildGelatoCase(ctx);
            AddShopDecor(ctx);
        }

        static void BuildGelatoCase(LevelContext ctx)
        {
            // Glass display case at the back of the counter with gelato trays.
            var glass = P2("gelato_case_glass", b =>
            {
                b.RoundedBox(new Vector3(0, 0.22f, 0.95f), new Vector3(1.6f, 0.44f, 0.5f), 0.04f, Palette.Glass, 2);
                return b;
            });
            var trays = Prop.Group("GelatoTrays", ctx.Stage).transform;
            string[] flavors = { "pistachio", "lemon", "strawberry", "chocolate" };
            for (int i = 0; i < flavors.Length; i++)
            {
                var heap = Prop.Make("Gelato_" + flavors[i], FoodMeshes.GelatoHeap(), trays, Materials.Glossy);
                heap.transform.position = new Vector3(-0.6f + i * 0.4f, 0.09f, 0.95f);
                heap.transform.localScale = new Vector3(0.55f, 1f, 0.9f);
                Prop.Tint(heap.GetComponent<Renderer>(), Palette.FlavorColor(flavors[i]));
            }
            Prop.Make("CaseGlass", glass, ctx.Stage, Materials.Transparent, Prop.Col.None, false);
        }

        static void AddShopDecor(LevelContext ctx)
        {
            var root = ctx.Stage;
            if (ctx.Owns("shop_strawberry_lamp"))
            {
                var lamp = P2("decor_lamp", b =>
                {
                    b.Cylinder(new Vector3(0, 0.25f, 0), 0.008f, 0.6f, Palette.Ink, 6);
                    b.At(new Vector3(0, 0, 0), Quaternion.Euler(180, 0, 0), Vector3.one * 1.3f);
                    b.Lathe(new System.Collections.Generic.List<Vector2> { new(0.02f, -0.05f), new(0.13f, 0.0f), new(0.15f, 0.12f), new(0.1f, 0.25f), new(0, 0.28f) }, 24,
                        (u, v) => v > 0.85f ? Palette.Leaf : (Mathf.Repeat(u * 9 + v * 5, 1) < 0.12f ? Palette.Lemon : Palette.Strawberry));
                    b.Reset();
                    return b;
                });
                var go = Prop.Make("StrawberryLamp", lamp, root, null, Prop.Col.None, false);
                go.transform.position = new Vector3(0.25f, 1.7f, 1.3f);
            }
            if (ctx.Owns("shop_cloud_shelf"))
            {
                var cloud = P2("decor_cloud", b =>
                {
                    b.Sphere(new Vector3(0, 0, 0), new Vector3(0.22f, 0.15f, 0.08f), 8, 14, _ => Palette.White);
                    b.Sphere(new Vector3(0.2f, -0.03f, 0), new Vector3(0.16f, 0.12f, 0.08f), 8, 14, _ => Palette.White);
                    b.Sphere(new Vector3(-0.2f, -0.04f, 0), new Vector3(0.14f, 0.1f, 0.08f), 8, 14, _ => Palette.White);
                    b.Sphere(new Vector3(0.05f, 0.1f, 0.05f), 0.03f, Palette.Ink, 4, 6);
                    return b;
                });
                var go = Prop.Make("CloudShelf", cloud, root, null, Prop.Col.None, false);
                go.transform.position = new Vector3(-0.75f, 0.65f, 2.5f);
            }
            if (ctx.Owns("shop_party_bunting")) AddBunting(root, new Vector3(-1.6f, 1.95f, 2.45f), new Vector3(1.6f, 1.95f, 2.45f), 11);
            if (ctx.Owns("shop_popsicle_sign"))
            {
                var sign = P2("decor_pop_sign", b =>
                {
                    b.RoundedBox(new Vector3(0, 0, 0), new Vector3(0.36f, 0.5f, 0.06f), 0.15f, Palette.Hex("#FF9A2E"), 5);
                    b.RoundedBox(new Vector3(0, -0.07f, 0.035f), new Vector3(0.3f, 0.08f, 0.02f), 0.03f, Palette.Strawberry, 2);
                    b.RoundedBox(new Vector3(0, -0.33f, 0), new Vector3(0.07f, 0.2f, 0.03f), 0.02f, Palette.Wood, 2);
                    return b;
                });
                var go = Prop.Make("PopsicleSign", sign, root, null, Prop.Col.None, false);
                go.transform.position = new Vector3(1.0f, 1.55f, 2.5f);
                go.transform.rotation = Quaternion.Euler(0, 0, -10);
            }
        }

        static void AddBunting(Transform root, Vector3 from, Vector3 to, int flags)
        {
            var flag = P2("bunting_flag", b =>
                b.Extrude(new System.Collections.Generic.List<Vector2> { new(-0.07f, 0), new(0, -0.14f), new(0.07f, 0) }, 0.01f, Color.white));
            var g = Prop.Group("Bunting", root).transform;
            for (int i = 0; i < flags; i++)
            {
                float t = (i + 0.5f) / flags;
                var p = Vector3.Lerp(from, to, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.18f;
                var f = Prop.Make("Flag", flag, g, null, Prop.Col.None, false);
                f.transform.position = p;
                Prop.Tint(f.GetComponent<Renderer>(), Palette.Rainbow[i % Palette.Rainbow.Length]);
            }
        }

        static void BuildTruckScene(LevelContext ctx, Theme th)
        {
            var root = ctx.Stage;
            // Park: grass, path, trees and sky backdrop.
            var ground = P2("truck_ground", b =>
            {
                b.RoundedBox(new Vector3(0, -0.97f, 3f), new Vector3(14f, 0.1f, 9f), 0.02f,
                    p => Mathf.Abs(p.z - 1.75f) < 0.6f ? Palette.Hex("#F3DDB5") : Color.Lerp(Palette.Hex("#8EDB7A"), Palette.Hex("#7ACC6A"), Mathf.PerlinNoise(p.x * 1.5f, p.z * 1.5f)), 3);
                return b;
            });
            Prop.Make("Ground", ground, root, null, Prop.Col.None, false);
            var sky = P2("truck_sky", b =>
                b.RoundedBox(new Vector3(0, 2f, 7f), new Vector3(16f, 7f, 0.1f), 0.02f,
                    p => Color.Lerp(Palette.Hex("#BFE9FF"), Palette.Hex("#8FD3FF"), Mathf.Clamp01((p.y + 1f) / 5f)), 2));
            Prop.Make("Sky", sky, root, null, Prop.Col.None, false);
            var tree = P2("tree", b =>
            {
                b.Cylinder(new Vector3(0, 0, 0), 0.08f, 0.6f, Palette.Hex("#A0663C"), 10);
                b.Sphere(new Vector3(0, 0.85f, 0), 0.4f, Palette.Hex("#6CCB5F"), 10, 14);
                b.Sphere(new Vector3(0.25f, 0.65f, 0.05f), 0.28f, Palette.Hex("#7AD96A"), 8, 12);
                b.Sphere(new Vector3(-0.25f, 0.7f, 0f), 0.26f, Palette.Hex("#5FBF54"), 8, 12);
                return b;
            });
            for (int i = 0; i < 5; i++)
            {
                var t = Prop.Make("Tree", tree, root, null, Prop.Col.None, false);
                t.transform.position = new Vector3(-3f + i * 1.5f + (i % 2) * 0.3f, -0.92f, 4.2f + (i % 2) * 0.8f);
                t.transform.localScale = Vector3.one * (1.1f + (i % 3) * 0.2f);
            }

            // Truck window frame and awning around the serving counter.
            bool stripes = ctx.Owns("truck_stripes");
            var frame = P2("truck_frame_" + stripes, b =>
            {
                var body = Palette.Hex("#FFFFFF");
                b.RoundedBox(new Vector3(-1.55f, 0.9f, 0f), new Vector3(0.5f, 1.9f, 0.2f), 0.06f, body, 3);
                b.RoundedBox(new Vector3(1.55f, 0.9f, 0f), new Vector3(0.5f, 1.9f, 0.2f), 0.06f, body, 3);
                b.RoundedBox(new Vector3(0, 1.95f, 0f), new Vector3(3.6f, 0.35f, 0.25f), 0.08f, th.Trim, 3);
                // awning (striped once unlocked)
                b.At(new Vector3(0, 1.75f, 0.35f), Quaternion.Euler(-25, 0, 0), Vector3.one)
                    .RoundedBox(Vector3.zero, new Vector3(3.6f, 0.04f, 0.8f), 0.02f,
                        p => stripes ? (Mathf.Repeat(p.x * 3f, 1) < 0.5f ? Palette.Strawberry : Palette.White) : Palette.Mint, 2);
                b.Reset();
                // scalloped edge
                for (int i = 0; i < 18; i++)
                    b.Sphere(new Vector3(-1.7f + i * 0.2f, 1.55f, 0.72f), new Vector3(0.1f, 0.07f, 0.03f), 4, 8,
                        _ => stripes && i % 2 == 0 ? Palette.Strawberry : Palette.White);
                return b;
            });
            var fr = Prop.Make("TruckFrame", frame, root, null, Prop.Col.None, false);
            fr.transform.position = new Vector3(0, 0, -0.15f);

            if (ctx.Owns("truck_balloons"))
            {
                var balloon = P2("balloon", b =>
                {
                    b.Sphere(new Vector3(0, 0.55f, 0), new Vector3(0.14f, 0.17f, 0.14f), 10, 14, _ => Color.white);
                    b.Cylinder(new Vector3(0, 0, 0), 0.004f, 0.4f, Palette.Ink, 4);
                    return b;
                });
                for (int i = 0; i < 3; i++)
                {
                    var bl = Prop.Make("Balloon", balloon, root, null, Prop.Col.None, false);
                    bl.transform.position = new Vector3(-1.5f + i * 0.12f, 1.85f + (i % 2) * 0.1f, -0.1f);
                    bl.transform.rotation = Quaternion.Euler(0, 0, -10 + i * 10);
                    Prop.Tint(bl.GetComponent<Renderer>(), Palette.Rainbow[i * 2]);
                    bl.AddComponent<Bobber>();
                }
            }
            if (ctx.Owns("truck_star_lights"))
            {
                var g = Prop.Group("StarLights", root).transform;
                for (int i = 0; i < 12; i++)
                {
                    float t = i / 11f;
                    var s = Prop.Make("Light", FoodMeshes.Star(), g, Materials.Glossy, Prop.Col.None, false);
                    s.transform.position = new Vector3(-1.6f + t * 3.2f, 1.5f - Mathf.Sin(t * Mathf.PI) * 0.12f, 0.75f);
                    s.transform.localScale = Vector3.one * 0.5f;
                    Prop.Tint(s.GetComponent<Renderer>(), i % 2 == 0 ? Palette.Lemon : Palette.White);
                    s.AddComponent<Bobber>().Twinkle = true;
                }
            }

            // Freezer tubs stay inside the truck for scooping.
            AddShopDecor(ctx);
        }
    }

    /// <summary>Gentle floating motion for balloons; twinkle for lights.</summary>
    public class Bobber : MonoBehaviour
    {
        public bool Twinkle;
        Vector3 _base;
        Vector3 _scale;
        float _phase;

        void Start()
        {
            _base = transform.localPosition;
            _scale = transform.localScale;
            _phase = Random.value * 6f;
        }

        void Update()
        {
            float t = Time.time + _phase;
            if (Twinkle) transform.localScale = _scale * (0.85f + 0.15f * Mathf.Sin(t * 4f));
            else transform.localPosition = _base + new Vector3(Mathf.Sin(t * 0.8f) * 0.02f, Mathf.Sin(t * 1.3f) * 0.03f, 0);
        }
    }
}
