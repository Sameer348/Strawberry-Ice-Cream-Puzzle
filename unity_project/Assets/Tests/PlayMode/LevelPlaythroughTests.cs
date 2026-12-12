using System.Collections;
using System.Collections.Generic;
using System.IO;
using IceCreamWorld.Bridge;
using IceCreamWorld.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace IceCreamWorld.Tests
{
    /// <summary>
    /// Plays every level end to end with a simulated finger, through the real
    /// Flutter bridge entry point, and checks the events sent back to Flutter.
    /// Screenshots of each step are written to build_logs/shots for review.
    /// </summary>
    public class LevelPlaythroughTests
    {
        static readonly string[] Modes =
            { "strawberry_lab", "cone_studio", "cup_studio", "sundae_studio", "popsicle_factory", "gelato_truck" };

        static readonly string[] Starting = { "flavor_vanilla", "flavor_chocolate", "cone_classic", "cup_plain", "topping_syrup" };

        static readonly string[] Rewards =
        {
            "flavor_strawberry", "topping_sprinkles", "flavor_banana", "topping_choco_chips", "shop_strawberry_lamp",
            "cone_waffle", "cone_chocolate", "topping_rainbow", "cone_sugar", "topping_wafer",
            "cup_polka", "flavor_mint", "cup_stripes", "topping_fruit", "shop_cloud_shelf",
            "topping_cherry", "cup_sundae_glass", "topping_nuts", "flavor_caramel", "shop_party_bunting",
            "flavor_orange", "flavor_watermelon", "flavor_mango", "topping_berries", "shop_popsicle_sign",
            "flavor_pistachio", "flavor_lemon", "truck_stripes", "truck_balloons", "truck_star_lights",
        };

        static int _seq;

        public static IEnumerable<string> AllLevels()
        {
            foreach (var m in Modes)
                for (int l = 1; l <= 5; l++)
                    yield return m + ":" + l;
        }

        static string ShotDir
        {
            get
            {
                var d = Path.GetFullPath(Path.Combine(Application.dataPath, "../../build_logs/shots"));
                Directory.CreateDirectory(d);
                return d;
            }
        }

        static void Shot(Camera cam, string name)
        {
            var rt = cam.targetTexture;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(ShotDir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
            RenderTexture.active = prev;
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator LevelCanBeCompleted([ValueSource(nameof(AllLevels))] string id)
        {
            var parts = id.Split(':');
            string mode = parts[0];
            int level = int.Parse(parts[1]);
            int index = System.Array.IndexOf(Modes, mode) * 5 + (level - 1);

            var sent = new List<string>();
            void OnSent(string json) => sent.Add(json);
            FlutterBridge.Sent += OnSent;
            try
            {
                SceneManager.LoadScene("Boot");
                yield return null;
                yield return null;

                var cam = Camera.main;
                Assert.IsNotNull(cam, "camera");
                var rt = new RenderTexture(540, 960, 24);
                cam.targetTexture = rt;

                // Owned items as a player would have them when reaching this level.
                var owned = new List<string>(Starting);
                for (int i = 0; i < index; i++) owned.Add(Rewards[i]);
                var ownedJson = "[\"" + string.Join("\",\"", owned) + "\"]";

                var bridge = Object.FindFirstObjectByType<FlutterBridge>();
                Assert.IsNotNull(bridge, "bridge");
                bridge.OnFlutterMessage($"{{\"v\":1,\"seq\":{++_seq},\"event\":\"setSoundEnabled\",\"enabled\":false}}");
                bridge.OnFlutterMessage($"{{\"v\":1,\"seq\":{++_seq},\"event\":\"startLevel\",\"gameMode\":\"{mode}\",\"level\":{level},\"ownedItems\":{ownedJson}}}");

                var runner = Object.FindFirstObjectByType<StepRunner>();
                Assert.IsNotNull(runner, "runner");
                var pilot = new GameObject("AutoPilot").AddComponent<AutoPilot>();
                Time.timeScale = 3f;

                Step last = null;
                Coroutine auto = null;
                int stepNo = 0;
                float start = Time.realtimeSinceStartup;
                while (!sent.Exists(s => s.Contains("\"levelCompleted\"")))
                {
                    Assert.Less(Time.realtimeSinceStartup - start, 300f, $"timeout on step {stepNo}: {last?.GetType().Name} '{last?.Prompt}'");
                    Assert.IsFalse(sent.Exists(s => s.Contains("\"gameError\"")), "gameError: " + sent.Find(s => s.Contains("gameError")));
                    var cur = runner.Current;
                    if (cur != last && cur != null)
                    {
                        if (last != null) Shot(cam, $"{mode}_{level}_{stepNo:00}_{last.GetType().Name}");
                        if (auto != null) pilot.StopCoroutine(auto);
                        TouchInput.SimulateRelease();
                        last = cur;
                        stepNo++;
                        yield return null;
                        yield return null;
                        auto = pilot.StartCoroutine(cur.Auto(pilot));
                    }
                    yield return null;
                }
                Shot(cam, $"{mode}_{level}_{stepNo:00}_final");

                var done = sent.Find(s => s.Contains("\"levelCompleted\""));
                var ev = JsonUtility.FromJson<LevelDone>(done);
                Assert.AreEqual(mode, ev.gameMode);
                Assert.AreEqual(level, ev.level);
                Assert.That(ev.stars, Is.InRange(1, 3));
                Assert.IsTrue(sent.Exists(s => s.Contains("\"recipeCompleted\"") && s.Contains($"{mode}_{level}")), "recipeCompleted");

                int steps = 0;
                foreach (var s in sent)
                {
                    if (!s.Contains("\"stepChanged\"")) continue;
                    var st = JsonUtility.FromJson<StepEv>(s);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(st.prompt), "empty prompt in " + s);
                    Assert.That(st.totalSteps, Is.InRange(1, 99));
                    steps = st.totalSteps;
                }
                if (mode == "strawberry_lab") Assert.AreEqual(16, steps, "Strawberry Lab has 16 steps");
                Debug.Log($"[Playthrough] {id} done in {Time.realtimeSinceStartup - start:0.0}s, {steps} steps, stars {ev.stars}");

                Object.Destroy(pilot.gameObject);
                cam.targetTexture = null;
                rt.Release();
            }
            finally
            {
                FlutterBridge.Sent -= OnSent;
                TouchInput.EndSimulation();
                Time.timeScale = 1f;
            }
        }

        [System.Serializable] class LevelDone { public string gameMode; public int level; public int stars; }
        [System.Serializable] class StepEv { public string prompt; public int totalSteps; }
    }
}
