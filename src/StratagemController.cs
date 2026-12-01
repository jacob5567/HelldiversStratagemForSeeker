using System.Collections.Generic;
using EntityStates.Seeker;
using RoR2;
using RoR2.UI;
using UnityEngine;

namespace HelldiversStratagemForSeeker
{
    // One per HUD. Shows the stratagem panel while the HUD's target is a Seeker with Meditate (a teammate's while
    // spectating, as the game's own Meditate overlay does), hides the game's overlay on this HUD while meditating, and
    // keeps the game's ally cards clear of the panel.
    internal sealed class StratagemController : MonoBehaviour
    {
        private const string SpringCanvasPath = "MainContainer/MainUIArea/SpringCanvas";
        // Under the money and lunar coin counters, or here if they can't be found.
        private const float GapBelowCounters = 10f;
        private static readonly Vector2 FallbackPosition = new Vector2(24f, -96f);
        private const float FadeDuration = 0.15f;
        // How long a missed key turns the next arrow red, and how long the all-yellow row lingers after a success.
        private const float MissFlashDuration = 0.25f;
        private const float SuccessHoldDuration = 0.6f;
        private const string MeditateTokenFallback = "MEDITATE";

        // DebugAlwaysShow's stand-in sequence, the one on the design canvas.
        private static readonly int[] SampleDirections =
            { MeditationReader.Up, MeditationReader.Right, MeditationReader.Down, MeditationReader.Down, MeditationReader.Left };
        private const int SampleStep = 2;
        private const float SampleTimeLeft = 0.6f;

        private HUD hud;
        private readonly MeditationReader reader = new MeditationReader();
        private StratagemPanel panel;
        private RectTransform panelParent;
        private readonly Vector3[] corners = new Vector3[4];
        private Vector2 loggedPosition = new Vector2(float.NaN, float.NaN);
        private bool visible;
        private float missFlashUntil = -1f;
        private float successUntil = -1f;
        private readonly int[] successDirections = new int[MeditationReader.SequenceLength];
        // The game's overlay instances on this HUD that the mod has turned invisible.
        private readonly List<CanvasGroup> hiddenOverlays = new List<CanvasGroup>();
        private AllyCardsClearance allyCards;

        // Read by the tests and the dump.
        public StratagemPanel Panel => panel;
        public MeditationReader Reader => reader;
        public bool Visible => visible;
        public int HiddenOverlayCount => hiddenOverlays.Count;
        public AllyCardsClearance AllyCards => allyCards;

        private void Awake()
        {
            hud = GetComponent<HUD>();
            allyCards = new AllyCardsClearance(hud);
        }

        // Meditate.meditateOutcome, forwarded by the plugin. It fires with false for each wrong key, and also when the
        // meditation fails or is cancelled; only a wrong key comes while the state is still taking input.
        public void OnMeditateOutcome(GameObject bodyObject, bool success)
        {
            if (success || !bodyObject || bodyObject != hud.targetBodyObject) return;
            if (reader.Meditating && reader.TakingInput)
            {
                missFlashUntil = Time.unscaledTime + MissFlashDuration;
            }
        }

        private void Update()
        {
            PluginConfig settings = HelldiversStratagemForSeekerPlugin.Settings;
            // While dead and spectating, this is a teammate's body.
            GameObject body = hud.targetBodyObject;
            reader.Read(body);

            bool sample = !reader.HasMeditate && settings.DebugAlwaysShow.Value;
            bool show = settings.Enabled.Value && body && (reader.HasMeditate || sample);
            if (show != visible)
            {
                visible = show;
                if (settings.DebugLogging.Value)
                {
                    HelldiversStratagemForSeekerPlugin.Log.LogInfo($"Panel {(show ? "shown" : "hidden")}: {reader.Describe()}");
                }
            }

            UpdateVanillaOverlay(settings.HideVanillaOverlay.Value && visible ? reader.State : null);

            if (!visible)
            {
                allyCards.Update(null);
                if (panel)
                {
                    panel.FadeTowards(false, Time.unscaledDeltaTime / FadeDuration);
                }
                return;
            }

            if (!panel)
            {
                CreatePanel();
            }
            panel.FadeTowards(true, Time.unscaledDeltaTime / FadeDuration);
            panel.SetHeader(settings.HeaderText.Value);
            panel.Place(CountersCorner() + new Vector2(settings.OffsetX.Value, -settings.OffsetY.Value),
                Mathf.Clamp(settings.Scale.Value, PluginConfig.MinScale, PluginConfig.MaxScale));
            allyCards.Update((RectTransform)panel.transform);

            if (sample)
            {
                panel.SetSkill(null, MeditateTokenFallback);
                panel.SetGates(3);
                panel.ShowArrows(SampleDirections, SampleStep, false, false, SampleTimeLeft, settings.ShowTimerBar.Value);
                return;
            }

            panel.SetSkill(reader.Icon, Language.GetString(reader.NameToken).ToUpperInvariant());
            panel.SetGates(reader.Gates);
            float now = Time.unscaledTime;
            if (reader.Meditating && reader.Succeeded && successUntil < now)
            {
                successUntil = now + SuccessHoldDuration;
                System.Array.Copy(reader.Directions, successDirections, successDirections.Length);
            }

            if (now < successUntil)
            {
                panel.ShowArrows(successDirections, MeditationReader.SequenceLength, true, false, 0f, false);
            }
            else if (reader.Meditating)
            {
                panel.ShowArrows(reader.Directions, reader.Step, false, now < missFlashUntil, reader.TimeLeft,
                    settings.ShowTimerBar.Value);
            }
            else if (reader.Ready)
            {
                panel.ShowStatus("Ready", false, 1f);
            }
            else
            {
                panel.ShowStatus("Cooldown " + FormatSeconds(reader.CooldownSeconds), true, reader.Recharged);
            }
        }

        // Rounded up, as a countdown, in Helldivers 2's form: T-00:12, then T-00:11.
        private static string FormatSeconds(float seconds)
        {
            int whole = Mathf.CeilToInt(seconds);
            return $"T-{whole / 60:00}:{whole % 60:00}";
        }

        private void CreatePanel()
        {
            Transform springCanvas = hud.transform.Find(SpringCanvasPath);
            panelParent = (RectTransform)(springCanvas ? springCanvas : hud.mainContainer.transform);
            panel = StratagemPanel.Create(hud, panelParent);
        }

        // The bottom-left corner of the money and lunar coin counters, from the parent's top-left. Measured each frame
        // (four corners of two rects), since other HUD mods such as SevenUI and RiskUI lay the counters out, and the
        // lunar coins show or hide, after the panel is made.
        private Vector2 CountersCorner()
        {
            float left = float.MaxValue;
            float bottom = float.MaxValue;
            AddCounter(hud.moneyText, ref left, ref bottom);
            AddCounter(hud.lunarCoinText, ref left, ref bottom);
            if (left == float.MaxValue) return FallbackPosition;

            Rect parentRect = panelParent.rect;
            Vector2 corner = new Vector2(left - parentRect.xMin, bottom - parentRect.yMax - GapBelowCounters);
            if (corner != loggedPosition && HelldiversStratagemForSeekerPlugin.Settings.DebugLogging.Value)
            {
                loggedPosition = corner;
                HelldiversStratagemForSeekerPlugin.Log.LogInfo($"Panel placed at {corner} under the counters (parent {panelParent.name} {parentRect})");
            }
            return corner;
        }

        private void AddCounter(Component counter, ref float left, ref float bottom)
        {
            if (!counter || !counter.gameObject.activeInHierarchy) return;
            ((RectTransform)counter.transform).GetWorldCorners(corners);
            foreach (Vector3 world in corners)
            {
                Vector3 local = panelParent.InverseTransformPoint(world);
                left = Mathf.Min(left, local.x);
                bottom = Mathf.Min(bottom, local.y);
            }
        }

        // Turns the game's Meditate overlay on this HUD invisible while meditating, and gives back what it hid once
        // meditation ends or the setting goes off. The instances are destroyed with the state, so most restores are of
        // objects already gone.
        private void UpdateVanillaOverlay(Meditate state)
        {
            OverlayControllerInstances(state, out IReadOnlyList<GameObject> instances, out float gameAlpha);
            for (int i = hiddenOverlays.Count - 1; i >= 0; i--)
            {
                CanvasGroup group = hiddenOverlays[i];
                if (!group || instances == null || !Contains(instances, group.gameObject))
                {
                    if (group)
                    {
                        group.alpha = gameAlpha;
                    }
                    hiddenOverlays.RemoveAt(i);
                }
            }
            if (instances == null) return;

            foreach (GameObject instance in instances)
            {
                if (!instance || !instance.transform.IsChildOf(hud.transform)) continue;
                CanvasGroup group = instance.GetComponent<CanvasGroup>();
                if (!group)
                {
                    group = instance.AddComponent<CanvasGroup>();
                }
                group.alpha = 0f;
                if (!hiddenOverlays.Contains(group))
                {
                    hiddenOverlays.Add(group);
                }
            }
        }

        private static void OverlayControllerInstances(Meditate state, out IReadOnlyList<GameObject> instances, out float alpha)
        {
            RoR2.HudOverlay.OverlayController overlay = state?.overlayController;
            instances = overlay?.instancesList;
            alpha = overlay != null ? overlay.alpha : 1f;
        }

        private static bool Contains(IReadOnlyList<GameObject> instances, GameObject instance)
        {
            for (int i = 0; i < instances.Count; i++)
            {
                if (instances[i] == instance) return true;
            }
            return false;
        }

        public string Describe()
        {
            return $"HUD {hud.name}: visible={visible} hiddenOverlays={hiddenOverlays.Count} allyCardsPushed={allyCards.Pushed:0.0} {reader.Describe()}";
        }

        private void OnDestroy()
        {
            // The panel is a child of the HUD and goes with it; the game's overlays are given back their alpha, and the ally
            // cards their place.
            UpdateVanillaOverlay(null);
            allyCards?.Update(null);
        }
    }
}
