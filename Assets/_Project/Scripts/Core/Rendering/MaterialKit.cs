using UnityEngine;
using UnityEngine.Rendering;

namespace CozyGame.Core
{
    /// <summary>
    /// Placeholder geometry + materials. Everything is built from primitives tinted with
    /// MaterialPropertyBlocks, so one shared material covers the whole game.
    /// ART: replace primitive builders with real models/prefabs later.
    /// </summary>
    public static class MaterialKit
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");

        static Material _opaque, _glass, _emissive;
        static MaterialPropertyBlock _mpb;

        public static Material Opaque
        {
            get
            {
                if (_opaque == null)
                {
                    _opaque = Resources.Load<Material>("Materials/CozyOpaque");
                    if (_opaque == null) _opaque = CreateBase("CozyOpaque");
                }
                return _opaque;
            }
        }

        public static Material Glass
        {
            get
            {
                if (_glass == null)
                {
                    _glass = Resources.Load<Material>("Materials/CozyGlass");
                    if (_glass == null) { _glass = CreateBase("CozyGlass"); MakeTransparent(_glass); }
                }
                return _glass;
            }
        }

        public static Material Emissive
        {
            get
            {
                if (_emissive == null)
                {
                    _emissive = Resources.Load<Material>("Materials/CozyEmissive");
                    if (_emissive == null) { _emissive = CreateBase("CozyEmissive"); MakeEmissive(_emissive); }
                }
                return _emissive;
            }
        }

        public static Material CreateBase(string name)
        {
            Material source = GraphicsSettings.currentRenderPipeline != null
                ? GraphicsSettings.currentRenderPipeline.defaultMaterial
                : null;
            var m = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name = name;
            m.SetFloat(Smoothness, 0.25f);
            return m;
        }

        public static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetFloat(Smoothness, 0.9f);
        }

        public static void MakeEmissive(Material m)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor(EmissionColor, Color.white);
        }

        public static void Paint(Renderer r, Color color, Color? emission = null)
        {
            _mpb ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColor, color);
            _mpb.SetColor(ColorId, color);
            if (emission.HasValue) _mpb.SetColor(EmissionColor, emission.Value);
            r.SetPropertyBlock(_mpb);
        }

        /// <summary>Make one renderer matte (e.g. smoke/dust using the transparent material).</summary>
        public static void Matte(Renderer r)
        {
            _mpb ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetFloat(Smoothness, 0f);
            _mpb.SetFloat("_Metallic", 0f);
            r.SetPropertyBlock(_mpb);
        }

        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos,
            Vector3 scale, Color color, bool collider = true, Material material = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            else if (type == PrimitiveType.Cylinder)
            {
                // The built-in cylinder uses a CapsuleCollider, which becomes a big dome on wide flat
                // cylinders (platforms, rugs). Use the real shape instead.
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.AddComponent<MeshCollider>().convex = true;
            }
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = material != null ? material : Opaque;
            Paint(r, color);
            return go;
        }

        public static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Color color, bool collider = true)
            => Prim(PrimitiveType.Cube, name, parent, localPos, size, color, collider);

        public static GameObject Glow(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 size, Color color, float intensity = 2f)
        {
            var go = Prim(type, name, parent, localPos, size, color, false, Emissive);
            Paint(go.GetComponent<Renderer>(), color, color * intensity);
            return go;
        }

        public static Light PointLight(Transform parent, Vector3 localPos, Color color, float range, float intensity)
        {
            var go = new GameObject("Point Light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }
    }
}
