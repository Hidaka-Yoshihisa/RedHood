using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Shared toon and VFX material factory reading exclusively from Palette and Storybook shaders.
    /// </summary>
    public static class ToonMaterialFactory
    {
        public static Material CreateToon(Color baseColor, float outlineWidth = 2.2f, float rimStrength = 0.22f, Color? emission = null)
        {
            Shader shader = Shader.Find("RedHood/StorybookToon");
            if (shader == null)
            {
                Debug.LogError("Shader 'RedHood/StorybookToon' missing.");
                return null;
            }
            var mat = new Material(shader);
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_ShadowTint", Palette.Shadow);
            mat.SetColor("_RimColor", Palette.SunDay);
            mat.SetFloat("_RimStrength", rimStrength);
            mat.SetColor("_OutlineColor", Palette.Outline);
            mat.SetFloat("_OutlineWidth", outlineWidth);
            mat.SetColor("_EmissionColor", emission ?? Palette.NoEmission);
            return mat;
        }

        public static Material CreateToonTextured(Color baseColor, Texture2D map, float outlineWidth = 2.0f, float rimStrength = 0.16f, Color? emission = null)
        {
            Shader shader = Shader.Find("RedHood/StorybookToonTextured");
            if (shader == null)
            {
                Debug.LogError("Shader 'RedHood/StorybookToonTextured' missing.");
                return CreateToon(baseColor, outlineWidth, rimStrength, emission);
            }
            var mat = new Material(shader);
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_ShadowTint", Palette.Shadow);
            mat.SetColor("_RimColor", Palette.SunDay);
            mat.SetFloat("_RimStrength", rimStrength);
            mat.SetColor("_OutlineColor", Palette.Outline);
            mat.SetFloat("_OutlineWidth", outlineWidth);
            mat.SetColor("_EmissionColor", emission ?? Palette.NoEmission);
            if (map != null) mat.SetTexture("_BaseMap", map);
            return mat;
        }

        public static Material CreateVfx(Color edgeColor, Color coreColor, int mode, float speed = 3.5f, float alpha = 0.92f, float hdrBoost = 2.65f, bool? additiveOverride = null)
        {
            Shader shader = Shader.Find("RedHood/StorybookVfx");
            if (shader == null)
            {
                Debug.LogError("Shader 'RedHood/StorybookVfx' missing.");
                return CreateToon(edgeColor, 0f, 0.35f, coreColor * 0.8f);
            }
            bool useAdditive = additiveOverride ?? (mode != 5 && mode != 7);
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", edgeColor);
            mat.SetColor("_CoreColor", coreColor);
            mat.SetFloat("_Progress", 0f);
            mat.SetFloat("_Mode", mode);
            mat.SetFloat("_Speed", speed);
            mat.SetFloat("_Alpha", alpha);
            mat.SetFloat("_HdrBoost", hdrBoost);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(useAdditive
                ? UnityEngine.Rendering.BlendMode.One
                : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            return mat;
        }

        public static Material CreateDistortion(Color rimTint, Color coreTint, int shapeMode = 0, float strength = 0.044f, float speed = 4.6f, float alpha = 0.88f)
        {
            Shader shader = Shader.Find("RedHood/StorybookDistortion");
            if (shader == null)
            {
                return CreateVfx(rimTint, coreTint, shapeMode == 0 ? 0 : 1, speed, alpha * 0.45f, 1.8f, true);
            }
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", rimTint);
            mat.SetColor("_CoreColor", coreTint);
            mat.SetFloat("_Progress", 0f);
            mat.SetFloat("_ShapeMode", shapeMode);
            mat.SetFloat("_DistortStrength", strength);
            mat.SetFloat("_Speed", speed);
            mat.SetFloat("_Alpha", alpha);
            return mat;
        }

        public static Material CreateParticleMaterial(Texture2D tex, float hdrGain = 1.75f, bool additive = true)
        {
            Shader shader = Shader.Find("RedHood/StorybookParticleAdditive");
            if (shader == null)
            {
                var fallback = new Material(Shader.Find("Sprites/Default"));
                if (tex != null) fallback.mainTexture = tex;
                return fallback;
            }
            var mat = new Material(shader);
            if (tex != null) mat.SetTexture("_MainTex", tex);
            mat.SetColor("_TintColor", Color.white);
            mat.SetFloat("_HdrGain", hdrGain);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive
                ? UnityEngine.Rendering.BlendMode.One
                : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            return mat;
        }

        public static Material CreateSurface(Color baseColor, Texture2D map = null, Vector2? tiling = null)
        {
            Shader shader = Shader.Find("RedHood/StorybookToonSurface");
            if (shader == null)
            {
                Debug.LogError("Shader 'RedHood/StorybookToonSurface' missing.");
                return null;
            }
            var mat = new Material(shader);
            mat.enableInstancing = true;
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_ShadowTint", Palette.Shadow);
            if (map != null)
            {
                mat.SetTexture("_BaseMap", map);
                if (tiling.HasValue)
                {
                    mat.SetTextureScale("_BaseMap", tiling.Value);
                }
            }
            return mat;
        }
    }
}
