using System;
using System.Collections;
using System.Collections.Generic;
using ModTestRunner;

namespace HelldiversStratagemForSeeker.Tests
{
    // The panel during and after Meditate. Key presses can't be sent, so correct keys are stood in for by setting the
    // step as Meditate.Update does, and a wrong key by calling the controller's handler for the game's event.
    internal static class MeditateScenarios
    {
        public static IEnumerable<Scenario> All()
        {
            foreach (Scenario scenario in Screenshots())
            {
                yield return scenario;
            }
            yield return Make("timeout_then_cooldown", TimeoutThenCooldown);
            yield return Make("vanilla_overlay_kept_when_setting_off", VanillaOverlayKept);
        }

        // The scenarios that screenshot each look of the row while meditating and after: also in the screenshots suite.
        public static IEnumerable<Scenario> Screenshots()
        {
            yield return Make("meditate_shows_sequence", MeditateShowsSequence);
            yield return Make("correct_keys_turn_yellow", CorrectKeysTurnYellow);
            yield return Make("missed_key_flashes_red", MissedKeyFlashesRed);
            yield return Make("success_then_cooldown", SuccessThenCooldown);
            yield return Make("cooldown_refills_tile", CooldownRefillsTile);
        }

        private static Scenario Make(string name, Func<Harness, IEnumerator> run)
        {
            return new Scenario(1, name, Stages.TitanicPlains, run);
        }

        private static IEnumerator MeditateShowsSequence(Harness h)
        {
            h.LogMore();
            yield return h.BeSeekerWithMeditateReady();
            yield return h.StartMeditate();
            yield return h.ExpectArrows(0);
            yield return h.ExpectVanillaOverlay(true);
            yield return h.Screenshot("meditating");
            yield return h.WaitForMeditateEnd();
        }

        private static IEnumerator CorrectKeysTurnYellow(Harness h)
        {
            h.LogMore();
            yield return h.BeSeekerWithMeditateReady();
            yield return h.StartMeditate();
            StratagemChecks.SetStep(2);
            yield return h.ExpectArrows(2);
            yield return h.Screenshot("step_2");
            yield return h.WaitForMeditateEnd();
        }

        private static IEnumerator MissedKeyFlashesRed(Harness h)
        {
            h.LogMore();
            yield return h.BeSeekerWithMeditateReady();
            yield return h.StartMeditate();
            StratagemChecks.SetStep(2);
            yield return h.ExpectArrows(2);
            StratagemChecks.Controller.OnMeditateOutcome(Harness.LocalBody.gameObject, false);
            yield return h.ExpectRed(2);
            yield return h.ExpectArrows(2, 2);
            yield return h.Screenshot("missed");
            yield return h.WaitForMeditateEnd();
        }

        private static IEnumerator SuccessThenCooldown(Harness h)
        {
            h.LogMore();
            yield return h.BeSeekerWithMeditateReady();
            yield return h.StartMeditate();
            StratagemChecks.SetStep(MeditationReader.SequenceLength);
            yield return h.ExpectAllYellow();
            yield return h.Screenshot("success");
            yield return h.WaitForMeditateEnd();
            yield return h.ExpectCooldown();
            yield return h.Screenshot("cooldown");
        }

        private static IEnumerator CooldownRefillsTile(Harness h)
        {
            h.LogMore();
            yield return h.BeSeekerWithMeditateReady();
            yield return h.StartMeditate();
            yield return h.WaitForMeditateEnd();
            yield return h.ExpectCooldown();
            yield return h.ExpectHalfRefilled();
            yield return h.Screenshot("cooldown_half");
        }

        private static IEnumerator TimeoutThenCooldown(Harness h)
        {
            h.LogMore();
            yield return h.BeSeekerWithMeditateReady();
            yield return h.StartMeditate();
            yield return h.WaitForMeditateEnd();
            yield return h.ExpectCooldown();
        }

        private static IEnumerator VanillaOverlayKept(Harness h)
        {
            h.LogMore();
            h.SetConfig(HelldiversStratagemForSeekerPlugin.Settings.HideVanillaOverlay, false);
            yield return h.BeSeekerWithMeditateReady();
            yield return h.StartMeditate();
            yield return h.ExpectVanillaOverlay(false);
            yield return h.WaitForMeditateEnd();
        }
    }
}
