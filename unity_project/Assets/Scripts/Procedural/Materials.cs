using UnityEngine;
using UnityEngine.Rendering;

namespace IceCreamWorld.Procedural
{
    /// <summary>
    /// Shared materials. Opaque objects all use one CandyToon material (colour
    /// comes from vertex colours), which keeps draw-call cost low on phones.
    /// </summary>
    public static class Materials
    {
        static Shader _toon;
        static Material _opaque, _glossy, _transparent, _particle;

        /// <summary>Called by GameDirector with the shader reference serialized in the scene
        /// (so the shader is always included in builds).</summary>
        public static void Init(Shader toon, Shader particle = null)
        {
            _toon = toon;
            _particleShader = particle;
        }

        static Shader _particleShader;

        static Shader Toon
        {
            get
            {
                if (_toon == null) _toon = Shader.Find("IceCreamWorld/CandyToon");
                return _toon;
            }
        }

        static Material Make(string name, float gloss, float rim)
        {
            var m = new Material(Toon) { name = name, enableInstancing = true };
            m.SetFloat("_Gloss", gloss);
            m.SetFloat("_Rim", rim);
            return m;
        }

        public static Material Opaque => _opaque ??= Make("CandyOpaque", 0.35f, 0.3f);

        /// <summary>Shinier variant for ice cream, sauces and glazed things.</summary>
        public static Material Glossy => _glossy ??= Make("CandyGlossy", 0.85f, 0.35f);

        public static Material Particle
        {
            get
            {
                if (_particle != null) return _particle;
                var sh = _particleShader != null ? _particleShader : Shader.Find("IceCreamWorld/CandyParticle");
                return _particle = sh != null ? new Material(sh) { name = "CandyParticle" } : Make("CandyParticle", 0.6f, 0.15f);
            }
        }

        public static Material Transparent
        {
            get
            {
                if (_transparent != null) return _transparent;
                var m = Make("CandyGlass", 0.95f, 0.6f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
                return _transparent = m;
            }
        }
    }
}
