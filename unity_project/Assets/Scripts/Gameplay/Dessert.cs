using System.Collections.Generic;
using IceCreamWorld.Audio;
using IceCreamWorld.Procedural;
using IceCreamWorld.Props;
using UnityEngine;

namespace IceCreamWorld.Gameplay
{
    public enum VesselKind { Cone, Cup, SundaeGlass, Bowl, Pan, Popsicle }

    /// <summary>
    /// The treat being built: a vessel plus a stack of scoops, layers, sauces
    /// and toppings. Tracks the current top height so new parts land on top.
    /// </summary>
    public class Dessert : MonoBehaviour
    {
        public VesselKind Kind;
        public Transform Content;       // parent for everything added (rotates with the dessert)
        public float TopY;              // local height of the current top surface
        public float Radius = 0.14f;    // radius of the current top surface
        public Collider TapArea;        // generous collider for decorating taps
        public readonly List<string> Flavors = new();
        public readonly List<string> Toppings = new();
        public int ScoopCount;

        Transform _vessel;
        Renderer _layerRenderer;

        public static Dessert Create(VesselKind kind, string style, Transform parent, Vector3 pos)
        {
            var go = Prop.Group("Dessert", parent);
            go.transform.position = pos;
            var d = go.AddComponent<Dessert>();
            d.Kind = kind;
            d.Content = Prop.Group("Content", go.transform).transform;

            switch (kind)
            {
                case VesselKind.Cone:
                    d._vessel = Prop.Make("Cone", KitchenMeshes.Cone(style), d.Content).transform;
                    d.TopY = 0.41f;
                    d.Radius = 0.12f;
                    break;
                case VesselKind.Cup:
                    d._vessel = Prop.Make("Cup", KitchenMeshes.Cup(style), d.Content).transform;
                    d.TopY = 0.03f;
                    d.Radius = 0.15f;
                    break;
                case VesselKind.SundaeGlass:
                    d._vessel = Prop.Make("Glass", KitchenMeshes.SundaeGlass(), d.Content, Materials.Transparent, Prop.Col.None, false).transform;
                    d.TopY = 0.26f;
                    d.Radius = 0.14f;
                    break;
                case VesselKind.Bowl:
                    d._vessel = Prop.Make("Bowl", KitchenMeshes.Bowl(Palette.Mint), d.Content).transform;
                    d._vessel.localScale = Vector3.one * 0.6f;
                    d.TopY = 0.03f;
                    d.Radius = 0.18f;
                    break;
                case VesselKind.Pan:
                    d._vessel = Prop.Make("Pan", KitchenMeshes.DisplayPan(), d.Content).transform;
                    d._vessel.localPosition = new Vector3(0, 0.06f, 0);
                    d.TopY = 0.1f;
                    d.Radius = 0.25f;
                    break;
                case VesselKind.Popsicle:
                    d.TopY = 0.3f;
                    d.Radius = 0.1f;
                    break;
            }
            var tap = go.AddComponent<BoxCollider>();
            tap.center = new Vector3(0, 0.35f, 0);
            tap.size = new Vector3(0.7f, 0.9f, 0.7f);
            d.TapArea = tap;
            return d;
        }

        public Vector3 TopWorld => Content.TransformPoint(new Vector3(0, TopY, 0));

        /// <summary>Drops a scoop of the given flavour on top (with squash animation).</summary>
        public Transform AddScoop(string flavor, bool animate = true)
        {
            var color = Palette.FlavorColor(flavor);
            var s = Prop.Make("Scoop_" + flavor, FoodMeshes.Scoop(), Content, Materials.Glossy);
            Prop.Tint(s.GetComponent<Renderer>(), color);
            float sink = ScoopCount == 0 && Kind == VesselKind.Cone ? 0.06f : 0.04f;
            var local = new Vector3(Random.Range(-0.01f, 0.01f), TopY - sink, Random.Range(-0.01f, 0.01f));
            s.transform.localRotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
            float scale = Kind == VesselKind.Cup ? 1.1f : Kind == VesselKind.SundaeGlass ? 1.05f : 1f;
            s.transform.localScale = Vector3.one * scale;
            Flavors.Add(flavor);
            ScoopCount++;
            TopY = local.y + 0.21f * scale;
            Radius = 0.12f;
            if (animate)
            {
                s.transform.localPosition = local + Vector3.up * 0.6f;
                Wiggle.FlyTo(s.transform, Content.TransformPoint(local), 0.35f, 0f, () =>
                {
                    if (s == null) return;
                    Wiggle.Squash(s.transform, 0.25f, 0.25f);
                    GameAudio.Instance?.Play("sfx_drop");
                });
            }
            else s.transform.localPosition = local;
            return s.transform;
        }

        /// <summary>Starts a new liquid layer in a cup/glass; returns the layer for PourStep to grow.</summary>
        public Transform BeginLayer(string flavor, float innerRadius)
        {
            var layer = Prop.Make("Layer_" + flavor, KitchenMeshes.LiquidColumn(), Content, Materials.Glossy);
            layer.transform.localPosition = new Vector3(0, TopY, 0);
            layer.transform.localScale = new Vector3(innerRadius, 0.001f, innerRadius);
            _layerRenderer = layer.GetComponent<Renderer>();
            Prop.Tint(_layerRenderer, Palette.FlavorColor(flavor));
            Flavors.Add(flavor);
            return layer.transform;
        }

        /// <summary>Commits the height of the current layer.</summary>
        public void EndLayer(Transform layer)
        {
            TopY = layer.localPosition.y + layer.localScale.y;
            Radius = layer.localScale.x;
        }

        /// <summary>Sauce drizzle blob that grows over the top.</summary>
        public Transform AddSauce(string sauce)
        {
            var blob = Prop.Make("Sauce_" + sauce, FoodMeshes.SauceBlob(), Content, Materials.Glossy, Prop.Col.None, false);
            blob.transform.localPosition = new Vector3(0, TopY - 0.02f, 0);
            blob.transform.localScale = new Vector3(0.1f, 1, 0.1f);
            Prop.Tint(blob.GetComponent<Renderer>(), Palette.SauceColor(sauce));
            Toppings.Add("sauce_" + sauce);
            return blob.transform;
        }

        /// <summary>Places a topping mesh at a world point on the dessert surface.</summary>
        public Transform PlaceTopping(string id, Mesh mesh, Vector3 worldPoint, Color? tint = null, float scale = 1f, bool glossy = false)
        {
            var go = Prop.Make("Topping_" + id, mesh, Content, glossy ? Materials.Glossy : Materials.Opaque, Prop.Col.None, false);
            var local = Content.InverseTransformPoint(worldPoint);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(Random.Range(-15, 15), Random.Range(0, 360), Random.Range(-15, 15));
            go.transform.localScale = Vector3.one * scale;
            if (tint.HasValue) Prop.Tint(go.GetComponent<Renderer>(), tint.Value);
            Toppings.Add(id);
            Wiggle.PopIn(go.transform, 0.3f);
            return go.transform;
        }

        /// <summary>Snaps a world point to the dessert's top surface (for taps that miss slightly).</summary>
        public Vector3 SurfacePoint(Vector3 worldHint)
        {
            var local = Content.InverseTransformPoint(worldHint);
            var flat = new Vector2(local.x, local.z);
            if (flat.magnitude > Radius * 0.85f) flat = flat.normalized * Radius * 0.85f;
            float dome = Kind == VesselKind.Cup || Kind == VesselKind.Pan ? 0f : Mathf.Sqrt(Mathf.Max(0, 1 - flat.sqrMagnitude / (Radius * Radius))) * 0.05f;
            return Content.TransformPoint(new Vector3(flat.x, TopY - 0.015f + dome, flat.y));
        }
    }
}
