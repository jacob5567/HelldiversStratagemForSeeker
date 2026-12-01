using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using ModTestRunner;
using UnityEngine;

namespace HelldiversStratagemForSeeker.Tests
{
    // The HelldiversStratagemForSeeker scenarios, and what the runner needs to know about the mod: the settings they
    // assume, when a stage is ready, and what the mod saw at a failure.
    internal sealed class HelldiversStratagemForSeekerTests : ModTests
    {
        private const int SettleFrames = 1;

        // Each setting and the value the scenarios need it at: the mod on, its look at the defaults.
        private static readonly (Func<PluginConfig, ConfigEntryBase> Entry, object Value)[] Needed =
        {
            (settings => settings.Enabled, true),
            (settings => settings.HeaderText, Texts.Header),
            (settings => settings.OffsetX, 0f),
            (settings => settings.OffsetY, 0f),
            (settings => settings.Scale, 1f),
            (settings => settings.ShowTimerBar, true),
            (settings => settings.HideVanillaOverlay, true),
            (settings => settings.DebugAlwaysShow, false),
        };

        // The user's values, from the run's first scenario until Finish puts them back.
        private object[] saved;
        private int appliedFrame;

        public override string Name => HelldiversStratagemForSeekerPlugin.PluginName;

        public override IEnumerable<Suite> Suites()
        {
            yield return new Suite("panel", PanelScenarios.All());
            yield return new Suite("meditate", MeditateScenarios.All());
            // Every look of the panel, to compare with Helldivers 2 (tools/compare_screenshots.py). They check too,
            // so they also run in a plain mod_test.
            yield return new Suite("screenshots", PanelScenarios.Screenshots().Concat(MeditateScenarios.Screenshots()));
        }

        // Sets the settings the scenarios assume, once, before the run's first scenario. Returns null always: a setting
        // never skips a scenario.
        public override string Precondition(Scenario scenario)
        {
            if (saved != null) return null;

            saved = new object[Needed.Length];
            bool changed = false;
            for (int i = 0; i < Needed.Length; i++)
            {
                ConfigEntryBase entry = Needed[i].Entry(HelldiversStratagemForSeekerPlugin.Settings);
                saved[i] = entry.BoxedValue;
                // Assigning fires SettingChanged, so only touch what differs.
                if (!Equals(entry.BoxedValue, Needed[i].Value))
                {
                    entry.BoxedValue = Needed[i].Value;
                    changed = true;
                }
            }
            if (changed)
            {
                appliedFrame = Time.frameCount;
            }
            return null;
        }

        // The controller attaches when the HUD first gets a body, a little after the stage loads.
        public override bool Ready()
        {
            return StratagemChecks.Controller && Time.frameCount > appliedFrame + SettleFrames;
        }

        public override IEnumerator Finish(Harness h)
        {
            if (saved != null)
            {
                for (int i = 0; i < Needed.Length; i++)
                {
                    ConfigEntryBase entry = Needed[i].Entry(HelldiversStratagemForSeekerPlugin.Settings);
                    if (!Equals(entry.BoxedValue, saved[i]))
                    {
                        entry.BoxedValue = saved[i];
                    }
                }
                saved = null;
            }
            yield break;
        }

        // The mod's dump-key line for the HUD.
        public override string Diagnose()
        {
            StratagemController controller = StratagemChecks.Controller;
            return controller ? controller.Describe() : null;
        }
    }
}
