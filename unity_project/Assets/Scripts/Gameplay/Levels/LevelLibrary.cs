using System.Collections.Generic;
using IceCreamWorld.Audio;
using IceCreamWorld.Bridge;
using IceCreamWorld.Gameplay.Steps;
using IceCreamWorld.Procedural;
using IceCreamWorld.Props;
using UnityEngine;

namespace IceCreamWorld.Gameplay.Levels
{
    /// <summary>
    /// The 30 recipes (6 modes x 5 levels) expressed as step lists.
    /// Each level reuses the step types with its own ingredients, colours,
    /// toppings and difficulty (more scoops, layers or customers).
    /// </summary>
    public static partial class LevelLibrary
    {
        public static List<Step> Build(LevelContext ctx)
        {
            int n = Mathf.Clamp(ctx.Level, 1, 5);
            return ctx.Mode switch
            {
                GameModes.StrawberryLab => StrawberryLab(n),
                GameModes.ConeStudio => ConeStudio(n),
                GameModes.CupStudio => CupStudio(n),
                GameModes.SundaeStudio => SundaeStudio(n),
                GameModes.PopsicleFactory => PopsicleFactory(n),
                _ => GelatoTruck(n),
            };
        }

        public static bool IsOutdoor(string mode, int level) => mode == GameModes.GelatoTruck && level >= 3;

        static void Focus(Vector3 p, float dist = 1.9f, float height = 1.05f, float fov = 46f) =>
            CameraRig.Instance?.Focus(p, dist, height, fov);

        static Color Mix(string a, string b, float t) => Color.Lerp(Palette.FlavorColor(a), Palette.FlavorColor(b), t);

        // ------------------------------------------------------------------
        // Shared step builders
        // ------------------------------------------------------------------

        static Step Sauce(string sauce, string prompt) => new PourStep(prompt,
            c =>
            {
                c.Bag.Remove("sauceBlob");
                var t = Kit.Spawn(c, "SauceBottle", KitchenMeshes.SqueezeBottle(Palette.SauceColor(sauce), sauce), c.Spot("left"), 0.9f);
                c.Set("sauceBottle", t);
                return t;
            },
            c => new List<Vector3> { c.Dessert.TopWorld },
            (c, _, k) =>
            {
                var blob = c.Get<Transform>("sauceBlob");
                if (blob == null)
                {
                    blob = c.Dessert.AddSauce(sauce);
                    c.Set("sauceBlob", blob);
                }
                float s = Mathf.Lerp(0.15f, 0.95f, k);
                blob.localScale = new Vector3(s, 1, s);
            },
            Palette.SauceColor(sauce), 1.6f, "sfx_syrup", c => Kit.Away(c, "sauceBottle"));

        static Step Decorate(int min, int max, params string[] featured) =>
            new DecorateStep("Decorate it! Pick a topping, then tap your treat", c => Kit.Toppings(c, 6, featured), min, max);

        static Step ChooseCone(Vector3 offset) => new ChooseStep("Pick a crunchy cone! 🍦", Kit.ConeChoices,
            (c, id) => Kit.MakeVessel(c, id, c.Spot("centre") + offset));

        static Step ChooseCup(Vector3 offset) => new ChooseStep("Pick a pretty cup! 🥛", Kit.CupChoices,
            (c, id) => Kit.MakeVessel(c, id, c.Spot("centre") + offset));

        static Step ScoopFromRow(int count, params string[] featured) => new ScoopStep(
            count == 1 ? "Tap a tub to add a scoop! 🍨" : $"Tap the tubs to add {count} scoops! 🍨",
            c => Kit.TubRow(c, Kit.Flavors(c, 4, featured)), count);

        static Step Spin() => new RotateStep("Swipe left or right to spin it around! 🔄");

        // ------------------------------------------------------------------
        // Strawberry Lab: 16 steps from fresh berries to a finished treat
        // ------------------------------------------------------------------

        static List<Step> StrawberryLab(int n)
        {
            string key = "lab_" + n;
            Color labColor = n switch
            {
                2 => Mix("strawberry", "vanilla", 0.45f),
                3 => Mix("strawberry", "banana", 0.45f),
                5 => Mix("strawberry", "cheesecake", 0.5f),
                _ => Palette.FlavorColor("strawberry"),
            };
            Palette.Flavor[key] = labColor;
            var milk = Palette.FlavorColor("milk");

            string[] extraPrompt =
            {
                "Tap the sugar cubes to add them 🍬",
                "Tap the sugar and the vanilla to add them 🤍",
                "Tap the sugar and the banana to add them 🍌",
                "Tap the sugar and the chocolate to add them 🍫",
                "Tap the sugar and the cheesecake bits to add them 🍰",
            };
            string[][] featured =
            {
                new[] { "strawberry_slice", "sprinkles" },
                new[] { "strawberry_slice", "sprinkles" },
                new[] { "strawberry_slice", "wafer_roll" },
                new[] { "choco_chips", "strawberry_slice" },
                new[] { "strawberry_slice", "whipped" },
            };

            var steps = new List<Step>();

            // 1. pick
            steps.Add(new TapEachStep("Pick the ripe strawberries 🍓", c =>
            {
                var basket = Kit.Spawn(c, "Basket", KitchenMeshes.Basket(), c.Spot("backLeft"), 0.6f);
                var bowl = Kit.Spawn(c, "Bowl", KitchenMeshes.Bowl(Palette.Sky), c.Spot("right") + new Vector3(-0.05f, 0, 0.05f), 0.5f);
                c.Set("basket", basket);
                c.Set("bowl", bowl);
                var list = new List<Transform>();
                for (int i = 0; i < 4; i++)
                {
                    var p = basket.position + new Vector3(-0.08f + (i % 2) * 0.16f, 0.05f + (i / 2) * 0.04f, -0.05f + (i / 2) * 0.09f);
                    list.Add(Kit.Spawn(c, "Strawberry", FoodMeshes.Strawberry(), p, 0.38f, Random.Range(0, 360)));
                }
                c.Set("berries", list);
                Focus(new Vector3(0, 0, 0.3f));
                return new List<Transform>(list);
            }, (c, t, i) =>
            {
                var bowl = c.Get<Transform>("bowl");
                Fx.Fx.Instance?.Sparkle(t.position, 6);
                Wiggle.FlyTo(t, bowl.position + new Vector3(-0.05f + (i % 2) * 0.1f, 0.05f, -0.04f + (i / 2) * 0.08f), 0.4f, 0.25f,
                    () => { if (t != null) t.SetParent(bowl, true); });
            }));

            // 2. wash
            steps.Add(new TapEachStep("Tap each strawberry to wash it 💦", c =>
            {
                Kit.Away(c, "basket");
                // Faucet at the back (away from the camera) so it never hides the fruit.
                var sink = Kit.Spawn(c, "Sink", KitchenMeshes.Sink(), c.Spot("back") + new Vector3(0, 0.05f, 0), 0.85f);
                c.Set("sink", sink);
                Wiggle.FlyTo(c.Get<Transform>("bowl"), sink.position + new Vector3(0, 0.05f, -0.06f), 0.5f, 0.25f);
                Focus(sink.position, 1.6f, 1.05f, 44);
                return new List<Transform>(c.Get<List<Transform>>("berries"));
            }, (c, t, i) =>
            {
                Fx.Fx.Instance?.Bubbles(t.position + Vector3.up * 0.06f, 10);
                Fx.Fx.Instance?.Splash(t.position + Vector3.up * 0.05f, Palette.Sky, 6);
                Wiggle.Squash(t, 0.2f, 0.25f);
            }, "sfx_wash"));

            // 3. to the board
            steps.Add(new DragIntoStep("Move the strawberries to the cutting board", c =>
            {
                var board = Kit.Spawn(c, "Board", KitchenMeshes.Board(), c.Spot("centre") + new Vector3(0, 0.025f, -0.02f), 0.75f);
                c.Set("board", board);
                var pile = Prop.Group("Pile", c.Stage).transform;
                pile.position = board.position + Vector3.up * 0.03f;
                c.Set("pile", pile);
                Focus(new Vector3(0, 0, 0.3f));
                return new List<Transform>(c.Get<List<Transform>>("berries"));
            }, c => c.Get<Transform>("pile").position, (c, t) => t.SetParent(c.Get<Transform>("pile"), true)));

            // 4. cut
            steps.Add(new CutStep("Chop chop! Tap the strawberries to slice them 🔪", c => c.Get<Transform>("pile"), (c, pile) =>
            {
                foreach (Transform ch in pile) ch.gameObject.SetActive(false);
                var slices = new List<Transform>();
                for (int i = 0; i < 6; i++)
                {
                    var s = Kit.Spawn(c, "Slice", FoodMeshes.StrawberrySlice(),
                        pile.position + new Vector3(-0.15f + (i % 3) * 0.15f, 0.01f, -0.05f + (i / 3) * 0.1f), 0.35f);
                    s.rotation = Quaternion.Euler(90, Random.Range(0, 360), 0);
                    slices.Add(s);
                }
                c.Set("slices", slices);
            }, 4, Palette.StrawberryDeep));

            // 5. into the blender
            steps.Add(new DragIntoStep("Drop the slices into the blender", c =>
            {
                var rig = Kit.Blender(c, c.Spot("backRight"), 0.9f);
                c.Set("blenderRig", rig);
                Focus(new Vector3(0.2f, 0.05f, 0.3f));
                return new List<Transform>(c.Get<List<Transform>>("slices"));
            }, c => c.Get<BlenderRig>("blenderRig").Jar.position + Vector3.up * 0.1f,
                (c, t) => t.SetParent(c.Get<BlenderRig>("blenderRig").Jar, true)));

            // 6. sugar + level ingredient
            steps.Add(new TapEachStep(extraPrompt[n - 1], c =>
            {
                Kit.Away(c, "board");
                var list = new List<Transform>();
                var basePos = c.Spot("left");
                // White sugar sits on a striped pink dish so it stands out on the white counter.
                var dish = Kit.Spawn(c, "SugarDish", KitchenMeshes.Pedestal(Palette.Strawberry), basePos + new Vector3(0, 0, 0.03f), 0.62f);
                c.Set("sugarDish", dish);
                for (int i = 0; i < 2; i++)
                    list.Add(Kit.Spawn(c, "Sugar", FoodMeshes.FruitCube("sugar", Palette.White), basePos + new Vector3(-0.06f + i * 0.12f, 0.08f, -0.05f), 1.6f));
                for (int i = 0; i < (n == 3 ? 1 : n == 1 ? 0 : 2); i++)
                {
                    var p = basePos + new Vector3(-0.06f + i * 0.12f, 0.03f, 0.12f);
                    Transform t = n switch
                    {
                        2 => Kit.Spawn(c, "Vanilla", FoodMeshes.FruitCube("vanilla", Palette.Hex("#F3E1B0")), p, 1.5f),
                        3 => Kit.Spawn(c, "Banana", FoodMeshes.Banana(), p + new Vector3(0.05f, 0, 0), 0.45f),
                        4 => Kit.Spawn(c, "Chocolate", FoodMeshes.ChocolatePiece(), p, 1.2f),
                        _ => Kit.Spawn(c, "Cheesecake", FoodMeshes.FruitCube("cheesecake", Palette.FlavorColor("cheesecake")), p, 1.5f),
                    };
                    list.Add(t);
                }
                Focus(new Vector3(0, 0.05f, 0.3f));
                return list;
            }, (c, t, i) =>
            {
                var jar = c.Get<BlenderRig>("blenderRig").Jar;
                Wiggle.FlyTo(t, jar.position + Vector3.up * 0.12f, 0.45f, 0.35f, () =>
                {
                    if (t == null) return;
                    t.SetParent(jar, true);
                    GameAudio.Instance?.Play("sfx_drop");
                });
            }));

            // 7. milk, 8. cream
            steps.Add(PourInto("Hold your finger down to pour the milk 🥛", "milkBottle",
                c => { Kit.Away(c, "sugarDish"); return Kit.Spawn(c, "Milk", KitchenMeshes.MilkBottle(), c.Spot("left"), 0.8f); },
                c => c.Get<BlenderRig>("blenderRig").Jar.position + Vector3.up * 0.38f,
                (c, k) => Kit.SetFill(c.Get<BlenderRig>("blenderRig").Contents, Mathf.Lerp(0.0001f, 0.14f, k)), milk));
            steps.Add(PourInto("Now pour in the cream", "creamCarton",
                c => Kit.Spawn(c, "Cream", KitchenMeshes.Carton(Palette.Strawberry, "cream"), c.Spot("left"), 0.8f),
                c => c.Get<BlenderRig>("blenderRig").Jar.position + Vector3.up * 0.38f,
                (c, k) => Kit.SetFill(c.Get<BlenderRig>("blenderRig").Contents, Mathf.Lerp(0.14f, 0.24f, k)), Palette.Cream));

            // 9. blend
            steps.Add(new BlenderStep("Hold the big pink button to blend! 🌀", c =>
            {
                var r = c.Get<BlenderRig>("blenderRig");
                return (r.Button, r.Blade, r.Contents, r.Jar);
            }, _ => milk, _ => labColor, 2.4f, c =>
            {
                var r = c.Get<BlenderRig>("blenderRig");
                foreach (Transform ch in r.Jar)
                    if (ch != r.Blade && ch != r.Contents.transform) ch.gameObject.SetActive(false);
            }));

            // 10. pour into the machine
            steps.Add(new PourStep("Pour the mix into the ice cream machine", c =>
            {
                var r = c.Get<BlenderRig>("blenderRig");
                r.Jar.SetParent(c.Stage, true);
                Kit.Away(r.Root, 1);
                Kit.Away(r.Button, 1);
                Kit.Away(c, "sink", "bowl");
                var m = Kit.Machine(c, new Vector3(-0.3f, 0, 0.62f), 0.7f);
                c.Set("machineRig", m);
                c.Set("jar", r.Jar);
                return r.Jar;
            }, c => new List<Vector3> { c.Get<MachineRig>("machineRig").Root.position + Vector3.up * 0.6f },
                (c, _, k) =>
                {
                    var m = c.Get<MachineRig>("machineRig");
                    Prop.Tint(m.Hopper, labColor);
                    float r = 0.12f + 0.07f * k;
                    m.Hopper.transform.localScale = new Vector3(r, 1, r);
                    m.Hopper.transform.localPosition = new Vector3(0, 0.72f + 0.12f * k, 0);
                    Kit.SetFill(c.Get<BlenderRig>("blenderRig").Contents, Mathf.Lerp(0.24f, 0.0001f, k));
                }, labColor, 2f, "sfx_pour", c => Kit.Away(c, "jar")));

            // 11. churn
            steps.Add(new MachineStep("Press the green button to churn ❄️", "Churning... round and round!",
                c => c.Get<MachineRig>("machineRig").Button, 3f, null,
                (c, k) =>
                {
                    var m = c.Get<MachineRig>("machineRig");
                    m.Root.rotation = Quaternion.Euler(0, 180 + Mathf.Sin(Time.time * 45f) * 1.5f, 0);
                    float r = Mathf.Lerp(0.19f, 0.0001f, k);
                    m.Hopper.transform.localScale = new Vector3(r, 1, r);
                }, c =>
                {
                    var m = c.Get<MachineRig>("machineRig");
                    m.Root.rotation = Quaternion.Euler(0, 180, 0);
                    var tub = Kit.FilledTub(c, key, m.Root.position + new Vector3(0, 0, -0.38f), 0.7f);
                    c.Set("labTub", tub);
                    Fx.Fx.Instance?.Sparkle(tub.position + Vector3.up * 0.15f, 16);
                }, "sfx_mix"));

            // 12. freeze
            steps.Add(FreezeStep("Put it in the freezer! Press the blue button 🧊", "labTub",
                c => Kit.Away(c, "machine", "machineButton"), new Vector3(-0.3f, 0, 0.1f)));

            // 13. vessel
            steps.Add(new ChooseStep("Cone or cup? Pick one!", c =>
            {
                var list = Kit.ConeChoices(c);
                list.AddRange(Kit.CupChoices(c));
                return list;
            }, (c, id) =>
            {
                Kit.Away(c, "freezer", "freezerButton");
                Kit.MakeVessel(c, id, c.Spot("centre") + new Vector3(0.22f, 0, 0));
                Focus(new Vector3(0, 0.1f, 0.2f), 1.6f, 0.9f, 44);
            }));

            // 14. scoop, 15. decorate, 16. present
            steps.Add(new ScoopStep("Tap the tub to scoop your ice cream 🍨",
                c => new List<(string, Transform)> { (key, c.Get<Transform>("labTub")) }, 2));
            steps.Add(Decorate(2, 10, featured[n - 1]));
            steps.Add(new PresentStep());
            return steps;
        }

        static Step PourInto(string prompt, string bagKey, System.Func<LevelContext, Transform> spawn,
            System.Func<LevelContext, Vector3> target, System.Action<LevelContext, float> fill, Color color) =>
            new PourStep(prompt, c =>
            {
                var t = spawn(c);
                c.Set(bagKey, t);
                return t;
            }, c => new List<Vector3> { target(c) }, (c, _, k) => fill(c, k), color, 1.8f, "sfx_pour", c => Kit.Away(c, bagKey));

        /// <summary>Freezer sequence for an object stored in the bag; returns it to <paramref name="backTo"/>.</summary>
        static Step FreezeStep(string prompt, string itemKey, System.Action<LevelContext> before, Vector3 backTo)
        {
            FreezerRig rig = null;
            return new MachineStep(prompt, "Freezing... brrr! ❄️", c =>
            {
                before?.Invoke(c);
                rig = Kit.Freezer(c, new Vector3(0.32f, 0, 0.62f), 0.55f);
                Focus(new Vector3(0.1f, 0.1f, 0.4f), 1.8f, 1.0f, 46);
                return rig.Button;
            }, 3.2f, c =>
            {
                Kit.SetDoor(rig, 1);
                var item = c.Get<Transform>(itemKey);
                Wiggle.FlyTo(item, rig.Inside, 0.4f, 0.2f);
            }, (c, k) =>
            {
                float open = k < 0.18f ? 1f : k > 0.85f ? Mathf.InverseLerp(0.85f, 0.95f, k) : Mathf.Max(0, 1 - (k - 0.18f) * 8f);
                Kit.SetDoor(rig, open);
                if (Random.value < 0.08f) Fx.Fx.Instance?.Frost(rig.Root.position + new Vector3(0, 0.45f, -0.25f), 3);
            }, c =>
            {
                Kit.SetDoor(rig, 1);
                var item = c.Get<Transform>(itemKey);
                Wiggle.FlyTo(item, backTo, 0.5f, 0.3f, () =>
                {
                    if (item != null) Fx.Fx.Instance?.Frost(item.position + Vector3.up * 0.15f, 14);
                });
            });
        }

        // ------------------------------------------------------------------
        // Cone Studio
        // ------------------------------------------------------------------

        static List<Step> ConeStudio(int n)
        {
            int[] scoops = { 1, 2, 2, 3, 2 };
            string[][] flavors =
            {
                new[] { "vanilla", "strawberry" }, new[] { "chocolate", "vanilla" }, new[] { "strawberry", "vanilla" },
                new[] { "strawberry", "chocolate", "vanilla" }, new[] { "vanilla", "chocolate", "strawberry" },
            };
            string[][] tops =
            {
                new[] { "sprinkles" }, new[] { "choco_chips", "syrup" }, new[] { "rainbow", "sprinkles" },
                new[] { "wafer", "nuts" }, new[] { "cherry", "wafer" },
            };
            var steps = new List<Step>
            {
                new ActionStep("Welcome to the Cone Studio! 🍦", _ => Focus(new Vector3(0, 0.1f, 0.35f), 2.1f, 1.0f, 50), 1.1f),
                ChooseCone(new Vector3(0, 0, -0.02f)),
                ScoopFromRow(scoops[n - 1], flavors[n - 1]),
            };
            if (n == 2 || n == 4) steps.Add(Sauce("chocolate", "Hold to drizzle chocolate sauce 🍫"));
            if (n == 5) steps.Add(Sauce("strawberry", "Hold to drizzle strawberry sauce 🍓"));
            steps.Add(Decorate(n >= 3 ? 2 : 1, 10, tops[n - 1]));
            steps.Add(Spin());
            steps.Add(new PresentStep());
            return steps;
        }

        // ------------------------------------------------------------------
        // Cup Studio: poured layers
        // ------------------------------------------------------------------

        static List<Step> CupStudio(int n)
        {
            string[][] layers =
            {
                new[] { "vanilla" }, new[] { "mint", "vanilla" }, new[] { "strawberry", "vanilla", "chocolate" },
                new[] { "strawberry", "vanilla" }, new[] { "blueberry", "cheesecake" },
            };
            string[][] tops =
            {
                new[] { "sprinkles" }, new[] { "choco_chips" }, new[] { "rainbow" }, new[] { "fruit", "cherry" }, new[] { "whipped", "berries" },
            };
            var L = layers[n - 1];
            var steps = new List<Step>
            {
                new ActionStep("Welcome to the Cup Studio! 🥤", _ => Focus(new Vector3(0, 0.1f, 0.35f), 2.1f, 1.0f, 50), 1.1f),
                ChooseCup(Vector3.zero),
            };
            float total = 0.19f;
            for (int i = 0; i < L.Length; i++)
            {
                string flavor = L[i];
                string layerKey = "layer" + i;
                steps.Add(new PourStep($"Hold to pour the {Kit.Label(flavor).ToLowerInvariant()} layer {Kit.Emoji(flavor)}", c =>
                {
                    var t = Kit.Spawn(c, "Jug_" + flavor, KitchenMeshes.Jar(Palette.FlavorColor(flavor), flavor), c.Spot("left"), 0.9f);
                    c.Set("jug", t);
                    Focus(c.Dessert.transform.position + new Vector3(-0.15f, 0.1f, 0), 1.6f, 0.95f, 44);
                    return t;
                }, c => new List<Vector3> { c.Dessert.TopWorld }, (c, _, k) =>
                {
                    var layer = c.Get<Transform>(layerKey);
                    if (layer == null)
                    {
                        layer = c.Dessert.BeginLayer(flavor, c.Dessert.Radius * 0.93f);
                        c.Set(layerKey, layer);
                    }
                    var s = layer.localScale;
                    layer.localScale = new Vector3(s.x, Mathf.Max(0.001f, k * total / L.Length), s.z);
                }, Palette.FlavorColor(flavor), 1.6f, "sfx_pour", c =>
                {
                    var layer = c.Get<Transform>(layerKey);
                    if (layer != null) c.Dessert.EndLayer(layer);
                    Kit.Away(c, "jug");
                }));
                if (n == 4 && i == 0)
                {
                    steps.Add(new DragIntoStep("Add the fruit pieces 🍑", c =>
                    {
                        var list = new List<Transform>();
                        for (int f = 0; f < 4; f++)
                        {
                            var col = f % 2 == 0 ? Palette.Hex("#FFB25E") : Palette.Hex("#9BD65C");
                            list.Add(Kit.Spawn(c, "Fruit", FoodMeshes.FruitCube("fruit" + (f % 2), col), c.Spot("left") + new Vector3(-0.08f + (f % 2) * 0.16f, 0.03f, (f / 2) * 0.14f), 1.4f));
                        }
                        return list;
                    }, c => c.Dessert.TopWorld + Vector3.up * 0.02f, (c, t) =>
                    {
                        t.SetParent(c.Dessert.Content, true);
                        c.Dessert.TopY += 0.006f;
                    }));
                }
            }
            steps.Add(new ScoopStep("Top it with a big scoop! 🍨", c => Kit.TubRow(c, Kit.Flavors(c, 4, L)), 1));
            steps.Add(Decorate(n >= 4 ? 2 : 1, 10, tops[n - 1]));
            if (n >= 3) steps.Add(Spin());
            steps.Add(new PresentStep());
            return steps;
        }

        // ------------------------------------------------------------------
        // Sundae Studio
        // ------------------------------------------------------------------

        static List<Step> SundaeStudio(int n)
        {
            string[][] scoops =
            {
                new[] { "vanilla", "chocolate" }, new[] { "strawberry", "vanilla" }, new[] { "vanilla", "caramel", "chocolate" },
                new[] { "vanilla", "strawberry", "chocolate" }, new[] { "strawberry", "vanilla", "chocolate" },
            };
            string[][] tops =
            {
                new[] { "whipped", "cherry" }, new[] { "whipped", "strawberry_slice" }, new[] { "nuts", "whipped" },
                new[] { "whipped", "cherry", "sprinkles" }, new[] { "whipped", "cherry", "wafer", "rainbow" },
            };
            string[] sauce = { "chocolate", "strawberry", "caramel", "chocolate", "strawberry" };
            var dessertPos = new Vector3(0.22f, 0, 0.05f);

            var steps = new List<Step>
            {
                new ActionStep(n == 4 ? "Here's your banana boat dish! 🍌" : "Here's your sundae glass! 🍨", c =>
                {
                    var d = n == 4
                        ? Dessert.Create(VesselKind.Bowl, "boat", c.Stage, dessertPos)
                        : Dessert.Create(VesselKind.SundaeGlass, "glass", c.Stage, dessertPos);
                    c.Dessert = d;
                    Wiggle.PopIn(d.transform);
                    GameAudio.Instance?.Play("sfx_pop");
                    Focus(new Vector3(0, 0.1f, 0.3f), 1.9f, 1.0f, 48);
                }, 1.1f),
            };

            if (n == 2 || n == 4)
            {
                bool banana = n == 4;
                steps.Add(new CutStep(banana ? "Tap the banana to cut it in half 🍌" : "Tap the strawberries to slice them 🔪", c =>
                {
                    var board = Kit.Spawn(c, "Board", KitchenMeshes.Board(), new Vector3(-0.3f, 0.025f, 0.05f), 0.6f);
                    c.Set("board", board);
                    var pile = Prop.Group("Fruit", c.Stage).transform;
                    pile.position = board.position + Vector3.up * 0.03f;
                    if (banana) Kit.Spawn(c, "Banana", FoodMeshes.Banana(), pile.position + new Vector3(-0.1f, 0, 0), 0.55f, 0, null, true, pile);
                    else
                        for (int i = 0; i < 2; i++)
                            Kit.Spawn(c, "Strawberry", FoodMeshes.Strawberry(), pile.position + new Vector3(-0.06f + i * 0.12f, 0, 0), 0.35f, 0, null, true, pile);
                    Focus(new Vector3(-0.05f, 0.05f, 0.2f), 1.7f, 1.0f, 46);
                    return pile;
                }, (c, pile) =>
                {
                    foreach (Transform ch in pile) ch.gameObject.SetActive(false);
                    var d = c.Dessert;
                    if (banana)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            var h = Kit.Spawn(c, "BananaHalf", FoodMeshes.Banana(), pile.position, 0.5f, 0, null, false, d.Content);
                            var target = d.Content.TransformPoint(new Vector3(-0.12f, d.TopY + 0.01f, (i == 0 ? -1 : 1) * 0.11f));
                            Wiggle.FlyTo(h, target, 0.45f, 0.3f, null, d.Content.rotation * Quaternion.Euler(0, i == 0 ? 0 : 180, 0));
                        }
                        d.TopY += 0.04f;
                    }
                    else
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            var s = Kit.Spawn(c, "Slice", FoodMeshes.StrawberrySlice(), pile.position, 0.3f, 0, null, false, d.Content);
                            float a = i / 5f * Mathf.PI * 2;
                            var target = d.Content.TransformPoint(new Vector3(Mathf.Cos(a) * 0.07f, d.TopY + 0.02f, Mathf.Sin(a) * 0.07f));
                            Wiggle.FlyTo(s, target, 0.45f, 0.3f, null, Quaternion.Euler(80, a * Mathf.Rad2Deg, 0));
                        }
                        d.TopY += 0.04f;
                    }
                    Wiggle.Delay(0.6f, () => Kit.Away(c, "board"));
                }, banana ? 2 : 4, banana ? Palette.Lemon : Palette.StrawberryDeep));
            }

            var sc = scoops[n - 1];
            steps.Add(new ScoopStep($"Tap the tubs to add {sc.Length} scoops! 🍨", c => Kit.TubRow(c, Kit.Flavors(c, 4, sc)), sc.Length));
            steps.Add(Sauce(sauce[n - 1], $"Hold to pour {sauce[n - 1]} sauce on top {(sauce[n - 1] == "strawberry" ? "🍓" : sauce[n - 1] == "caramel" ? "🍯" : "🍫")}"));
            if (n == 5) steps.Add(Sauce("chocolate", "And a little chocolate sauce too! 🍫"));
            steps.Add(Decorate(n >= 3 ? 3 : 2, 12, tops[n - 1]));
            if (n >= 4) steps.Add(Spin());
            steps.Add(new PresentStep());
            return steps;
        }
    }
}
