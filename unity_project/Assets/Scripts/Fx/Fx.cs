using System.Collections.Generic;
using IceCreamWorld.Procedural;
using IceCreamWorld.Props;
using UnityEngine;

namespace IceCreamWorld.Fx
{
    /// <summary>
    /// Pooled particle effects (sparkles, splashes, sprinkles, frost, confetti,
    /// stars). Systems are created once and reused to avoid allocations.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        public static Fx Instance { get; private set; }

        readonly Dictionary<string, ParticleSystem> _systems = new();

        void Awake()
        {
            Instance = this;
        }

        ParticleSystem Get(string key, Mesh mesh, float size, float speed, float life, float gravity,
            ParticleSystemShapeType shape = ParticleSystemShapeType.Sphere, float radius = 0.05f, bool spin = true)
        {
            if (_systems.TryGetValue(key, out var ps) && ps != null) return ps;
            var go = new GameObject("Fx_" + key);
            go.transform.SetParent(transform, false);
            ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
            main.gravityModifier = gravity;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation3D = spin;
            if (spin)
            {
                main.startRotationX = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            }

            var emission = ps.emission;
            emission.rateOverTime = 0;

            var sh = ps.shape;
            sh.shapeType = shape;
            sh.radius = radius;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0, 0.4f), new Keyframe(0.15f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1, 0f)));

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = mesh;
            r.sharedMaterial = Materials.Particle;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.alignment = ParticleSystemRenderSpace.World;
            r.enableGPUInstancing = false;
            // Match the particle shader's inputs exactly (POSITION, NORMAL, COLOR).
            r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position,
                ParticleSystemVertexStream.Normal,
                ParticleSystemVertexStream.Color,
            });

            go.SetActive(true);
            _systems[key] = ps;
            return ps;
        }

        /// <summary>
        /// Colour is applied per particle system through the material tint
        /// (one system per colour), which renders identically on every GPU.
        /// </summary>
        ParticleSystem Tinted(ParticleSystem template, string key, Color c)
        {
            string k = key + "#" + ColorUtility.ToHtmlStringRGB(c);
            if (_systems.TryGetValue(k, out var ps) && ps != null) return ps;
            ps = Instantiate(template, transform);
            ps.name = "Fx_" + k;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", c);
            r.SetPropertyBlock(mpb);
            _systems[k] = ps;
            return ps;
        }

        void Emit(ParticleSystem template, string key, Vector3 pos, Quaternion rot, int count, params Color[] colors)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            for (int i = 0; i < colors.Length; i++)
            {
                var ps = Tinted(template, key, colors[i]);
                ps.transform.SetPositionAndRotation(pos, rot);
                int n = count / colors.Length + (i < count % colors.Length ? 1 : 0);
                if (n > 0) ps.Emit(p, n);
            }
        }

        void Burst(ParticleSystem ps, Vector3 pos, int count, Color a, Color b, Vector3? dir = null)
        {
            var rot = dir.HasValue ? Quaternion.LookRotation(dir.Value) : Quaternion.identity;
            Emit(ps, ps.name, pos, rot, count, a, Color.Lerp(a, b, 0.5f), b);
        }

        public void Sparkle(Vector3 pos, int count = 18) =>
            Burst(Get("sparkle", FoodMeshes.Star(), 0.35f, 1.4f, 0.8f, -0.05f), pos, count, Palette.Lemon, Palette.White);

        public void Hearts(Vector3 pos, int count = 8) =>
            Burst(Get("hearts", FoodMeshes.Heart(), 0.5f, 0.8f, 1.2f, -0.15f, spin: false), pos, count, Palette.Strawberry, Palette.Hex("#FF9FB2"));

        public void Splash(Vector3 pos, Color c, int count = 16) =>
            Burst(Get("splash", FoodMeshes.Drop(), 0.6f, 1.6f, 0.6f, 1.5f, ParticleSystemShapeType.Hemisphere), pos, count, c, Palette.Lighten(c, 0.4f));

        public void Bubbles(Vector3 pos, int count = 12) =>
            Burst(Get("bubbles", FoodMeshes.Drop(), 0.5f, 0.4f, 1.2f, -0.2f, ParticleSystemShapeType.Sphere, 0.15f), pos, count, Palette.White, Palette.Sky);

        public void Sprinkles(Vector3 pos, Color[] colors, int count = 24)
        {
            var ps = Get("sprinkles", FoodMeshes.Sprinkle(), 1f, 0.3f, 1.2f, 1.2f, ParticleSystemShapeType.Circle, 0.08f);
            Emit(ps, "sprinkles", pos, Quaternion.identity, count, colors);
        }

        public void Frost(Vector3 pos, int count = 20) =>
            Burst(Get("frost", FoodMeshes.Star(), 0.25f, 0.6f, 1.4f, -0.1f, ParticleSystemShapeType.Box, 0.3f), pos, count, Palette.White, Palette.Sky);

        public void Crumbs(Vector3 pos, Color c, int count = 10) =>
            Burst(Get("crumbs", FoodMeshes.FruitCube("crumb", Color.white), 0.4f, 1.2f, 0.6f, 2f, ParticleSystemShapeType.Hemisphere), pos, count, c, Palette.Lighten(c, 0.3f));

        public void Confetti(Vector3 pos, int count = 60)
        {
            var ps = Get("confetti", FoodMeshes.Sprinkle(), 1.6f, 3f, 2.2f, 0.6f, ParticleSystemShapeType.Cone, 0.2f);
            Emit(ps, "confetti", pos, Quaternion.LookRotation(Vector3.up), count, Palette.Rainbow);
        }

        public void StarBurst(Vector3 pos) =>
            Burst(Get("stars_big", FoodMeshes.Star(), 1.2f, 2.2f, 1.2f, 0.4f, ParticleSystemShapeType.Sphere, 0.1f), pos, 12, Palette.Lemon, Palette.Hex("#FFC233"));
    }
}
