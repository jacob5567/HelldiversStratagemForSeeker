using System;
using System.Collections;
using System.Collections.Generic;
using ModTestRunner;

namespace HelldiversStratagemForSeeker.Tests
{
    // When the panel shows: only for a Seeker with Meditate, unless the mod is off or DebugAlwaysShow is on.
    internal static class PanelScenarios
    {
        public static IEnumerable<Scenario> All()
        {
            yield return Make("hidden_for_other_survivors", HiddenForOtherSurvivors);
            yield return Make("ready_as_seeker", ReadyAsSeeker);
            yield return Make("disabled_hides_panel", DisabledHidesPanel);
            yield return Make("debug_always_show_on_other_survivor", DebugAlwaysShowOnOtherSurvivor);
        }

        private static Scenario Make(string name, Func<Harness, IEnumerator> run)
        {
            return new Scenario(1, name, Stages.TitanicPlains, run);
        }

        private static IEnumerator HiddenForOtherSurvivors(Harness h)
        {
            h.LogMore();
            yield return h.TurnInto(GameNames.Commando);
            yield return h.ExpectHidden();
        }

        private static IEnumerator ReadyAsSeeker(Harness h)
        {
            h.LogMore();
            yield return h.BeSeekerWithMeditateReady();
            yield return h.Screenshot("ready");
        }

        private static IEnumerator DisabledHidesPanel(Harness h)
        {
            h.LogMore();
            yield return h.BeSeekerWithMeditateReady();
            h.SetConfig(HelldiversStratagemForSeekerPlugin.Settings.Enabled, false);
            yield return h.ExpectHidden();
        }

        private static IEnumerator DebugAlwaysShowOnOtherSurvivor(Harness h)
        {
            h.LogMore();
            yield return h.TurnInto(GameNames.Commando);
            h.SetConfig(HelldiversStratagemForSeekerPlugin.Settings.DebugAlwaysShow, true);
            yield return h.ExpectShown();
        }
    }
}
