using System.Collections.Generic;
using IceCreamWorld.Audio;
using IceCreamWorld.Characters;
using IceCreamWorld.Gameplay.Steps;
using IceCreamWorld.Procedural;
using IceCreamWorld.Props;
using UnityEngine;

namespace IceCreamWorld.Gameplay.Levels
{
    public static partial class LevelLibrary
    {
        class Order
        {
            public bool Cone;
            public List<string> Scoops = new();
            public string Topping;
            public int Look;
        }

        // ------------------------------------------------------------------
        // Gelato corner (levels 1-2) and ice cream truck (levels 3-5)
        // ------------------------------------------------------------------

        static List<Step> GelatoTruck(int n)
        {
            var steps = new List<Step>();
            if (n <= 2)
            {
                string flavor = n == 1 ? "pistachio" : "lemon";
                steps.AddRange(GelatoMaking(flavor));
                var order = new Order { Cone = n == 1, Scoops = { flavor, flavor }, Look = n };
                steps.AddRange(Customer(order, c => new List<(string, Transform)> { (flavor, c.Get<Transform>("pan")) }));
                return steps;
            }

            int customers = n - 1; // 2, 3, 4
            string[] featured = n == 3 ? new[] { "strawberry", "chocolate" } : new[] { "pistachio", "lemon", "strawberry" };
            steps.Add(new ActionStep("Welcome to the ice cream truck! 🚚", c =>
            {
                Kit.TubRow(c, Kit.Flavors(c, 4, featured));
                GameAudio.Instance?.Play("sfx_truck_bell");
                Focus(new Vector3(0, 0.15f, 0.5f), 2.2f, 1.0f, 52);
            }, 1.4f));

            var rng = new System.Random(1000 + n * 37);
            for (int i = 0; i < customers; i++)
            {
                var order = new Order { Cone = rng.Next(2) == 0, Look = i + n };
                int scoops = n == 5 ? 2 + rng.Next(2) : 1 + rng.Next(2);
                int idx = i;
                // flavours are resolved at runtime from the tubs actually on the counter
                order.Scoops.Add("#" + rng.Next(100));
                for (int s = 1; s < scoops; s++) order.Scoops.Add("#" + rng.Next(100));
                if (n == 5 || (n == 4 && i % 2 == 1))
                {
                    string[] tops = { "cherry", "sprinkles", "syrup", "wafer" };
                    order.Topping = tops[rng.Next(tops.Length)];
                }
                steps.AddRange(Customer(order, c => c.Get<List<(string, Transform)>>("tubRow")));
            }
            return steps;
        }

        static List<Step> GelatoMaking(string flavor)
        {
            bool pistachio = flavor == "pistachio";
            var color = Palette.FlavorColor(flavor);
            var steps = new List<Step>();

            steps.Add(new TapEachStep(pistachio ? "Tap the pistachios to crack them into the machine 💚" : "Tap the lemons to squeeze them in 🍋", c =>
            {
                var m = Kit.Machine(c, new Vector3(-0.28f, 0, 0.62f), 0.7f);
                c.Set("machineRig", m);
                var pan = Kit.Spawn(c, "GelatoPan", KitchenMeshes.DisplayPan(), new Vector3(0.32f, 0.04f, 0.55f), 0.6f);
                c.Set("pan", pan);
                var list = new List<Transform>();
                for (int i = 0; i < 3; i++)
                {
                    var p = c.Spot("left") + new Vector3(-0.08f + (i % 2) * 0.16f, 0, (i / 2) * 0.13f);
                    list.Add(pistachio
                        ? Kit.Spawn(c, "Pistachio", FoodMeshes.Pistachio(), p, 1f, Random.Range(0, 360))
                        : Kit.Spawn(c, "Lemon", FoodMeshes.Lemon(), p, 0.75f, Random.Range(0, 360)));
                }
                Focus(new Vector3(-0.1f, 0.1f, 0.35f), 1.9f, 1.05f, 48);
                return list;
            }, (c, t, i) =>
            {
                var m = c.Get<MachineRig>("machineRig");
                Fx.Fx.Instance?.Crumbs(t.position, color, 8);
                Wiggle.FlyTo(t, m.Root.position + Vector3.up * 0.62f, 0.45f, 0.35f, () =>
                {
                    if (t != null) t.gameObject.SetActive(false);
                    Prop.Tint(m.Hopper, color);
                    float r = 0.06f + 0.03f * i;
                    m.Hopper.transform.localScale = new Vector3(r, 1, r);
                });
            }, pistachio ? "sfx_decorate" : "sfx_syrup"));

            steps.Add(PourInto("Hold to pour in the milk 🥛", "milkBottle",
                c => Kit.Spawn(c, "Milk", KitchenMeshes.MilkBottle(), c.Spot("left"), 0.8f),
                c => c.Get<MachineRig>("machineRig").Root.position + Vector3.up * 0.6f,
                (c, k) =>
                {
                    var m = c.Get<MachineRig>("machineRig");
                    float r = 0.12f + 0.07f * k;
                    m.Hopper.transform.localScale = new Vector3(r, 1, r);
                    m.Hopper.transform.localPosition = new Vector3(0, 0.72f + 0.12f * k, 0);
                    Prop.Tint(m.Hopper, Color.Lerp(color, Palette.FlavorColor("milk"), 0.4f));
                }, Palette.FlavorColor("milk")));

            steps.Add(new MachineStep("Press the green button to make gelato! ❄️", "Smooth and creamy... almost ready!",
                c => c.Get<MachineRig>("machineRig").Button, 3.4f, c =>
                {
                    var pan = c.Get<Transform>("pan");
                    var heap = Prop.Make("Gelato", FoodMeshes.GelatoHeap(), pan, Materials.Glossy).transform;
                    heap.localPosition = new Vector3(0, 0.05f, 0);
                    heap.localScale = new Vector3(1, 0.0001f, 1);
                    Prop.Tint(heap.GetComponent<Renderer>(), color);
                    c.Set("heap", heap);
                    Focus(new Vector3(0.05f, 0.1f, 0.5f), 1.7f, 1.0f, 46);
                }, (c, k) =>
                {
                    var m = c.Get<MachineRig>("machineRig");
                    m.Root.rotation = Quaternion.Euler(0, 180 + Mathf.Sin(Time.time * 45f) * 1.5f, 0);
                    var r = Mathf.Lerp(0.19f, 0.0001f, k);
                    m.Hopper.transform.localScale = new Vector3(r, 1, r);
                    c.Get<Transform>("heap").localScale = new Vector3(1, Mathf.Max(0.0001f, k * 1.4f), 1);
                }, c =>
                {
                    var m = c.Get<MachineRig>("machineRig");
                    m.Root.rotation = Quaternion.Euler(0, 180, 0);
                    Fx.Fx.Instance?.Sparkle(c.Get<Transform>("pan").position + Vector3.up * 0.15f, 16);
                }, "sfx_mix"));

            steps.Add(new TapEachStep(pistachio ? "Sprinkle crunchy pistachio bits on top 💚" : "Add lemon pieces on top 🍋", c =>
            {
                Kit.Away(c, "machine", "machineButton");
                var pan = c.Get<Transform>("pan");
                var list = new List<Transform>();
                for (int i = 0; i < 3; i++)
                {
                    var p = new Vector3(-0.35f + i * 0.14f, 0.03f, 0.1f);
                    list.Add(pistachio
                        ? Kit.Spawn(c, "Nut", FoodMeshes.Nut(), p, 1.6f)
                        : Kit.Spawn(c, "LemonBit", FoodMeshes.FruitCube("lemon", Palette.FlavorColor("lemon")), p, 1.3f));
                    if (pistachio) Prop.Tint(list[i].GetComponent<Renderer>(), Palette.Hex("#A8D86E"));
                }
                Focus(new Vector3(0, 0.1f, 0.35f), 1.8f, 1.0f, 46);
                return list;
            }, (c, t, i) =>
            {
                var pan = c.Get<Transform>("pan");
                var target = pan.position + new Vector3(-0.12f + i * 0.12f, 0.12f, Random.Range(-0.04f, 0.04f));
                Wiggle.FlyTo(t, target, 0.4f, 0.3f, () => { if (t != null) t.SetParent(pan, true); });
            }));
            return steps;
        }

        /// <summary>One customer: arrive with an order bubble, choose vessel, scoop, (topping), serve.</summary>
        static List<Step> Customer(Order order, System.Func<LevelContext, List<(string, Transform)>> tubs)
        {
            var steps = new List<Step>();
            CharacterRig rig = null;
            Transform bubble = null;

            // resolve "#n" placeholders against the tub flavours on the counter
            void Resolve(LevelContext c)
            {
                var available = tubs(c);
                for (int i = 0; i < order.Scoops.Count; i++)
                    if (order.Scoops[i].StartsWith("#"))
                        order.Scoops[i] = available[int.Parse(order.Scoops[i].Substring(1)) % available.Count].Item1;
            }

            string OrderText()
            {
                var s = "";
                foreach (var f in order.Scoops) s += Kit.Emoji(f);
                return (order.Cone ? "🍦 cone" : "🥛 cup") + " with " + s + (order.Topping != null ? " + " + Kit.Emoji(order.Topping) : "");
            }

            steps.Add(new ActionStep("A customer is coming! 👋", c =>
            {
                Resolve(c);
                c.Bag.Remove("coneStand");
                var look = CharacterBuilder.Customers[order.Look % CharacterBuilder.Customers.Length];
                rig = CharacterBuilder.Build(look, c.Stage);
                rig.transform.position = c.Spot("customerEnter");
                c.Set("customer", rig);
                GameAudio.Instance?.Play("sfx_customer_hello");
                rig.WalkTo(c.Spot("customer"), () =>
                {
                    rig.transform.rotation = Quaternion.Euler(0, 180, 0);
                    rig.SetMood(Mood.Talk, 1.5f);
                    bubble = OrderBubble(c, rig, order);
                });
                Focus(new Vector3(0, 0.2f, 0.6f), 2.2f, 0.9f, 52);
            }, 2.6f));

            steps.Add(new ChooseStep("", _ => new List<Choice>
            {
                new("cone", "Cone", "🍦"),
                new("cup", "Cup", "🥛"),
            }, (c, id) =>
            {
                string style = id == "cone" ? BestOwned(c, "cone_classic", "cone_waffle", "cone_chocolate", "cone_sugar")
                                            : BestOwned(c, "cup_plain", "cup_polka", "cup_stripes");
                Kit.MakeVessel(c, style, c.Spot("centre") + new Vector3(0, 0, -0.02f));
                rig?.SetMood(Mood.Smile, 1f);
            }, (_, id) => (id == "cone") == order.Cone).WithPrompt(_ => $"Order: {OrderText()}. Cone or cup?"));

            steps.Add(new ScoopStep("", tubs, order.Scoops.Count, _ => new List<string>(order.Scoops))
                .WithPrompt(_ => $"Scoop {string.Join("", order.Scoops.ConvertAll(Kit.Emoji))} from the tubs!"));

            if (order.Topping != null)
                steps.Add(new DecorateStep("", c => Kit.Toppings(c, 3, order.Topping), 1, 3, _ => order.Topping)
                    .WithPrompt(_ => $"Add {Kit.Label(order.Topping).ToLowerInvariant()} {Kit.Emoji(order.Topping)}"));

            steps.Add(new TapEachStep("Tap the treat to hand it over! 🎉", c =>
            {
                Focus(new Vector3(0, 0.2f, 0.6f), 2.2f, 0.9f, 52);
                return new List<Transform> { c.Dessert.transform };
            }, (c, t, i) =>
            {
                var d = c.Dessert;
                c.Dessert = null;
                var hand = rig.transform.position + new Vector3(0.25f, 1.05f, -0.25f);
                Wiggle.FlyTo(t, hand, 0.6f, 0.35f, () =>
                {
                    if (t != null) t.SetParent(rig.transform, true);
                    rig.SetMood(Mood.Celebrate, 1.6f);
                    GameAudio.Instance?.Play("sfx_customer_happy");
                    Fx.Fx.Instance?.Hearts(rig.transform.position + Vector3.up * 1.3f, 10);
                    if (bubble != null) bubble.gameObject.SetActive(false);
                    Wiggle.Delay(1.4f, () => { if (rig != null) rig.WalkTo(c.Spot("customerExit"), () => rig.gameObject.SetActive(false)); });
                });
                var stand = c.Get<Transform>("coneStand");
                if (stand != null) Kit.Away(stand, 1);
                if (d != null) d.TapArea.enabled = false;
            }, "sfx_ding"));
            return steps;
        }

        static string BestOwned(LevelContext c, params string[] ids)
        {
            string best = ids[0];
            foreach (var id in ids) if (c.Owns(id)) best = id;
            return best;
        }

        /// <summary>Thought bubble above the customer picturing the order.</summary>
        static Transform OrderBubble(LevelContext c, CharacterRig rig, Order order)
        {
            var root = Prop.Group("OrderBubble", rig.transform).transform;
            root.localPosition = new Vector3(0.35f, 1.5f, 0.1f);
            root.localRotation = Quaternion.identity;
            var cloud = Prop.CachedMesh("order_cloud", b =>
            {
                b.Sphere(Vector3.zero, new Vector3(0.26f, 0.3f, 0.05f), 10, 18, _ => Palette.White);
                b.Sphere(new Vector3(-0.2f, -0.3f, 0), 0.05f, Palette.White, 6, 8);
                b.Sphere(new Vector3(-0.28f, -0.4f, 0), 0.03f, Palette.White, 6, 8);
                return b;
            });
            Prop.Make("Cloud", cloud, root, null, Prop.Col.None, false);

            float y = -0.17f;
            var vessel = Prop.Make("Vessel", order.Cone ? KitchenMeshes.Cone("cone_classic") : KitchenMeshes.Cup("cup_plain"), root).transform;
            vessel.localPosition = new Vector3(0, order.Cone ? y - 0.08f : y, 0.06f);
            vessel.localScale = Vector3.one * (order.Cone ? 0.38f : 0.42f);
            y += order.Cone ? 0.08f : 0.1f;
            foreach (var f in order.Scoops)
            {
                var s = Prop.Make("Scoop", FoodMeshes.Scoop(), root, Materials.Glossy).transform;
                s.localPosition = new Vector3(0, y, 0.06f);
                s.localScale = Vector3.one * 0.4f;
                Prop.Tint(s.GetComponent<Renderer>(), Palette.FlavorColor(f));
                y += 0.075f;
            }
            if (order.Topping != null)
            {
                Mesh m = order.Topping switch
                {
                    "cherry" => FoodMeshes.Cherry(),
                    "wafer" => FoodMeshes.Wafer(),
                    "syrup" => FoodMeshes.Drop(),
                    _ => FoodMeshes.Star(),
                };
                var t = Prop.Make("Topping", m, root, Materials.Glossy).transform;
                t.localPosition = new Vector3(0.0f, y + 0.02f, 0.06f);
                t.localScale = Vector3.one * 0.6f;
                if (order.Topping == "syrup") Prop.Tint(t.GetComponent<Renderer>(), Palette.SauceColor("chocolate"));
                if (order.Topping == "sprinkles") Prop.Tint(t.GetComponent<Renderer>(), Palette.Rainbow[0]);
            }
            Wiggle.PopIn(root);
            return root;
        }
    }
}
