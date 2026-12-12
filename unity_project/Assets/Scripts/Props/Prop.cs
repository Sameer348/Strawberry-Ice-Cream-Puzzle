using System;
using System.Collections.Generic;
using IceCreamWorld.Procedural;
using UnityEngine;
using UnityEngine.Rendering;

namespace IceCreamWorld.Props
{
    /// <summary>Helpers to turn generated meshes into scene objects, with a mesh cache.</summary>
    public static class Prop
    {
        static readonly Dictionary<string, Mesh> Cache = new();

        public static Mesh CachedMesh(string key, Func<MeshBuilder, MeshBuilder> build)
        {
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = build(new MeshBuilder()).ToMesh(key);
            Cache[key] = m;
            return m;
        }

        public enum Col { None, Box, Sphere, Capsule, Mesh }

        public static GameObject Make(string name, Mesh mesh, Transform parent = null, Material mat = null,
            Col collider = Col.None, bool castShadows = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat != null ? mat : Materials.Opaque;
            r.shadowCastingMode = castShadows && r.sharedMaterial.renderQueue < 3000
                ? ShadowCastingMode.On
                : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            switch (collider)
            {
                case Col.Box: go.AddComponent<BoxCollider>(); break;
                case Col.Sphere: go.AddComponent<SphereCollider>(); break;
                case Col.Capsule: go.AddComponent<CapsuleCollider>(); break;
                case Col.Mesh: go.AddComponent<MeshCollider>().sharedMesh = mesh; break;
            }
            return go;
        }

        public static GameObject Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>Large, forgiving tap target around an object (kids' fingers).</summary>
        public static SphereCollider AddTapTarget(GameObject go, float radius, Vector3 centre = default)
        {
            var c = go.AddComponent<SphereCollider>();
            c.radius = radius;
            c.center = centre;
            return c;
        }

        static MaterialPropertyBlock _mpb;

        /// <summary>Tints a renderer (used for liquids/scoops whose colour changes at runtime).</summary>
        public static void Tint(Renderer r, Color c)
        {
            _mpb ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_BaseColor", c);
            r.SetPropertyBlock(_mpb);
        }

        public static void Tint(GameObject go, Color c)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) Tint(r, c);
        }

        public static void DestroyChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i).gameObject;
                c.SetActive(false);
                UnityEngine.Object.Destroy(c);
            }
        }
    }
}
