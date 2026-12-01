using System.IO;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using RiskOfOptions;
using RiskOfOptions.OptionConfigs;
using RiskOfOptions.Options;
using UnityEngine;

namespace HelldiversStratagemForSeeker
{
    // Every RiskOfOptions type is touched only inside NoInlining methods, so the mod loads fine without it.
    internal static class RiskOfOptionsCompat
    {
        public const string GUID = "com.rune580.riskofoptions";
        private const string IconResource = "HelldiversStratagemForSeeker.icon.png";

        public static bool Enabled => Chainloader.PluginInfos.ContainsKey(GUID);

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        public static void Register(PluginConfig settings)
        {
            ModSettingsManager.SetModDescription(
                "Shows Seeker's Meditate input as a Helldivers 2 style stratagem panel in the top left of the HUD.");
            Sprite icon = LoadIcon();
            if (icon)
            {
                ModSettingsManager.SetModIcon(icon);
            }

            ModSettingsManager.AddOption(new CheckBoxOption(settings.Enabled));
            ModSettingsManager.AddOption(new StringInputFieldOption(settings.HeaderText));
            ModSettingsManager.AddOption(new StepSliderOption(settings.OffsetX,
                new StepSliderConfig { min = -PluginConfig.MaxOffset, max = PluginConfig.MaxOffset, increment = 2f, FormatString = "{0:0}px" }));
            ModSettingsManager.AddOption(new StepSliderOption(settings.OffsetY,
                new StepSliderConfig { min = -PluginConfig.MaxOffset, max = PluginConfig.MaxOffset, increment = 2f, FormatString = "{0:0}px" }));
            ModSettingsManager.AddOption(new StepSliderOption(settings.Scale,
                new StepSliderConfig { min = PluginConfig.MinScale, max = PluginConfig.MaxScale, increment = 0.05f, FormatString = "{0:0.00}x" }));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.ShowTimerBar));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.HideVanillaOverlay));

            // The options menu groups these under a "Debug" header, named after their config section.
            ModSettingsManager.AddOption(new CheckBoxOption(settings.DebugLogging));
            ModSettingsManager.AddOption(new CheckBoxOption(settings.DebugAlwaysShow));
            ModSettingsManager.AddOption(new KeyBindOption(settings.DumpKey));
        }

        // The Thunderstore icon, embedded in the DLL by the csproj.
        private static Sprite LoadIcon()
        {
            using (Stream stream = typeof(RiskOfOptionsCompat).Assembly.GetManifestResourceStream(IconResource))
            {
                if (stream == null) return null;
                using (MemoryStream bytes = new MemoryStream())
                {
                    stream.CopyTo(bytes);
                    Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!texture.LoadImage(bytes.ToArray())) return null;
                    return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                }
            }
        }
    }
}
