using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx.Configuration;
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
            yield return Make("ally_cards_clear_panel", AllyCardsClearPanel);
            yield return Make("ally_card_moved_below_panel", AllyCardMovedBelowPanel);
        }

        // The scenarios that screenshot the panel: also in the screenshots suite.
        public static IEnumerable<Scenario> Screenshots()
        {
            yield return Make("ready_as_seeker", ReadyAsSeeker);
            yield return Make("ally_card_moved_below_panel", AllyCardMovedBelowPanel);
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

        // The game's ally cards start 15% down the screen, behind the panel, unless something (SevenUI's tight margins, in
        // the profile's settings) has moved them; either way a drone's card must start below it, and go back when the
        // panel hides.
        private static IEnumerator AllyCardsClearPanel(Harness h)
        {
            h.LogMore();
            yield return Allies.SummonGunnerDrone(h);
            yield return h.ExpectAllyCard();
            yield return h.BeSeekerWithMeditateReady();
            yield return h.ExpectAllyCardsBelowPanel();
            yield return h.TurnInto(GameNames.Commando);
            yield return h.ExpectHidden();
            yield return h.ExpectAllyCardsBack();
        }

        // With the game's layout (no SevenUI, or its flat panels off), a drone's card starts behind the panel, so the mod
        // must move it below, and put it back after.
        private static IEnumerator AllyCardMovedBelowPanel(Harness h)
        {
            h.LogMore();
            ConfigEntry<bool> flatPanels = StratagemChecks.SevenUIFlatPanels;
            if (flatPanels != null)
            {
                h.SetConfig(flatPanels, false);
            }
            yield return h.TurnInto(GameNames.Commando);
            yield return h.ExpectHidden();
            yield return Allies.SummonGunnerDrone(h);
            yield return h.ExpectAllyCard();
            float before = StratagemChecks.AllyCardsTop();
            yield return h.BeSeekerWithMeditateReady();
            yield return h.ExpectAllyCardMovedBelowPanel();
            yield return h.Screenshot("ally_card");
            yield return h.TurnInto(GameNames.Commando);
            yield return h.ExpectHidden();
            yield return h.ExpectAllyCardsTopAt(before);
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
