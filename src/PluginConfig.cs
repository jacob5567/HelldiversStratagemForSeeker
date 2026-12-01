using BepInEx.Configuration;
using UnityEngine;

namespace HelldiversStratagemForSeeker
{
    // All config entries, bound from the plugin's config file.
    internal sealed class PluginConfig
    {
        public const float MinScale = 0.5f;
        public const float MaxScale = 2f;
        public const float MaxOffset = 600f;

        public readonly ConfigEntry<bool> Enabled;
        public readonly ConfigEntry<string> HeaderText;
        public readonly ConfigEntry<float> OffsetX;
        public readonly ConfigEntry<float> OffsetY;
        public readonly ConfigEntry<float> Scale;
        public readonly ConfigEntry<bool> ShowTimerBar;
        public readonly ConfigEntry<bool> HideVanillaOverlay;

        public readonly ConfigEntry<bool> DebugLogging;
        public readonly ConfigEntry<bool> DebugAlwaysShow;
        public readonly ConfigEntry<KeyboardShortcut> DumpKey;

        public PluginConfig(ConfigFile config)
        {
            Enabled = config.Bind("Panel", "Enabled", true,
                "Show the stratagem panel while playing Seeker with Meditate.");
            HeaderText = config.Bind("Panel", "HeaderText", "STRATAGEMS",
                "The label on the panel's header tab.");
            OffsetX = config.Bind("Panel", "OffsetX", 0f,
                new ConfigDescription("Moves the panel right of its place under the money counter, in HUD pixels (negative moves it left).",
                    new AcceptableValueRange<float>(-MaxOffset, MaxOffset)));
            OffsetY = config.Bind("Panel", "OffsetY", 0f,
                new ConfigDescription("Moves the panel down from its place under the money counter, in HUD pixels (negative moves it up).",
                    new AcceptableValueRange<float>(-MaxOffset, MaxOffset)));
            Scale = config.Bind("Panel", "Scale", 1f,
                new ConfigDescription("The panel's size, as a multiple of its normal size.",
                    new AcceptableValueRange<float>(MinScale, MaxScale)));
            ShowTimerBar = config.Bind("Panel", "ShowTimerBar", true,
                "While meditating, show a bar along the bottom of the row that drains over Meditate's time limit.");

            HideVanillaOverlay = config.Bind("Vanilla", "HideVanillaOverlay", true,
                "While meditating, hide the game's own arrows and timer around the crosshair.");

            // Risk Of Options uses the section name as the menu header, so keep it exactly "Debug".
            DebugLogging = config.Bind("Debug", "DebugLogging", false,
                "Log extra detail, and enable the dump key.");
            DebugAlwaysShow = config.Bind("Debug", "DebugAlwaysShow", false,
                "Show the panel on any survivor, with a sample sequence, for checking its layout.");
            DumpKey = config.Bind("Debug", "DumpKey", new KeyboardShortcut(KeyCode.F8),
                "With DebugLogging on, press to log everything the mod knows about the HUD's Meditate state.");
        }
    }
}
