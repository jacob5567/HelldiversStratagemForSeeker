using System.Collections;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using EntityStates.Seeker;
using ModTestRunner;
using RoR2;
using RoR2.ExpansionManagement;
using RoR2.UI;
using UnityEngine;

namespace HelldiversStratagemForSeeker.Tests
{
    // Harness steps and checks for the stratagem panel. Test code may change the run (it is the host, and the runner
    // puts the player back); the mod itself never does.
    internal static class StratagemChecks
    {
        private const float NewBodyTimeout = 15f;
        // Meditate's 5 s limit, its wrap-up, and some slack.
        private const float MeditateEndTimeout = 9f;
        private const float AngleTolerance = 1f;
        private const float ColorTolerance = 0.02f;
        // The panel fades in over 0.15 s.
        private const float ShownAlpha = 0.99f;
        // Meditate spawns its lotus 0.4 s in, and a success before then throws in the game's own Update (it reads the
        // lotus). No player enters five keys that fast, so the scenarios wait as long first.
        private const float LotusSeconds = 0.5f;
        // Meditate's cooldown is under 20 s, so half of it comes well within this.
        private const float HalfRechargeTimeout = 30f;
        private const float HalfRecharged = 0.5f;
        private const float FillTolerance = 0.05f;
        // In the ally cluster's units: the layout rounds, and the clearance leaves pushes under half a unit alone.
        private const float LayoutTolerance = 1f;

        private static readonly float[] ExpectedAngles = { 0f, 180f, 270f, 90f };

        public static StratagemController Controller
        {
            get
            {
                HUD hud = HUD.readOnlyInstanceList.FirstOrDefault();
                return hud ? hud.GetComponent<StratagemController>() : null;
            }
        }

        private static StratagemPanel Panel => Controller ? Controller.Panel : null;

        // So failures come with the mod's own logs; the runner puts config back after each scenario.
        public static void LogMore(this Harness h)
        {
            h.SetConfig(HelldiversStratagemForSeekerPlugin.Settings.DebugLogging, true);
        }

        // Turns the player into the body, and back at cleanup. Skips when the player lacks the expansion it needs.
        public static IEnumerator TurnInto(this Harness h, string bodyName)
        {
            GameObject prefab = BodyCatalog.FindBodyPrefab(bodyName);
            if (!prefab) throw h.Skip($"no body called {bodyName}");
            CharacterMaster master = Harness.LocalBody.master;
            ExpansionRequirementComponent expansion = prefab.GetComponent<ExpansionRequirementComponent>();
            if (expansion && !expansion.PlayerCanUseBody(master.playerCharacterMasterController))
            {
                throw h.Skip($"{bodyName} needs an expansion the player doesn't have");
            }

            BodyIndex index = BodyCatalog.FindBodyIndex(bodyName);
            if (Harness.LocalBody.bodyIndex == index) yield break;
            string original = master.bodyPrefab.name;
            h.OnCleanup(() => h.Cmd($"{GameNames.SpawnAs} {original}"));
            h.Cmd($"{GameNames.SpawnAs} {bodyName}");
            yield return h.Until(() => Harness.LocalBody && Harness.LocalBody.bodyIndex == index, $"the player as {bodyName}",
                NewBodyTimeout);
        }

        public static IEnumerator BeSeekerWithMeditateReady(this Harness h)
        {
            yield return h.TurnInto(GameNames.Seeker);
            SeekerController seeker = Harness.LocalBody.GetComponent<SeekerController>();
            GenericSkill special = Harness.LocalBody.skillLocator.special;
            if (!seeker || special.skillDef != seeker.meditateSkillDef)
            {
                throw h.Skip("the player's Seeker doesn't have Meditate as their Special");
            }
            special.Reset();
            yield return h.ExpectStatus(Texts.Ready);
        }

        // Starts Meditate the way the game does when the key is pressed.
        public static IEnumerator StartMeditate(this Harness h)
        {
            GenericSkill special = Harness.LocalBody.skillLocator.special;
            if (!special.ExecuteIfReady()) throw h.Fail($"Meditate didn't start {h.Diagnosis()}");
            yield return h.Until(() => WeaponState() is Meditate && Controller.Reader.Meditating,
                () => $"the panel to see Meditate {h.Diagnosis()}");
            yield return h.Wait(LotusSeconds);
        }

        // The arrow at `index` turned red; the panel draws in its next Update, so this waits for it.
        public static IEnumerator ExpectRed(this Harness h, int index)
        {
            yield return h.Until(() => Close(Panel.ArrowColor(index), StratagemPanel.Red),
                () => $"arrow {index + 1} red after a miss ({Panel.ArrowColor(index)}) {h.Diagnosis()}");
        }

        // Stands in for correct keys: what Meditate.Update does on one (the setter sends the step to clients).
        public static void SetStep(int step)
        {
            Harness.LocalBody.GetComponent<SeekerController>().meditationInputStep = (sbyte)step;
        }

        public static IEnumerator WaitForMeditateEnd(this Harness h)
        {
            yield return h.Until(() => !(WeaponState() is Meditate), () => $"Meditate to end {h.Diagnosis()}",
                MeditateEndTimeout);
        }

        private static EntityStates.EntityState WeaponState()
        {
            CharacterBody body = Harness.LocalBody;
            EntityStateMachine weapon = body ? EntityStateMachine.FindByCustomName(body.gameObject, "Weapon") : null;
            return weapon ? weapon.state : null;
        }

        public static IEnumerator ExpectShown(this Harness h)
        {
            yield return h.Until(() => Controller.Visible && Panel && Panel.Alpha >= ShownAlpha,
                () => $"the panel shown {h.Diagnosis()}");
            if (Panel.Header != Texts.Header) throw h.Fail($"header \"{Panel.Header}\" {h.Diagnosis()}");
            // The runs are in English, which the game draws in its own font, so every text should be in Chakra Petch.
            if (!Panel.InStratagemFont) throw h.Fail($"the panel's text in Chakra Petch {h.Diagnosis()}");
            if (!Panel.ShowsMeditateTile) throw h.Fail($"the Meditate stratagem tile {h.Diagnosis()}");
        }

        public static IEnumerator ExpectHidden(this Harness h)
        {
            yield return h.Until(() => !Controller.Visible && (!Panel || Panel.Alpha <= 0f),
                () => $"the panel hidden {h.Diagnosis()}");
        }

        public static IEnumerator ExpectStatus(this Harness h, string status)
        {
            yield return h.ExpectShown();
            yield return h.Until(() => Panel.Status == status, () => $"status \"{status}\", shown \"{Panel.Status}\" {h.Diagnosis()}");
            if (Panel.Name != Texts.MeditateName) throw h.Fail($"name \"{Panel.Name}\" {h.Diagnosis()}");
        }

        // Waits until Meditate is half recharged, then checks the tile is grey with its colour filled in from the top
        // as far as the recharge has come.
        public static IEnumerator ExpectHalfRefilled(this Harness h)
        {
            MeditationReader reader = Controller.Reader;
            yield return h.Until(() => reader.Recharged >= HalfRecharged || reader.Ready,
                () => $"Meditate half recharged, at {reader.Recharged:0.00} {h.Diagnosis()}", HalfRechargeTimeout);
            if (reader.Ready) throw h.Fail($"Meditate ready before the refill could be checked {h.Diagnosis()}");
            if (!Panel.TileGreyShown) throw h.Fail($"the grey tile under the refill {h.Diagnosis()}");
            if (Mathf.Abs(Panel.TileFill - reader.Recharged) > FillTolerance)
            {
                throw h.Fail($"the tile filled to {reader.Recharged:0.00}, shown {Panel.TileFill:0.00} {h.Diagnosis()}");
            }
        }

        // SevenUI's FlatPanels setting, or null without SevenUI. Read through BepInEx, so the tests don't need SevenUI.
        public static ConfigEntry<bool> SevenUIFlatPanels
        {
            get
            {
                if (!Chainloader.PluginInfos.TryGetValue(GameNames.SevenUIGuid, out PluginInfo info) || !info.Instance) return null;
                info.Instance.Config.TryGetEntry(GameNames.SevenUIPanelsSection, GameNames.SevenUIFlatPanels,
                    out ConfigEntry<bool> entry);
                return entry;
            }
        }

        // The game's first ally card showing, or null.
        private static RectTransform FirstAllyCard()
        {
            RectTransform container = Controller ? Controller.AllyCards.Container : null;
            if (!container) return null;
            AllyCardController card = container.GetComponentsInChildren<AllyCardController>()
                .Where(c => c.isActiveAndEnabled)
                .OrderByDescending(c => c.transform.position.y)
                .FirstOrDefault();
            return card ? (RectTransform)card.transform : null;
        }

        // The top of the cards' container, in the ally cluster's space.
        public static float AllyCardsTop()
        {
            RectTransform container = Controller.AllyCards.Container;
            Vector3[] corners = new Vector3[4];
            container.GetWorldCorners(corners);
            return container.parent.InverseTransformPoint(corners[1]).y;
        }

        public static IEnumerator ExpectAllyCard(this Harness h)
        {
            yield return h.Until(() => FirstAllyCard(), () => $"the drone's ally card {h.Diagnosis()}");
        }

        // The first ally card starts below the panel, and the mod moved the cards to get it there (nothing else had).
        public static IEnumerator ExpectAllyCardMovedBelowPanel(this Harness h)
        {
            yield return h.ExpectShown();
            RectTransform container = Controller.AllyCards.Container;
            Vector3[] corners = new Vector3[4];
            float PanelBottom()
            {
                ((RectTransform)Panel.transform).GetWorldCorners(corners);
                return container.parent.InverseTransformPoint(corners[0]).y;
            }
            float CardTop()
            {
                RectTransform card = FirstAllyCard();
                if (!card) return float.MaxValue;
                card.GetWorldCorners(corners);
                return container.parent.InverseTransformPoint(corners[1]).y;
            }
            yield return h.Until(() => Controller.AllyCards.Pushed > 0f && CardTop() <= PanelBottom() + LayoutTolerance,
                () => $"the ally card's top ({CardTop():0.0}) moved below the panel's bottom ({PanelBottom():0.0}), pushed " +
                      $"{Controller.AllyCards.Pushed:0.0} {h.Diagnosis()}");
        }

        // The cards' container is back where it was before the panel showed.
        public static IEnumerator ExpectAllyCardsTopAt(this Harness h, float top)
        {
            yield return h.Until(() => Mathf.Abs(AllyCardsTop() - top) <= LayoutTolerance,
                () => $"the ally cards' top back at {top:0.0}, at {AllyCardsTop():0.0}, pushed {Controller.AllyCards.Pushed:0.0} " +
                      $"{h.Diagnosis()}");
        }

        // The top of the ally cards' container sits below the panel's bottom, in the ally cluster's space.
        public static IEnumerator ExpectAllyCardsBelowPanel(this Harness h)
        {
            yield return h.ExpectShown();
            RectTransform container = Controller.AllyCards.Container;
            if (!container) throw h.Fail($"the game's ally card container {h.Diagnosis()}");
            Vector3[] corners = new Vector3[4];
            float PanelBottom()
            {
                ((RectTransform)Panel.transform).GetWorldCorners(corners);
                return container.parent.InverseTransformPoint(corners[0]).y;
            }
            float CardsTop()
            {
                container.GetWorldCorners(corners);
                return container.parent.InverseTransformPoint(corners[1]).y;
            }
            yield return h.Until(() => CardsTop() <= PanelBottom() + LayoutTolerance,
                () => $"the ally cards' top ({CardsTop():0.0}) below the panel's bottom ({PanelBottom():0.0}), pushed " +
                      $"{Controller.AllyCards.Pushed:0.0} {h.Diagnosis()}");
        }

        public static IEnumerator ExpectAllyCardsBack(this Harness h)
        {
            yield return h.Until(() => Controller.AllyCards.Pushed == 0f,
                () => $"the ally cards back in place, still pushed {Controller.AllyCards.Pushed:0.0} {h.Diagnosis()}");
        }

        public static IEnumerator ExpectCooldown(this Harness h)
        {
            yield return h.Until(() => Panel.Status != null && Panel.Status.StartsWith(Texts.CooldownPrefix),
                () => $"a cooldown, shown \"{Panel.Status}\" {h.Diagnosis()}");
        }

        // The arrows point the sequence's way, the first `step` are yellow and the rest not, and red only at `redAt`.
        public static IEnumerator ExpectArrows(this Harness h, int step, int redAt = -1)
        {
            yield return h.Until(() => Panel.ArrowsShown && Controller.Reader.Step == step,
                () => $"arrows at step {step} {h.Diagnosis()}");
            int[] directions = Controller.Reader.Directions;
            for (int i = 0; i < directions.Length; i++)
            {
                float angle = Panel.ArrowAngle(i);
                if (Mathf.Abs(Mathf.DeltaAngle(angle, ExpectedAngles[directions[i]])) > AngleTolerance)
                {
                    throw h.Fail($"arrow {i + 1} turned {angle} for direction {directions[i]} {h.Diagnosis()}");
                }
                Color color = Panel.ArrowColor(i);
                bool yellow = Close(color, StratagemPanel.Yellow);
                bool red = Close(color, StratagemPanel.Red);
                if (i < step && !yellow) throw h.Fail($"arrow {i + 1} not yellow at step {step} ({color}) {h.Diagnosis()}");
                if (i >= step && yellow) throw h.Fail($"arrow {i + 1} yellow at step {step} {h.Diagnosis()}");
                if (i == redAt && !red) throw h.Fail($"arrow {i + 1} not red after a miss ({color}) {h.Diagnosis()}");
                if (i != redAt && red) throw h.Fail($"arrow {i + 1} red {h.Diagnosis()}");
            }
        }

        public static IEnumerator ExpectAllYellow(this Harness h)
        {
            yield return h.Until(() => Panel.ArrowsShown && Enumerable.Range(0, MeditationReader.SequenceLength)
                    .All(i => Close(Panel.ArrowColor(i), StratagemPanel.Yellow)),
                () => $"all arrows yellow {h.Diagnosis()}");
        }

        // The game's overlay on this HUD: invisible (alpha 0) when hidden, otherwise left as the game drew it.
        public static IEnumerator ExpectVanillaOverlay(this Harness h, bool hidden)
        {
            yield return h.Until(() =>
                {
                    Meditate state = WeaponState() as Meditate;
                    var instances = state?.overlayController?.instancesList;
                    if (instances == null || instances.Count == 0) return false;
                    foreach (GameObject instance in instances)
                    {
                        CanvasGroup group = instance ? instance.GetComponent<CanvasGroup>() : null;
                        float alpha = group ? group.alpha : 1f;
                        if (hidden ? alpha > 0f : alpha <= 0f) return false;
                    }
                    return hidden ? Controller.HiddenOverlayCount > 0 : Controller.HiddenOverlayCount == 0;
                },
                () => $"the game's Meditate overlay {(hidden ? "hidden" : "shown")} {h.Diagnosis()}");
        }

        private static bool Close(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < ColorTolerance && Mathf.Abs(a.g - b.g) < ColorTolerance &&
                   Mathf.Abs(a.b - b.b) < ColorTolerance;
        }
    }
}
