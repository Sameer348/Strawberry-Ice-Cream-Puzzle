using System.Collections.Generic;
using IceCreamWorld.Audio;
using IceCreamWorld.Gameplay.Steps;
using IceCreamWorld.Procedural;
using IceCreamWorld.Props;
using UnityEngine;

namespace IceCreamWorld.Gameplay.Levels
{
    public static partial class LevelLibrary
    {
        // ------------------------------------------------------------------
        // Popsicle Factory: cut, blend, pour into moulds, sticks, freeze, unmould
        // ------------------------------------------------------------------

        static List<Step> PopsicleFactory(int n)
        {
            const int Molds = 3;
            string[] juiceKey = { "orange", "watermelon", "mango", "strawberry", "banana" };
            string juice = juiceKey[n - 1];
            Color juiceColor = n == 3 ? Mix("mango", "milk", 0.35f) : Palette.FlavorColor(juice);
            Color[] moldColors = n == 4
                ? new[] { Palette.FlavorColor("strawberry"), Palette.FlavorColor("mango"), Palette.FlavorColor("blueberry") }
                : new[] { juiceColor, juiceColor, juiceColor };

            var steps = new List<Step>();

            // 1. shape
            steps.Add(new ChooseStep("Pick a popsicle shape!", _ =>
            {
                var list = new List<Choice> { new("classic", "Classic", "🍭") };
                if (n >= 2) list.Add(new Choice("rocket", "Rocket", "🚀"));
                if (n >= 3) list.Add(new Choice("star", "Star", "⭐"));
                if (n >= 4) list.Add(new Choice("heart", "Heart", "💖"));
                return list;
            }, (c, id) =>
            {
                c.Set("shape", id);
                Focus(new Vector3(0, 0.1f, 0.3f), 2.0f, 1.0f, 48);
            }));

            // 2. cut the fruit
            steps.Add(new CutStep(n == 4 ? "Tap the berries to chop them 🔪" : $"Tap the {Kit.Label(juice).ToLowerInvariant()} to chop it 🔪", c =>
            {
                var board = Kit.Spawn(c, "Board", KitchenMeshes.Board(), c.Spot("centre") + new Vector3(-0.1f, 0.025f, 0), 0.7f);
                c.Set("board", board);
                var pile = Prop.Group("Fruit", c.Stage).transform;
                pile.position = board.position + Vector3.up * 0.03f;
                switch (n)
                {
                    case 1: Kit.Spawn(c, "Orange", FoodMeshes.Orange(), pile.position, 0.8f, 0, null, true, pile); break;
                    case 2: Kit.Spawn(c, "Watermelon", FoodMeshes.Watermelon(), pile.position, 0.7f, 0, null, true, pile); break;
                    case 3: Kit.Spawn(c, "Mango", FoodMeshes.Mango(), pile.position, 0.75f, 0, null, true, pile); break;
                    case 4:
                        Kit.Spawn(c, "Strawberry", FoodMeshes.Strawberry(), pile.position + new Vector3(-0.07f, 0, 0), 0.35f, 0, null, true, pile);
                        Kit.Spawn(c, "Blueberry", FoodMeshes.Blueberry(), pile.position + new Vector3(0.07f, 0, 0), 1f, 0, null, true, pile);
                        break;
                    default: Kit.Spawn(c, "Banana", FoodMeshes.Banana(), pile.position + new Vector3(-0.1f, 0, 0), 0.5f, 0, null, true, pile); break;
                }
                Focus(new Vector3(0, 0.05f, 0.25f), 1.7f, 1.0f, 46);
                return pile;
            }, (c, pile) =>
            {
                foreach (Transform ch in pile) ch.gameObject.SetActive(false);
                var pieces = new List<Transform>();
                for (int i = 0; i < 4; i++)
                {
                    var col = n == 4 ? (i % 2 == 0 ? Palette.StrawberryDeep : Palette.Hex("#5B5BD6")) : juiceColor;
                    pieces.Add(Kit.Spawn(c, "Piece", FoodMeshes.FruitCube(n == 4 ? "berry" + (i % 2) : juice, col),
                        pile.position + new Vector3(-0.12f + i * 0.08f, 0.02f, (i % 2) * 0.06f), 1.4f, Random.Range(0, 90)));
                }
                c.Set("pieces", pieces);
            }, n == 4 ? 3 : 4, juiceColor));

            // 3. into the blender
            steps.Add(new DragIntoStep("Put the fruit in the blender", c =>
            {
                var rig = Kit.Blender(c, c.Spot("backRight"), 0.9f);
                c.Set("blenderRig", rig);
                Focus(new Vector3(0.15f, 0.05f, 0.3f));
                return new List<Transform>(c.Get<List<Transform>>("pieces"));
            }, c => c.Get<BlenderRig>("blenderRig").Jar.position + Vector3.up * 0.1f,
                (c, t) => t.SetParent(c.Get<BlenderRig>("blenderRig").Jar, true)));

            // 4. juice / milk base
            steps.Add(PourInto(n == 3 ? "Hold to pour the milk 🥛" : "Hold to pour some juice 🧃", "base",
                c => n == 3
                    ? Kit.Spawn(c, "Milk", KitchenMeshes.MilkBottle(), c.Spot("left"), 0.8f)
                    : Kit.Spawn(c, "Juice", KitchenMeshes.Carton(juiceColor, "juice_" + juice), c.Spot("left"), 0.8f),
                c => c.Get<BlenderRig>("blenderRig").Jar.position + Vector3.up * 0.38f,
                (c, k) => Kit.SetFill(c.Get<BlenderRig>("blenderRig").Contents, Mathf.Lerp(0.0001f, 0.22f, k)),
                n == 3 ? Palette.FlavorColor("milk") : Palette.Lighten(juiceColor, 0.3f)));

            // 5. blend
            steps.Add(new BlenderStep("Hold the button to blend! 🌀", c =>
            {
                var r = c.Get<BlenderRig>("blenderRig");
                return (r.Button, r.Blade, r.Contents, r.Jar);
            }, _ => Palette.Lighten(juiceColor, 0.5f), _ => juiceColor, 2.2f, c =>
            {
                var r = c.Get<BlenderRig>("blenderRig");
                foreach (Transform ch in r.Jar)
                    if (ch != r.Blade && ch != r.Contents.transform) ch.gameObject.SetActive(false);
            }));

            // 6. pour into moulds
            steps.Add(new PourStep(n == 4 ? "Fill each mould with a different colour! 🌈" : "Fill all the moulds 🍭", c =>
            {
                var r = c.Get<BlenderRig>("blenderRig");
                r.Jar.SetParent(c.Stage, true);
                Kit.Away(r.Root, 1);
                Kit.Away(r.Button, 1);
                Kit.Away(c, "board");
                if (n == 4) Prop.Tint(r.Contents, Palette.Rainbow[0]);

                // The moulds and popsicles belong to the "dessert" so they move together.
                var d = Dessert.Create(VesselKind.Popsicle, "pops", c.Stage, c.Spot("centre") + new Vector3(-0.05f, 0, 0.05f));
                c.Dessert = d;
                var tray = Prop.Make("MoldTray", KitchenMeshes.MoldTray(Molds), d.Content).transform;
                tray.localPosition = new Vector3(0, 0.04f, 0);
                tray.localScale = Vector3.one * 0.8f;
                c.Set("tray", tray);
                string shape = c.Get("shape", "classic");
                bool wide = shape == "star" || shape == "heart";
                var pops = new List<Transform>();
                var shells = new List<Transform>();
                for (int i = 0; i < Molds; i++)
                {
                    float x = (i - 1) * 0.23f;
                    var pop = Prop.Group("Pop" + i, d.Content).transform;
                    pop.localPosition = new Vector3(x, 0.05f, 0);
                    var body = Prop.Make("Body", KitchenMeshes.PopsicleShape(shape), pop, Materials.Glossy).transform;
                    body.localScale = new Vector3(wide ? 0.62f : 0.9f, 0.0001f, wide ? 0.62f : 0.9f);
                    Prop.Tint(body.GetComponent<Renderer>(), moldColors[i]);
                    pops.Add(pop);
                    var shell = Prop.Make("Shell", KitchenMeshes.MoldShell(), d.Content, Materials.Transparent, Prop.Col.None, false).transform;
                    shell.localPosition = new Vector3(x, 0.04f, 0);
                    shell.localScale = new Vector3(wide ? 1.0f : 0.85f, 0.9f, 0.9f);
                    shells.Add(shell);
                }
                c.Set("pops", pops);
                c.Set("shells", shells);
                Wiggle.PopIn(d.transform);
                Focus(d.transform.position + Vector3.up * 0.1f, 1.6f, 0.9f, 44);
                c.Set("jar", r.Jar);
                return r.Jar;
            }, c =>
            {
                var list = new List<Vector3>();
                foreach (var p in c.Get<List<Transform>>("pops")) list.Add(p.position + Vector3.up * 0.3f);
                return list;
            }, (c, i, k) =>
            {
                var pops = c.Get<List<Transform>>("pops");
                var body = pops[i].GetChild(0);
                var s = body.localScale;
                body.localScale = new Vector3(s.x, Mathf.Max(0.0001f, k * 0.9f), s.z);
                var r = c.Get<BlenderRig>("blenderRig");
                Kit.SetFill(r.Contents, Mathf.Lerp(0.22f, 0.0001f, (i + k) / Molds));
                if (n == 4) Prop.Tint(r.Contents, moldColors[Mathf.Min(i + (k > 0.98f ? 1 : 0), Molds - 1)]);
            }, juiceColor, 1.2f, "sfx_pour", c => Kit.Away(c, "jar")));

            // 7. sticks
            steps.Add(new TapEachStep("Tap the sticks to push them in", c =>
            {
                var sticks = new List<Transform>();
                foreach (var pop in c.Get<List<Transform>>("pops"))
                {
                    var stick = Prop.Make("Stick", KitchenMeshes.Stick(), pop).transform;
                    stick.localPosition = new Vector3(0, 0.42f, 0);
                    Wiggle.PopIn(stick);
                    Prop.AddTapTarget(stick.gameObject, 0.12f, new Vector3(0, 0.1f, 0));
                    sticks.Add(stick);
                }
                return sticks;
            }, (c, t, i) =>
            {
                Wiggle.FlyTo(t, t.position - Vector3.up * 0.18f, 0.2f, 0f, () => { if (t != null) Wiggle.Squash(t.parent, 0.08f, 0.15f); });
            }, "sfx_drop"));

            // 8. freeze
            steps.Add(FreezeStepDessert("Into the freezer! Press the blue button 🧊"));

            // 9. unmould
            steps.Add(new TapEachStep("Tap the moulds to pop the popsicles out! 🎉", c =>
            {
                Kit.Away(c, "freezer", "freezerButton");
                Focus(c.Dessert.transform.position + Vector3.up * 0.2f, 1.6f, 0.8f, 44);
                var shells = c.Get<List<Transform>>("shells");
                foreach (var s in shells) Prop.AddTapTarget(s.gameObject, 0.2f, new Vector3(0, 0.16f, 0));
                return new List<Transform>(shells);
            }, (c, shell, i) =>
            {
                var pops = c.Get<List<Transform>>("pops");
                int idx = c.Get<List<Transform>>("shells").IndexOf(shell);
                Kit.Away(shell, idx % 2 == 0 ? -1 : 1);
                var pop = pops[idx];
                var d = c.Dessert;
                var target = d.Content.TransformPoint(new Vector3((idx - 1) * 0.23f, 0.62f, 0));
                Wiggle.FlyTo(pop, target, 0.45f, 0.15f, () =>
                {
                    Fx.Fx.Instance?.Sparkle(target, 8);
                    if (c.Get<List<Transform>>("shells").TrueForAll(s => s == null || !s.gameObject.activeSelf || s.GetComponent<Collider>()?.enabled == false))
                        FinishUnmould(c);
                }, d.Content.rotation * Quaternion.Euler(0, 0, 180));
            }, "sfx_pop"));

            // 10. chocolate dip (level 5)
            if (n == 5)
            {
                steps.Add(new TapEachStep("Tap each popsicle to dip it in chocolate 🍫", c =>
                {
                    var list = new List<Transform>();
                    foreach (var p in c.Get<List<Transform>>("pops"))
                    {
                        var col = p.GetComponent<Collider>();
                        if (col == null) Prop.AddTapTarget(p.gameObject, 0.15f, new Vector3(0, -0.15f, 0));
                        list.Add(p);
                    }
                    return list;
                }, (c, pop, i) =>
                {
                    var body = pop.GetChild(0);
                    var coat = Prop.Make("ChocoCoat", body.GetComponent<MeshFilter>().sharedMesh, body, Materials.Glossy).transform;
                    coat.localPosition = new Vector3(0, 0.0f, 0);
                    coat.localScale = new Vector3(1.06f, 0.55f, 1.12f);
                    Prop.Tint(coat.GetComponent<Renderer>(), Palette.SauceColor("chocolate"));
                    Wiggle.PopIn(coat);
                    Fx.Fx.Instance?.Splash(pop.position, Palette.SauceColor("chocolate"), 8);
                }, "sfx_syrup"));
            }

            // 11. decorate, 12. present
            steps.Add(new DecorateStep("Decorate your popsicles!",
                c => Kit.Toppings(c, 5, n == 5 ? new[] { "sprinkles", "nuts" } : new[] { "sprinkles", "rainbow" }), 2, 12));
            steps.Add(new PresentStep("Ta-da! A row of yummy popsicles! ✨"));
            return steps;
        }

        static void FinishUnmould(LevelContext c)
        {
            if (c.Get("unmoulded", false)) return;
            c.Set("unmoulded", true);
            var tray = c.Get<Transform>("tray");
            if (tray != null) Kit.Away(tray, 1);
            // Tap area covering the fronts of the popsicles (decorations land on the front face).
            var box = (BoxCollider)c.Dessert.TapArea;
            box.center = new Vector3(0, 0.45f, -0.035f);
            box.size = new Vector3(0.75f, 0.36f, 0.01f);
            c.Dessert.TopY = 0.62f;
        }

        static Step FreezeStepDessert(string prompt)
        {
            FreezerRig rig = null;
            Vector3 home = default;
            return new MachineStep(prompt, "Freezing... brrr! ❄️", c =>
            {
                rig = Kit.Freezer(c, new Vector3(0.38f, 0, 0.62f), 0.6f);
                home = c.Dessert.transform.position;
                Focus(new Vector3(0.1f, 0.1f, 0.4f), 1.8f, 1.0f, 46);
                return rig.Button;
            }, 3.2f, c =>
            {
                Kit.SetDoor(rig, 1);
                var d = c.Dessert.transform;
                Wiggle.FlyTo(d, rig.Inside - new Vector3(0, 0.12f, 0), 0.45f, 0.25f);
                d.localScale = Vector3.one * 0.6f;
            }, (c, k) =>
            {
                float open = k < 0.18f ? 1f : k > 0.85f ? Mathf.InverseLerp(0.85f, 0.95f, k) : Mathf.Max(0, 1 - (k - 0.18f) * 8f);
                Kit.SetDoor(rig, open);
                if (Random.value < 0.08f) Fx.Fx.Instance?.Frost(rig.Root.position + new Vector3(0, 0.45f, -0.25f), 3);
            }, c =>
            {
                Kit.SetDoor(rig, 1);
                var d = c.Dessert.transform;
                d.localScale = Vector3.one;
                Wiggle.FlyTo(d, home, 0.5f, 0.3f, () => Fx.Fx.Instance?.Frost(home + Vector3.up * 0.2f, 16));
            });
        }
    }
}
