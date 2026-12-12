using System.Collections.Generic;
using IceCreamWorld.Audio;
using IceCreamWorld.Gameplay.Steps;
using IceCreamWorld.Procedural;
using IceCreamWorld.Props;
using UnityEngine;

namespace IceCreamWorld.Gameplay.Levels
{
    public class BlenderRig { public Transform Root, Jar, Blade, Button; public Renderer Contents; }
    public class MachineRig { public Transform Root, Button; public Renderer Hopper; }
    public class FreezerRig { public Transform Root, Door, Button; public Vector3 Inside; }

    /// <summary>Spawning helpers, item names and topping placement shared by all recipes.</summary>
    public static class Kit
    {
        // ---------- names (labels / emoji are shown by Flutter) ----------

        static readonly Dictionary<string, (string label, string emoji)> Names = new()
        {
            { "strawberry", ("Strawberry", "🍓") }, { "vanilla", ("Vanilla", "🤍") }, { "chocolate", ("Chocolate", "🍫") },
            { "banana", ("Banana", "🍌") }, { "mint", ("Mint", "🌿") }, { "caramel", ("Caramel", "🍯") },
            { "orange", ("Orange", "🍊") }, { "watermelon", ("Watermelon", "🍉") }, { "mango", ("Mango", "🥭") },
            { "pistachio", ("Pistachio", "💚") }, { "lemon", ("Lemon", "🍋") }, { "blueberry", ("Blueberry", "🫐") },
            { "cheesecake", ("Cheesecake", "🍰") },
            { "cone_classic", ("Classic cone", "🍦") }, { "cone_waffle", ("Waffle cone", "🧇") },
            { "cone_chocolate", ("Chocolate cone", "🍫") }, { "cone_sugar", ("Sugar cone", "🍬") },
            { "cup_plain", ("Plain cup", "🥛") }, { "cup_polka", ("Polka-dot cup", "🔴") },
            { "cup_stripes", ("Striped cup", "🎏") }, { "cup_sundae_glass", ("Sundae glass", "🍸") },
            { "syrup", ("Chocolate syrup", "🍫") }, { "sprinkles", ("Sprinkles", "✨") }, { "choco_chips", ("Choco chips", "🍪") },
            { "rainbow", ("Rainbow stars", "🌈") }, { "wafer", ("Wafer", "🧇") }, { "fruit", ("Fruit pieces", "🍑") },
            { "cherry", ("Cherry", "🍒") }, { "nuts", ("Nuts", "🥜") }, { "berries", ("Berries", "🫐") },
            { "whipped", ("Whipped cream", "☁️") }, { "strawberry_slice", ("Strawberry slices", "🍓") },
            { "wafer_roll", ("Wafer roll", "🥢") },
        };

        public static string Label(string id) => Names.TryGetValue(id, out var n) ? n.label : id;
        public static string Emoji(string id) => Names.TryGetValue(id, out var n) ? n.emoji : "⭐";
        public static Choice ChoiceFor(string id) => new(id, Label(id), Emoji(id));

        static readonly string[] FlavorOrder =
            { "strawberry", "chocolate", "vanilla", "banana", "mint", "caramel", "orange", "watermelon", "mango", "pistachio", "lemon" };
        static readonly string[] ToppingOrder =
            { "syrup", "sprinkles", "choco_chips", "rainbow", "wafer", "fruit", "cherry", "nuts", "berries" };

        /// <summary>Featured flavours first, then owned ones, without duplicates.</summary>
        public static List<string> Flavors(LevelContext ctx, int max, params string[] featured)
        {
            var list = new List<string>();
            foreach (var f in featured) if (!list.Contains(f)) list.Add(f);
            foreach (var f in FlavorOrder)
                if (list.Count < max && !list.Contains(f) && ctx.Owns("flavor_" + f)) list.Add(f);
            if (list.Count > max) list.RemoveRange(max, list.Count - max);
            return list;
        }

        public static List<string> ToppingIds(LevelContext ctx, int max, params string[] featured)
        {
            var list = new List<string>();
            foreach (var f in featured) if (!list.Contains(f)) list.Add(f);
            foreach (var t in ToppingOrder)
                if (list.Count < max && !list.Contains(t) && ctx.Owns("topping_" + t)) list.Add(t);
            if (list.Count > max) list.RemoveRange(max, list.Count - max);
            return list;
        }

        public static List<Choice> ConeChoices(LevelContext ctx)
        {
            var c = new List<Choice> { ChoiceFor("cone_classic") };
            foreach (var id in new[] { "cone_waffle", "cone_chocolate", "cone_sugar" })
                if (ctx.Owns(id)) c.Add(ChoiceFor(id));
            return c;
        }

        public static List<Choice> CupChoices(LevelContext ctx)
        {
            var c = new List<Choice> { ChoiceFor("cup_plain") };
            foreach (var id in new[] { "cup_polka", "cup_stripes", "cup_sundae_glass" })
                if (ctx.Owns(id)) c.Add(ChoiceFor(id));
            return c;
        }

        // ---------- spawning ----------

        public static Transform Spawn(LevelContext ctx, string name, Mesh mesh, Vector3 pos, float scale = 1f, float yRot = 0f,
            Material mat = null, bool pop = true, Transform parent = null)
        {
            var go = Prop.Make(name, mesh, parent != null ? parent : ctx.Stage, mat);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yRot, 0);
            go.transform.localScale = Vector3.one * scale;
            if (pop) Wiggle.PopIn(go.transform);
            return go.transform;
        }

        /// <summary>Slides an object off the counter and hides it.</summary>
        public static void Away(Transform t, float dir = 1f)
        {
            if (t == null) return;
            foreach (var c in t.GetComponentsInChildren<Collider>()) c.enabled = false;
            Wiggle.FlyTo(t, t.position + new Vector3(2.6f * dir, 0.4f, 0.3f), 0.5f, 0.2f, () =>
            {
                if (t != null) t.gameObject.SetActive(false);
            });
        }

        public static void Away(LevelContext ctx, params string[] bagKeys)
        {
            int i = 0;
            foreach (var k in bagKeys)
            {
                var t = ctx.Get<Transform>(k);
                if (t != null && t.gameObject.activeSelf) Away(t, i++ % 2 == 0 ? -1 : 1);
            }
        }

        public static BlenderRig Blender(LevelContext ctx, Vector3 pos, float scale = 0.9f)
        {
            var rig = new BlenderRig();
            rig.Root = Spawn(ctx, "Blender", KitchenMeshes.BlenderBase(), pos, scale, 180);
            rig.Jar = Prop.Make("Jar", KitchenMeshes.BlenderJar(), rig.Root, Materials.Transparent, Prop.Col.None, false).transform;
            rig.Jar.localPosition = new Vector3(0, 0.18f, 0);
            rig.Blade = Prop.Make("Blade", KitchenMeshes.BlenderBlade(), rig.Jar).transform;
            rig.Blade.localPosition = new Vector3(0, 0.04f, 0);
            var contents = Prop.Make("Contents", KitchenMeshes.LiquidColumn(), rig.Jar, Materials.Glossy, Prop.Col.None, false);
            contents.transform.localPosition = new Vector3(0, 0.03f, 0);
            contents.transform.localScale = new Vector3(0.13f, 0.0001f, 0.13f);
            rig.Contents = contents.GetComponent<Renderer>();
            Prop.Tint(rig.Contents, Palette.FlavorColor("milk"));
            rig.Button = Spawn(ctx, "BlendButton", KitchenMeshes.BigButton(Palette.Strawberry), pos + new Vector3(-0.24f, 0, -0.16f), 1f);
            ctx.Set("blender", rig.Root);
            ctx.Set("blenderButton", rig.Button);
            return rig;
        }

        public static void SetFill(Renderer liquid, float height)
        {
            var s = liquid.transform.localScale;
            liquid.transform.localScale = new Vector3(s.x, Mathf.Max(0.0001f, height), s.z);
        }

        public static MachineRig Machine(LevelContext ctx, Vector3 pos, float scale = 0.75f)
        {
            var rig = new MachineRig();
            rig.Root = Spawn(ctx, "IceCreamMachine", KitchenMeshes.IceCreamMachine(), pos, scale, 180);
            var hop = Prop.Make("HopperFill", KitchenMeshes.LiquidDisc(), rig.Root, Materials.Glossy, Prop.Col.None, false);
            hop.transform.localPosition = new Vector3(0, 0.74f, 0);
            hop.transform.localScale = new Vector3(0.0001f, 1, 0.0001f);
            rig.Hopper = hop.GetComponent<Renderer>();
            rig.Button = Spawn(ctx, "MachineButton", KitchenMeshes.BigButton(Palette.Mint), pos + new Vector3(0.4f, 0, -0.2f), 1.1f);
            ctx.Set("machine", rig.Root);
            ctx.Set("machineButton", rig.Button);
            return rig;
        }

        public static FreezerRig Freezer(LevelContext ctx, Vector3 pos, float scale = 0.5f)
        {
            var rig = new FreezerRig();
            rig.Root = Spawn(ctx, "Freezer", KitchenMeshes.FreezerBody(), pos, scale, 180);
            rig.Door = Prop.Make("Door", KitchenMeshes.FreezerDoor(), rig.Root).transform;
            rig.Door.localPosition = new Vector3(-0.4f, 0, 0.36f);
            rig.Button = Spawn(ctx, "FreezerButton", KitchenMeshes.BigButton(Palette.Sky), pos + new Vector3(-0.36f, 0, -0.24f), 1.1f);
            rig.Inside = pos + new Vector3(0, 0.22f, 0.02f);
            ctx.Set("freezer", rig.Root);
            ctx.Set("freezerButton", rig.Button);
            return rig;
        }

        public static void SetDoor(FreezerRig f, float open01) =>
            f.Door.localRotation = Quaternion.Euler(0, -100f * Mathf.Clamp01(open01), 0);

        /// <summary>A tub full of ice cream / gelato that can be scooped.</summary>
        public static Transform FilledTub(LevelContext ctx, string flavor, Vector3 pos, float scale = 0.7f)
        {
            var tub = Spawn(ctx, "Tub_" + flavor, KitchenMeshes.Tub(flavor, Palette.FlavorColor(flavor)), pos, scale);
            var heap = Prop.Make("IceCream", FoodMeshes.GelatoHeap(), tub, Materials.Glossy);
            heap.transform.localPosition = new Vector3(0, 0.17f, 0);
            heap.transform.localScale = new Vector3(0.5f, 0.9f, 0.75f);
            Prop.Tint(heap.GetComponent<Renderer>(), Palette.FlavorColor(flavor));
            Prop.AddTapTarget(tub.gameObject, 0.28f, new Vector3(0, 0.15f, 0));
            return tub;
        }

        /// <summary>Row of tubs along the back of the counter for scooping.</summary>
        public static List<(string, Transform)> TubRow(LevelContext ctx, List<string> flavors)
        {
            var existing = ctx.Get<List<(string, Transform)>>("tubRow");
            if (existing != null) return existing;
            var list = new List<(string, Transform)>();
            int n = flavors.Count;
            float spacing = n >= 4 ? 0.3f : 0.36f;
            for (int i = 0; i < n; i++)
            {
                var x = (i - (n - 1) / 2f) * spacing;
                list.Add((flavors[i], FilledTub(ctx, flavors[i], new Vector3(x, 0, 0.6f), n >= 4 ? 0.62f : 0.7f)));
            }
            ctx.Set("tubRow", list);
            return list;
        }

        public static Transform ConeStand(LevelContext ctx, Vector3 pos)
        {
            // A chunky holder the cone tip sits in (cone origin is placed at +0.06).
            var mesh = Prop.CachedMesh("cone_holder", b =>
            {
                b.Lathe(new List<Vector2>
                {
                    new(0, 0), new(0.1f, 0), new(0.11f, 0.02f), new(0.07f, 0.05f), new(0.06f, 0.12f),
                    new(0.075f, 0.14f), new(0.07f, 0.15f), new(0.045f, 0.15f), new(0.035f, 0.1f), new(0, 0.1f),
                }, 28, (u, v) => v < 0.2f ? Palette.Strawberry : Mathf.Repeat(u * 8, 1) < 0.5f ? Palette.White : Palette.Lighten(Palette.Strawberry, 0.4f));
                return b;
            });
            return Spawn(ctx, "ConeStand", mesh, pos, 1f);
        }

        /// <summary>Creates the treat from a chosen cone / cup id at a counter position.</summary>
        public static Dessert MakeVessel(LevelContext ctx, string id, Vector3 pos)
        {
            Dessert d;
            if (id.StartsWith("cone_"))
            {
                ctx.Set("coneStand", ConeStand(ctx, pos));
                d = Dessert.Create(VesselKind.Cone, id, ctx.Stage, pos + new Vector3(0, 0.06f, 0));
            }
            else if (id == "cup_sundae_glass") d = Dessert.Create(VesselKind.SundaeGlass, id, ctx.Stage, pos);
            else d = Dessert.Create(VesselKind.Cup, id, ctx.Stage, pos);
            d.transform.rotation = Quaternion.Euler(0, 180, 0);
            Wiggle.PopIn(d.transform);
            ctx.Dessert = d;
            GameAudio.Instance?.Play("sfx_pop");
            return d;
        }

        // ---------- toppings ----------

        public static List<DecorateStep.Topping> Toppings(LevelContext ctx, int max, params string[] featured)
        {
            var list = new List<DecorateStep.Topping>();
            foreach (var id in ToppingIds(ctx, max, featured))
            {
                var tid = id;
                list.Add(new DecorateStep.Topping
                {
                    Id = tid, Label = Label(tid), Emoji = Emoji(tid),
                    Place = (c, p) => PlaceTopping(c, tid, p),
                });
            }
            return list;
        }

        static Vector3 Jitter(Dessert d, Vector3 p, float r) =>
            d.SurfacePoint(p + new Vector3(Random.Range(-r, r), 0, Random.Range(-r, r)));

        public static void PlaceTopping(LevelContext ctx, string id, Vector3 p)
        {
            var d = ctx.Dessert;
            if (d == null) return;
            var fx = Fx.Fx.Instance;
            var audio = GameAudio.Instance;
            switch (id)
            {
                case "syrup":
                    d.PlaceTopping(id, FoodMeshes.SauceBlob(), p, Palette.SauceColor("chocolate"), 0.45f, true);
                    audio?.Play("sfx_syrup");
                    break;
                case "sprinkles":
                    for (int i = 0; i < 7; i++)
                        d.PlaceTopping(id, FoodMeshes.Sprinkle(), Jitter(d, p, 0.05f), Palette.Rainbow[i % Palette.Rainbow.Length]);
                    fx?.Sprinkles(p + Vector3.up * 0.1f, Palette.Rainbow, 10);
                    audio?.Play("sfx_sprinkle");
                    break;
                case "rainbow":
                    for (int i = 0; i < 3; i++)
                        d.PlaceTopping(id, FoodMeshes.Star(), Jitter(d, p, 0.04f), Palette.Rainbow[Random.Range(0, Palette.Rainbow.Length)], 0.4f, true);
                    fx?.Sparkle(p, 6);
                    audio?.Play("sfx_sprinkle");
                    break;
                case "choco_chips":
                    for (int i = 0; i < 4; i++) d.PlaceTopping(id, FoodMeshes.ChocoChip(), Jitter(d, p, 0.04f), null, 0.9f);
                    audio?.Play("sfx_pop");
                    break;
                case "nuts":
                    for (int i = 0; i < 4; i++) d.PlaceTopping(id, FoodMeshes.Nut(), Jitter(d, p, 0.04f), null, 0.9f);
                    audio?.Play("sfx_pop");
                    break;
                case "fruit":
                    for (int i = 0; i < 3; i++)
                    {
                        var col = i == 0 ? Palette.Hex("#FFB25E") : i == 1 ? Palette.Hex("#9BD65C") : Palette.Hex("#FF6F91");
                        d.PlaceTopping(id, FoodMeshes.FruitCube("fruit" + i, col), Jitter(d, p, 0.04f), null, 0.8f);
                    }
                    audio?.Play("sfx_pop");
                    break;
                case "berries":
                    for (int i = 0; i < 3; i++) d.PlaceTopping(id, FoodMeshes.Blueberry(), Jitter(d, p, 0.04f), null, 0.5f, true);
                    audio?.Play("sfx_pop");
                    break;
                case "cherry":
                    d.PlaceTopping(id, FoodMeshes.Cherry(), p, null, 0.7f, true);
                    audio?.Play("sfx_pop");
                    break;
                case "wafer":
                    {
                        var w = d.PlaceTopping(id, FoodMeshes.Wafer(), p, null, 0.7f);
                        w.localRotation = Quaternion.Euler(Random.Range(-25, 25), Random.Range(0, 360), Random.Range(-25, 25));
                        audio?.Play("sfx_decorate");
                        break;
                    }
                case "wafer_roll":
                    {
                        var w = d.PlaceTopping(id, FoodMeshes.WaferRoll(), p, null, 0.8f);
                        w.localRotation = Quaternion.Euler(Random.Range(-30, 30), 0, Random.Range(-30, 30));
                        audio?.Play("sfx_decorate");
                        break;
                    }
                case "whipped":
                    d.PlaceTopping(id, FoodMeshes.WhippedCream(), p, null, 0.45f, true);
                    audio?.Play("sfx_syrup");
                    break;
                case "strawberry_slice":
                    {
                        var s = d.PlaceTopping(id, FoodMeshes.StrawberrySlice(), p, null, 0.45f, true);
                        s.localRotation = Quaternion.Euler(Random.Range(-40, -10), Random.Range(0, 360), 0);
                        audio?.Play("sfx_pop");
                        break;
                    }
                default:
                    d.PlaceTopping(id, FoodMeshes.ChocolatePiece(), p, null, 0.7f);
                    audio?.Play("sfx_pop");
                    break;
            }
        }
    }
}
