using BepInEx;
using BepInEx.Logging;
using EntityStates.Seeker;
using RoR2.UI;
using UnityEngine;

namespace HelldiversStratagemForSeeker
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(RiskOfOptionsCompat.GUID, BepInDependency.DependencyFlags.SoftDependency)]
    public class HelldiversStratagemForSeekerPlugin : BaseUnityPlugin
    {
        public const string PluginGUID = "sevenstack.HelldiversStratagemForSeeker";
        public const string PluginName = "HelldiversStratagemForSeeker";
        public const string PluginVersion = PluginVersionInfo.Version;

        internal static ManualLogSource Log;
        internal static PluginConfig Settings;

        private void Awake()
        {
            Log = Logger;
            Settings = new PluginConfig(Config);

            if (RiskOfOptionsCompat.Enabled)
            {
                RiskOfOptionsCompat.Register(Settings);
            }

            HUD.onHudTargetChangedGlobal += OnHudTargetChanged;
            Meditate.meditateOutcome += OnMeditateOutcome;
        }

        private void OnDestroy()
        {
            HUD.onHudTargetChangedGlobal -= OnHudTargetChanged;
            Meditate.meditateOutcome -= OnMeditateOutcome;
        }

        // Fires whenever any HUD changes the body it is showing, so each HUD gets exactly one controller.
        private static void OnHudTargetChanged(HUD hud)
        {
            if (hud && !hud.GetComponent<StratagemController>())
            {
                hud.gameObject.AddComponent<StratagemController>();
            }
        }

        // Raised by the game for every Seeker's Meditate; each HUD's controller keeps only its own target's.
        private static void OnMeditateOutcome(GameObject body, bool success)
        {
            foreach (HUD hud in HUD.readOnlyInstanceList)
            {
                StratagemController controller = hud ? hud.GetComponent<StratagemController>() : null;
                if (controller)
                {
                    controller.OnMeditateOutcome(body, success);
                }
            }
        }

        private void Update()
        {
            if (Settings.DebugLogging.Value && Settings.DumpKey.Value.IsDown())
            {
                Dump();
            }
        }

        // Logs what each HUD's controller knows about its target's Meditate.
        private static void Dump()
        {
            Log.LogInfo($"HelldiversStratagemForSeeker dump: {HUD.readOnlyInstanceList.Count} HUD(s)");
            foreach (HUD hud in HUD.readOnlyInstanceList)
            {
                StratagemController controller = hud ? hud.GetComponent<StratagemController>() : null;
                Log.LogInfo(controller ? controller.Describe() : $"HUD {(hud ? hud.name : "(destroyed)")}: no controller");
            }
        }
    }
}
