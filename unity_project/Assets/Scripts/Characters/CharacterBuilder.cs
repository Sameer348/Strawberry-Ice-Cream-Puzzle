using System.Collections.Generic;
using IceCreamWorld.Procedural;
using IceCreamWorld.Props;
using UnityEngine;

namespace IceCreamWorld.Characters
{
    /// <summary>Look of one cartoon character.</summary>
    public struct CharacterLook
    {
        public Color Skin, Shirt, Hair, Accent;
        public float Height;      // body scale, kids ~0.8, chef 1
        public bool ChefHat;
        public int HairStyle;     // 0 short, 1 pigtails, 2 bun, 3 cap
        public string Key;
    }

    /// <summary>
    /// Builds original rounded cartoon characters from generated parts:
    /// the chef mascot "Berry" and a cast of child customers.
    /// </summary>
    public static class CharacterBuilder
    {
        public static readonly CharacterLook Chef = new()
        {
            Key = "chef", Skin = Palette.Hex("#FFD9C2"), Shirt = Palette.White, Hair = Palette.Hex("#6B4031"),
            Accent = Palette.Strawberry, Height = 1f, ChefHat = true, HairStyle = 0,
        };

        public static readonly CharacterLook[] Customers =
        {
            new() { Key = "c0", Skin = Palette.Hex("#FFD7B8"), Shirt = Palette.Sky, Hair = Palette.Hex("#3A2A20"), Accent = Palette.Lemon, Height = 0.8f, HairStyle = 1 },
            new() { Key = "c1", Skin = Palette.Hex("#C98E64"), Shirt = Palette.Mint, Hair = Palette.Hex("#1F1A18"), Accent = Palette.Strawberry, Height = 0.78f, HairStyle = 3 },
            new() { Key = "c2", Skin = Palette.Hex("#F2C29B"), Shirt = Palette.Lilac, Hair = Palette.Hex("#E8A33A"), Accent = Palette.Sky, Height = 0.82f, HairStyle = 2 },
            new() { Key = "c3", Skin = Palette.Hex("#8D5A3B"), Shirt = Palette.Lemon, Hair = Palette.Hex("#2B1B14"), Accent = Palette.Mint, Height = 0.8f, HairStyle = 0 },
            new() { Key = "c4", Skin = Palette.Hex("#FFE0CC"), Shirt = Palette.Peach, Hair = Palette.Hex("#A0522D"), Accent = Palette.Lilac, Height = 0.76f, HairStyle = 1 },
            new() { Key = "c5", Skin = Palette.Hex("#E0AC82"), Shirt = Palette.Strawberry, Hair = Palette.Hex("#4A3020"), Accent = Palette.Sky, Height = 0.84f, HairStyle = 3 },
        };

        static List<Vector2> P(params float[] rh)
        {
            var l = new List<Vector2>();
            for (int i = 0; i < rh.Length; i += 2) l.Add(new Vector2(rh[i], rh[i + 1]));
            return l;
        }

        public static CharacterRig Build(CharacterLook look, Transform parent)
        {
            var root = Prop.Group("Character_" + look.Key, parent);
            var rig = root.AddComponent<CharacterRig>();
            var visual = Prop.Group("Visual", root.transform);
            visual.transform.localScale = Vector3.one * look.Height * 1.45f;
            rig.Visual = visual.transform;

            // Body: soft pear shape with an apron/shirt split.
            var bodyMesh = Prop.CachedMesh("body_" + look.Key, b =>
            {
                b.Lathe(P(0, 0, 0.22f, 0.02f, 0.27f, 0.15f, 0.26f, 0.32f, 0.19f, 0.46f, 0.1f, 0.52f, 0, 0.53f), 28,
                    (u, v) => look.ChefHat && v < 0.75f && (u < 0.12f || u > 0.38f) && u < 0.62f
                        ? (v < 0.75f ? Palette.Lighten(look.Accent, 0.3f) : look.Shirt)
                        : look.Shirt);
                // buttons
                for (int i = 0; i < 3; i++)
                    b.Sphere(new Vector3(0.26f - i * 0.02f, 0.18f + i * 0.1f, 0), 0.022f, look.Accent, 6, 8);
                // feet
                b.At(new Vector3(0.05f, 0.02f, 0.1f), Quaternion.identity, new Vector3(1, 0.6f, 1.3f)).Sphere(Vector3.zero, 0.07f, Palette.Cocoa, 6, 10);
                b.At(new Vector3(0.05f, 0.02f, -0.1f), Quaternion.identity, new Vector3(1, 0.6f, 1.3f)).Sphere(Vector3.zero, 0.07f, Palette.Cocoa, 6, 10);
                return b;
            });
            var body = Prop.Make("Body", bodyMesh, visual.transform);
            body.transform.localRotation = Quaternion.Euler(0, -90, 0); // buttons face +Z (forward)
            rig.Body = body.transform;

            // Head
            var headPivot = Prop.Group("HeadPivot", visual.transform);
            headPivot.transform.localPosition = new Vector3(0, 0.5f, 0);
            rig.Head = headPivot.transform;
            var headMesh = Prop.CachedMesh("head_" + look.Key, b =>
            {
                b.Sphere(new Vector3(0, 0.24f, 0), new Vector3(0.25f, 0.23f, 0.23f), 16, 24, _ => look.Skin);
                // ears
                b.At(new Vector3(0.245f, 0.23f, 0), Quaternion.identity, new Vector3(0.5f, 1, 1)).Sphere(Vector3.zero, 0.05f, look.Skin, 6, 10);
                b.At(new Vector3(-0.245f, 0.23f, 0), Quaternion.identity, new Vector3(0.5f, 1, 1)).Sphere(Vector3.zero, 0.05f, look.Skin, 6, 10);
                b.Reset();
                AddHair(b, look);
                return b;
            });
            Prop.Make("Head", headMesh, headPivot.transform);

            // Face parts as separate objects so they can animate.
            var eyeMesh = Prop.CachedMesh("eye", b =>
            {
                b.Sphere(Vector3.zero, new Vector3(0.035f, 0.045f, 0.02f), 8, 12, _ => Palette.Ink);
                b.Sphere(new Vector3(0.012f, 0.015f, 0.016f), 0.011f, Palette.White, 4, 6);
                return b;
            });
            rig.EyeL = Prop.Make("EyeL", eyeMesh, headPivot.transform, null, Prop.Col.None, false).transform;
            rig.EyeL.localPosition = new Vector3(-0.085f, 0.27f, 0.215f);
            rig.EyeR = Prop.Make("EyeR", eyeMesh, headPivot.transform, null, Prop.Col.None, false).transform;
            rig.EyeR.localPosition = new Vector3(0.085f, 0.27f, 0.215f);

            var cheekMesh = Prop.CachedMesh("cheek", b =>
                b.Sphere(Vector3.zero, new Vector3(0.04f, 0.025f, 0.01f), 6, 10, _ => Palette.Hex("#FF9FB2")));
            Prop.Make("CheekL", cheekMesh, headPivot.transform, null, Prop.Col.None, false).transform.localPosition = new Vector3(-0.15f, 0.2f, 0.2f);
            Prop.Make("CheekR", cheekMesh, headPivot.transform, null, Prop.Col.None, false).transform.localPosition = new Vector3(0.15f, 0.2f, 0.2f);

            var smileMesh = Prop.CachedMesh("smile", b =>
            {
                b.At(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one)
                    .Torus(Vector3.zero, 0.05f, 0.011f, 14, 6, (_, _) => Palette.Ink, 0.5f);
                return b;
            });
            rig.Smile = Prop.Make("Smile", smileMesh, headPivot.transform, null, Prop.Col.None, false).transform;
            // The half-torus already curves downwards (a smile); keep it
            // unrotated and just outside the face so the whole arc shows.
            rig.Smile.localPosition = new Vector3(0, 0.2f, 0.228f);
            rig.Smile.localRotation = Quaternion.identity;

            var mouthMesh = Prop.CachedMesh("open_mouth", b =>
            {
                b.Sphere(Vector3.zero, new Vector3(0.05f, 0.04f, 0.02f), 8, 12, _ => Palette.Hex("#8E2E44"));
                b.Sphere(new Vector3(0, -0.015f, 0.008f), new Vector3(0.03f, 0.015f, 0.012f), 6, 8, _ => Palette.Hex("#FF7A90"));
                return b;
            });
            rig.OpenMouth = Prop.Make("OpenMouth", mouthMesh, headPivot.transform, null, Prop.Col.None, false).transform;
            rig.OpenMouth.localPosition = new Vector3(0, 0.17f, 0.215f);
            rig.OpenMouth.gameObject.SetActive(false);

            if (look.ChefHat)
            {
                var hatMesh = Prop.CachedMesh("chef_hat", b =>
                {
                    b.Cylinder(Vector3.zero, 0.2f, 0.1f, Palette.White, 24);
                    b.Sphere(new Vector3(0, 0.2f, 0), new Vector3(0.24f, 0.14f, 0.24f), 10, 20, _ => Palette.White,
                        d => 1 + 0.1f * Mathf.Cos(Mathf.Atan2(d.z, d.x) * 5) * Mathf.Clamp01(1 - Mathf.Abs(d.y)));
                    b.Torus(new Vector3(0, 0.03f, 0), 0.2f, 0.02f, 24, 6, (_, _) => Palette.Strawberry);
                    return b;
                });
                var hat = Prop.Make("ChefHat", hatMesh, headPivot.transform);
                hat.transform.localPosition = new Vector3(0, 0.42f, 0);
            }

            // Arms with pivots at the shoulders.
            var armMesh = Prop.CachedMesh("arm_" + look.Key, b =>
            {
                b.Lathe(P(0.05f, 0, 0.055f, -0.02f, 0.05f, -0.2f, 0, -0.22f), 12, (_, _) => look.Shirt, true);
                b.Sphere(new Vector3(0, -0.24f, 0), 0.055f, look.Skin, 8, 10);
                return b;
            });
            rig.ArmL = Prop.Group("ArmL", visual.transform).transform;
            rig.ArmL.localPosition = new Vector3(-0.22f, 0.4f, 0);
            Prop.Make("Arm", armMesh, rig.ArmL);
            rig.ArmR = Prop.Group("ArmR", visual.transform).transform;
            rig.ArmR.localPosition = new Vector3(0.22f, 0.4f, 0);
            Prop.Make("Arm", armMesh, rig.ArmR);
            rig.ArmL.localRotation = Quaternion.Euler(0, 0, -15);
            rig.ArmR.localRotation = Quaternion.Euler(0, 0, 15);

            // soft blob shadow
            var shadowMesh = Prop.CachedMesh("blob_shadow", b =>
                b.Lathe(P(0.3f, 0.0f, 0, 0.001f), 24, (_, _) => new Color(0.35f, 0.2f, 0.3f, 0.25f)));
            var shadow = Prop.Make("Shadow", shadowMesh, root.transform, Materials.Transparent, Prop.Col.None, false);
            shadow.transform.localPosition = new Vector3(0, 0.005f, 0);
            shadow.transform.localScale = new Vector3(look.Height * 1.45f, 1, look.Height * 1.2f);

            rig.Init();
            return rig;
        }

        static void AddHair(MeshBuilder b, CharacterLook look)
        {
            var hair = look.Hair;
            switch (look.HairStyle)
            {
                case 1: // pigtails
                    b.Sphere(new Vector3(0, 0.32f, -0.02f), new Vector3(0.26f, 0.18f, 0.24f), 10, 18, _ => hair, d => d.z > 0.55f && d.y < 0.5f ? 0.9f : 1f);
                    b.Sphere(new Vector3(-0.27f, 0.25f, -0.05f), 0.08f, hair, 8, 10);
                    b.Sphere(new Vector3(0.27f, 0.25f, -0.05f), 0.08f, hair, 8, 10);
                    b.Sphere(new Vector3(-0.26f, 0.32f, -0.03f), 0.03f, look.Accent, 6, 8);
                    b.Sphere(new Vector3(0.26f, 0.32f, -0.03f), 0.03f, look.Accent, 6, 8);
                    break;
                case 2: // bun
                    b.Sphere(new Vector3(0, 0.32f, -0.02f), new Vector3(0.26f, 0.17f, 0.24f), 10, 18, _ => hair, d => d.z > 0.55f && d.y < 0.5f ? 0.9f : 1f);
                    b.Sphere(new Vector3(0, 0.5f, -0.05f), 0.1f, hair, 8, 12);
                    b.Torus(new Vector3(0, 0.44f, -0.05f), 0.08f, 0.018f, 14, 6, (_, _) => look.Accent);
                    break;
                case 3: // cap
                    b.Sphere(new Vector3(0, 0.34f, 0), new Vector3(0.26f, 0.16f, 0.25f), 10, 18, _ => look.Accent);
                    b.At(new Vector3(0, 0.33f, 0.24f), Quaternion.Euler(-10, 0, 0), new Vector3(1, 0.15f, 0.8f)).Sphere(Vector3.zero, 0.17f, look.Accent, 6, 12);
                    b.Reset();
                    break;
                default: // short
                    b.Sphere(new Vector3(0, 0.32f, -0.02f), new Vector3(0.26f, 0.17f, 0.24f), 10, 18, _ => hair, d => d.z > 0.55f && d.y < 0.5f ? 0.9f : 1f);
                    break;
            }
        }
    }
}
