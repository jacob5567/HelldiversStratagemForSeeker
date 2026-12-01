using System.Collections.Generic;
using System.IO;
using RoR2.UI;
using TMPro;
using UnityEngine;

namespace HelldiversStratagemForSeeker
{
    // Chakra Petch, the panel's font: an open-license stand-in for Helldivers 2's squared UI type (commonly matched to
    // FS Sinclair, which can't be shipped). Medium for the text, as light as the game's, and SemiBold for the badge's
    // number. Each is baked once on first use from the TTF embedded in the DLL. The game's text material thickens its
    // letters and casts a hard shadow, so the text is drawn flat with a faint soft shadow instead, as Helldivers 2's is.
    internal static class StratagemFont
    {
        private const string SemiBoldResource = "HelldiversStratagemForSeeker.fonts.ChakraPetch-SemiBold.ttf";
        private const string MediumResource = "HelldiversStratagemForSeeker.fonts.ChakraPetch-Medium.ttf";
        // The game's Bombardier font assets (tmpBombDropShadow and its variants). Languages the game draws in Noto Sans
        // (Russian, Chinese, Japanese, Korean, ...) don't use them, and Chakra Petch lacks their letters, so they keep theirs.
        private const string GameFontPrefix = "tmpBomb";

        private static readonly Dictionary<string, TMP_FontAsset> Baked = new Dictionary<string, TMP_FontAsset>();
        private static readonly Dictionary<(Material, TMP_FontAsset, bool), Material> RetargetedMaterials =
            new Dictionary<(Material, TMP_FontAsset, bool), Material>();
        // TMP's underlay, in its units (fractions of the glyphs' distance field): a faint shadow just down and right.
        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.45f);
        private const float ShadowOffset = 0.35f;
        private const float ShadowSoftness = 0.45f;

        // Puts a panel text in Chakra Petch, with the game font as a fallback for
        // glyphs Chakra Petch lacks; dark text on a light face (the badge) goes without the shadow. Returns false, leaving the
        // text as it is, in a Noto Sans language or if baking failed. Call after the text's Awake, which is where
        // HGTextMeshProUGUI applies the language's font.
        public static bool Apply(TMP_Text text, bool semiBold, bool shadow)
        {
            TMP_FontAsset gameFont = text.font;
            if (!gameFont) return false;
            TMP_FontAsset languageFont = HGTextMeshProUGUI.defaultLanguageFont;
            if (languageFont && !languageFont.name.StartsWith(GameFontPrefix)) return false;

            Material template = text.fontSharedMaterial ? text.fontSharedMaterial : gameFont.material;
            TMP_FontAsset font = Get(semiBold ? SemiBoldResource : MediumResource, template);
            if (!font) return false;

            if (font.fallbackFontAssetTable == null)
            {
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            }
            if (!font.fallbackFontAssetTable.Contains(gameFont))
            {
                font.fallbackFontAssetTable.Add(gameFont);
            }
            // Otherwise a language change would put the game's font back.
            if (text is HGTextMeshProUGUI languageText)
            {
                languageText.useLanguageDefaultFont = false;
            }
            text.font = font;
            // Setting the font resets the material to the font's own, so set ours after.
            text.fontSharedMaterial = Retarget(template, font, shadow);
            return true;
        }

        public static bool IsStratagemFont(TMP_Text text)
        {
            if (!text || !text.font) return false;
            foreach (TMP_FontAsset font in Baked.Values)
            {
                if (font && text.font == font) return true;
            }
            return false;
        }

        // The template is a game font's material, so the baked asset's own material uses the game's text shader.
        private static TMP_FontAsset Get(string resource, Material template)
        {
            if (Baked.TryGetValue(resource, out TMP_FontAsset font)) return font;
            byte[] bytes = ReadResource(resource);
            if (bytes == null)
            {
                HelldiversStratagemForSeekerPlugin.Log.LogError($"The font resource {resource} is missing from the DLL");
            }
            string name = resource.Substring(resource.LastIndexOf(".fonts.") + ".fonts.".Length).Replace(".ttf", "");
            font = bytes == null ? null : FontBaker.Bake(bytes, name, template);
            Baked[resource] = font;
            return font;
        }

        // A copy of the game text material that samples the font's atlas, drawn flat: no outline, glow or dilation, and
        // either a faint soft shadow or none.
        private static Material Retarget(Material source, TMP_FontAsset font, bool shadow)
        {
            if (RetargetedMaterials.TryGetValue((source, font, shadow), out Material material) && material) return material;
            material = FontBaker.RetargetMaterial(source, font);
            material.DisableKeyword(ShaderUtilities.Keyword_Outline);
            material.DisableKeyword(ShaderUtilities.Keyword_Glow);
            SetIfPresent(material, ShaderUtilities.ID_OutlineWidth, 0f);
            SetIfPresent(material, ShaderUtilities.ID_OutlineSoftness, 0f);
            SetIfPresent(material, ShaderUtilities.ID_FaceDilate, 0f);
            if (shadow)
            {
                material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                if (material.HasProperty(ShaderUtilities.ID_UnderlayColor))
                {
                    material.SetColor(ShaderUtilities.ID_UnderlayColor, ShadowColor);
                }
                SetIfPresent(material, ShaderUtilities.ID_UnderlayOffsetX, ShadowOffset);
                SetIfPresent(material, ShaderUtilities.ID_UnderlayOffsetY, -ShadowOffset);
                SetIfPresent(material, ShaderUtilities.ID_UnderlayDilate, 0f);
                SetIfPresent(material, ShaderUtilities.ID_UnderlaySoftness, ShadowSoftness);
            }
            else
            {
                material.DisableKeyword(ShaderUtilities.Keyword_Underlay);
                if (material.HasProperty(ShaderUtilities.ID_UnderlayColor))
                {
                    material.SetColor(ShaderUtilities.ID_UnderlayColor, Color.clear);
                }
            }
            RetargetedMaterials[(source, font, shadow)] = material;
            return material;
        }

        private static void SetIfPresent(Material material, int property, float value)
        {
            if (material.HasProperty(property))
            {
                material.SetFloat(property, value);
            }
        }

        private static byte[] ReadResource(string resource)
        {
            using (Stream stream = typeof(StratagemFont).Assembly.GetManifestResourceStream(resource))
            {
                if (stream == null) return null;
                using (MemoryStream bytes = new MemoryStream())
                {
                    stream.CopyTo(bytes);
                    return bytes.ToArray();
                }
            }
        }
    }
}
