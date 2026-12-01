using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HelldiversStratagemForSeeker
{
    // The stratagem panel's objects, built in code to match the design canvas: a header tab ("STRATAGEMS") over one row
    // with Meditate's icon (and a Tranquility badge), its name, and either the five arrows with a timer bar or a
    // Ready/Cooldown line. Sizes are the canvas's at 1x times 1.5, as the HUD is laid out at 1920x1080.
    internal sealed class StratagemPanel : MonoBehaviour
    {
        private const float Width = 360f;
        private const float HeaderHeight = 30f;
        private const float HeaderPadLeft = 9f;
        private const float HeaderPadRight = 15f;
        private const float HeaderIconSize = 21f;
        private const float HeaderGap = 9f;
        private const float HeaderFontSize = 21f;
        private const float HeaderToRow = 4f;
        private const float RowHeight = 81f;
        private const float RowPad = 12f;
        private const float IconSize = 57f;
        private const float IconBorder = 3f;
        private const float IconInset = 7f;
        private const float BadgeSize = 22f;
        private const float BadgeOverhang = 10f;
        private const float BadgeFontSize = 18f;
        private const float TextLeft = RowPad + IconSize + 15f;
        private const float NameFontSize = 24f;
        private const float LineTop = 40f;
        private const float ArrowSize = 22f;
        private const float ArrowGap = 4f;
        private const float StatusFontSize = 22f;
        private const float BarTop = 67f;
        private const float BarHeight = 4f;

        public static readonly Color Yellow = new Color32(0xff, 0xe9, 0x7c, 0xff);
        public static readonly Color Red = new Color32(0xff, 0x5a, 0x4a, 0xff);
        private static readonly Color TextColor = new Color32(0xec, 0xe9, 0xdc, 0xff);
        private static readonly Color IdleArrowColor = new Color32(0xd6, 0xd3, 0xc6, 0xff);
        private static readonly Color DimColor = new Color32(0x8d, 0x92, 0x98, 0xff);
        private static readonly Color HeaderColor = new Color(46f / 255f, 52f / 255f, 58f / 255f, 0.92f);
        private static readonly Color RowColor = new Color(14f / 255f, 18f / 255f, 22f / 255f, 0.74f);
        private static readonly Color SuccessRowColor = new Color(1f, 233f / 255f, 124f / 255f, 0.22f);
        private static readonly Color IconFillColor = new Color32(0x3b, 0x35, 0x20, 0xff);
        private static readonly Color CoolingBorderColor = new Color32(0x5d, 0x61, 0x66, 0xff);
        private static readonly Color CoolingFillColor = new Color32(0x24, 0x28, 0x2c, 0xff);
        private static readonly Color CoolingIconTint = new Color(0.55f, 0.55f, 0.55f, 1f);
        private static readonly Color BarTrackColor = new Color(236f / 255f, 233f / 255f, 220f / 255f, 0.16f);
        private static readonly Color BadgeTextColor = new Color32(0x11, 0x14, 0x18, 0xff);

        // The game's arrows turn the same way (SetupInputUIIcons), indexed by MeditationReader's direction codes.
        private static readonly float[] ArrowAngles = { 0f, 180f, -90f, 90f };

        private RectTransform root;
        private CanvasGroup canvasGroup;
        private Image headerBackground;
        private TextMeshProUGUI headerText;
        private Image rowBackground;
        private Image iconBorder;
        private Image iconFill;
        private Image icon;
        private GameObject badge;
        private TextMeshProUGUI badgeText;
        private TextMeshProUGUI nameText;
        private GameObject arrowLine;
        private readonly Image[] arrows = new Image[MeditationReader.SequenceLength];
        private TextMeshProUGUI statusText;
        private GameObject bar;
        private RectTransform barFill;
        private Image barFillImage;

        private int shownGates = -1;
        private float shownHeaderWidth = -1f;
        private string shownStatus;

        // Read by the tests.
        public string Header => headerText.text;
        public string Name => nameText.text;
        public string Status => statusText.gameObject.activeSelf ? statusText.text : null;
        public bool ArrowsShown => arrowLine.activeSelf;
        public bool BarShown => bar.activeSelf;
        public int BadgeCount => badge.activeSelf ? shownGates : 0;
        public float Alpha => canvasGroup.alpha;

        public Color ArrowColor(int index)
        {
            return arrows[index].color;
        }

        public float ArrowAngle(int index)
        {
            return arrows[index].rectTransform.localEulerAngles.z;
        }

        public static StratagemPanel Create(HUD hud, Transform parent)
        {
            RectTransform rect = NewObject("HelldiversStratagemPanel", parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(Width, HeaderHeight + HeaderToRow + RowHeight);
            StratagemPanel panel = rect.gameObject.AddComponent<StratagemPanel>();
            panel.root = rect;
            panel.Build(hud);
            return panel;
        }

        private void Build(HUD hud)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            headerBackground = NewImage("Header", root, HeaderColor, null);
            Place(headerBackground.rectTransform, 0f, 0f, Width, HeaderHeight);
            Image headerIcon = NewImage("Icon", headerBackground.rectTransform, TextColor, ShapeSprites.Target);
            Place(headerIcon.rectTransform, HeaderPadLeft, (HeaderHeight - HeaderIconSize) / 2f, HeaderIconSize, HeaderIconSize);
            headerText = NewText("Label", headerBackground.rectTransform, HeaderFontSize, TextColor, TextAlignmentOptions.Left);
            Place(headerText.rectTransform, HeaderPadLeft + HeaderIconSize + HeaderGap, 0f, Width, HeaderHeight);
            headerText.characterSpacing = 8f;

            rowBackground = NewImage("Row", root, RowColor, null);
            Place(rowBackground.rectTransform, 0f, HeaderHeight + HeaderToRow, Width, RowHeight);
            RectTransform row = rowBackground.rectTransform;

            iconBorder = NewImage("IconBorder", row, Yellow, null);
            Place(iconBorder.rectTransform, RowPad, RowPad, IconSize, IconSize);
            iconFill = NewImage("IconFill", iconBorder.rectTransform, IconFillColor, null);
            Inset(iconFill.rectTransform, IconBorder);
            icon = NewImage("Icon", iconBorder.rectTransform, Color.white, null);
            icon.preserveAspect = true;
            Inset(icon.rectTransform, IconInset);

            Image badgeBackground = NewImage("Badge", iconBorder.rectTransform, TextColor, null);
            badge = badgeBackground.gameObject;
            Place(badgeBackground.rectTransform, IconSize - BadgeSize + BadgeOverhang, IconSize - BadgeSize + BadgeOverhang, BadgeSize, BadgeSize);
            badgeText = NewText("Count", badgeBackground.rectTransform, BadgeFontSize, BadgeTextColor, TextAlignmentOptions.Center);
            Inset(badgeText.rectTransform, 0f);

            nameText = NewText("Name", row, NameFontSize, TextColor, TextAlignmentOptions.TopLeft);
            Place(nameText.rectTransform, TextLeft, RowPad - 2f, Width - TextLeft - RowPad, NameFontSize + 4f);
            nameText.characterSpacing = 5f;

            RectTransform line = NewObject("Arrows", row);
            arrowLine = line.gameObject;
            Place(line, TextLeft, LineTop, Width - TextLeft - RowPad, ArrowSize);
            for (int i = 0; i < arrows.Length; i++)
            {
                arrows[i] = NewImage("Arrow" + (i + 1), line, IdleArrowColor, ShapeSprites.Arrow);
                Place(arrows[i].rectTransform, i * (ArrowSize + ArrowGap), 0f, ArrowSize, ArrowSize);
                // Turn about the arrow's centre.
                arrows[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                arrows[i].rectTransform.anchoredPosition = new Vector2(i * (ArrowSize + ArrowGap) + ArrowSize / 2f, -ArrowSize / 2f);
            }

            statusText = NewText("Status", row, StatusFontSize, TextColor, TextAlignmentOptions.Left);
            Place(statusText.rectTransform, TextLeft, LineTop - 2f, Width - TextLeft - RowPad, StatusFontSize + 4f);

            Image barTrack = NewImage("TimerBar", row, BarTrackColor, null);
            bar = barTrack.gameObject;
            Place(barTrack.rectTransform, TextLeft, BarTop, Width - TextLeft - RowPad, BarHeight);
            barFillImage = NewImage("Fill", barTrack.rectTransform, Yellow, null);
            barFill = barFillImage.rectTransform;
            barFill.anchorMin = Vector2.zero;
            barFill.anchorMax = Vector2.one;
            barFill.offsetMin = barFill.offsetMax = Vector2.zero;

            if (RiskUICompat.IsRiskUIHud(hud))
            {
                RiskUICompat.ApplyFont(hud, headerText);
                RiskUICompat.ApplyFont(hud, badgeText);
                RiskUICompat.ApplyFont(hud, nameText);
                RiskUICompat.ApplyFont(hud, statusText);
            }
        }

        // The tab fits the label. Its width is read from the text each time, as the font (the game's, or RiskUI's) can
        // arrive after the label is first set; TMP caches it, so this is cheap.
        public void SetHeader(string text)
        {
            if (headerText.text != text)
            {
                headerText.text = text;
            }
            float labelWidth = headerText.preferredWidth;
            if (labelWidth == shownHeaderWidth) return;
            shownHeaderWidth = labelWidth;
            float width = HeaderPadLeft + HeaderIconSize + HeaderGap + labelWidth + HeaderPadRight;
            headerBackground.rectTransform.sizeDelta = new Vector2(Mathf.Min(width, Width), HeaderHeight);
        }

        public void SetSkill(Sprite sprite, string name)
        {
            if (icon.sprite != sprite)
            {
                icon.sprite = sprite;
                icon.enabled = sprite;
            }
            if (nameText.text != name)
            {
                nameText.text = name;
            }
        }

        public void SetGates(int gates)
        {
            if (gates == shownGates) return;
            shownGates = gates;
            badge.SetActive(gates > 0);
            badgeText.text = gates.ToString();
        }

        // Ready or cooling down: the status line instead of the arrows, and the row dimmed while cooling.
        public void ShowStatus(string status, bool cooling)
        {
            arrowLine.SetActive(false);
            bar.SetActive(false);
            statusText.gameObject.SetActive(true);
            if (status != shownStatus)
            {
                shownStatus = status;
                statusText.text = status;
            }
            statusText.color = cooling ? DimColor : IdleArrowColor;
            nameText.color = cooling ? DimColor : TextColor;
            iconBorder.color = cooling ? CoolingBorderColor : Yellow;
            iconFill.color = cooling ? CoolingFillColor : IconFillColor;
            icon.color = cooling ? CoolingIconTint : Color.white;
            rowBackground.color = RowColor;
        }

        // Meditating: the arrows, entered ones yellow; on a missed key the next one flashes red, and so does the bar.
        public void ShowArrows(int[] directions, int step, bool succeeded, bool missFlash, float timeLeft, bool showBar)
        {
            statusText.gameObject.SetActive(false);
            arrowLine.SetActive(true);
            for (int i = 0; i < arrows.Length; i++)
            {
                int direction = directions[i];
                float angle = direction >= 0 && direction < ArrowAngles.Length ? ArrowAngles[direction] : 0f;
                arrows[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
                Color color = IdleArrowColor;
                if (succeeded || i < step)
                {
                    color = Yellow;
                }
                else if (missFlash && i == step)
                {
                    color = Red;
                }
                arrows[i].color = color;
            }
            bar.SetActive(showBar && !succeeded);
            barFill.anchorMax = new Vector2(timeLeft, 1f);
            barFillImage.color = missFlash ? Red : Yellow;
            nameText.color = TextColor;
            iconBorder.color = Yellow;
            iconFill.color = IconFillColor;
            icon.color = Color.white;
            rowBackground.color = succeeded ? SuccessRowColor : RowColor;
        }

        // position: the panel's top-left corner in its parent, from the parent's top-left.
        public void Place(Vector2 position, float scale)
        {
            root.anchoredPosition = position;
            root.localScale = new Vector3(scale, scale, 1f);
        }

        public void FadeTowards(bool visible, float step)
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, visible ? 1f : 0f, step);
        }

        private static RectTransform NewObject(string name, Transform parent)
        {
            GameObject created = new GameObject(name, typeof(RectTransform));
            created.layer = parent.gameObject.layer;
            created.transform.SetParent(parent, false);
            return (RectTransform)created.transform;
        }

        private static Image NewImage(string name, Transform parent, Color color, Sprite sprite)
        {
            Image image = NewObject(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI NewText(string name, Transform parent, float fontSize, Color color, TextAlignmentOptions alignment)
        {
            HGTextMeshProUGUI text = NewObject(name, parent).gameObject.AddComponent<HGTextMeshProUGUI>();
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = alignment;
            text.fontSize = fontSize;
            text.color = color;
            text.raycastTarget = false;
            // No outline or bold: the game font's material already has a drop shadow, and extra outline or bold bleeds
            // its atlas neighbours.
            return text;
        }

        // Top-left placement inside the parent, in pixels down and right from its top-left corner.
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Inset(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
