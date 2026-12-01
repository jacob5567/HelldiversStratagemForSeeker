using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HelldiversStratagemForSeeker
{
    // The stratagem panel's objects, built in code to match the design canvas: a header tab ("STRATAGEMS") over one row
    // with the Meditate stratagem tile (and a Tranquility badge), its name, and either the five arrows with a timer bar or a
    // Ready/Cooldown line. Sizes and positions are measured from a 1920x1080 Helldivers 2 screenshot, as the HUD is
    // laid out at 1920x1080; the whole panel is then drawn at BaseScale, so the Scale setting's 1x is that size.
    internal sealed class StratagemPanel : MonoBehaviour
    {
        // The row ends a little after its widest text, as the game's ends after its longest name, up to this.
        private const float MaxWidth = 416f;
        private const float RowPadRight = 14f;
        private const float HeaderHeight = 44f;
        private const float HeaderPadLeft = 14f;
        private const float HeaderPadRight = 14f;
        private const float HeaderIconSize = 22f;
        private const float HeaderGap = 14f;
        private const float HeaderFontSize = 21f;
        private const float HeaderToRow = 12f;
        private const float RowHeight = 82f;
        private const float RowPad = 12.5f;
        private const float IconSize = 57.5f;
        private const float BadgeWidth = 25f;
        private const float BadgeHeight = 23f;
        private const float BadgeOverhangRight = 12.5f;
        private const float BadgeFontSize = 20f;
        private const float TextLeft = RowPad + IconSize + 31f;
        // Text is placed by the middle of its capitals, which is the middle of its line (FontBaker centres the line on
        // them): the name's, and the line under it with the arrows or Ready/Cooldown.
        private const float NameMiddle = 26.5f;
        private const float LineMiddle = 57f;
        private const float NameFontSize = 21f;
        private const float StatusFontSize = 21f;
        // The longest status the line shows, for the row's width (so the row doesn't change size as it counts down).
        private const string WidestStatus = "Cooldown T-00:00";
        private const float StatusSpacing = 0f;
        private const float TextBoxExtra = 4f;
        // The arrow sprite's shape is 19 of its 24 units tall, so this box draws a 21-pixel arrow: a little larger than
        // the reference's 18, which looked too small beside the text.
        private const float ArrowSize = 26.5f;
        // The reference's arrows are 18 px tall and 28.5 apart; the same ratio for these.
        private const float ArrowPitch = 33f;
        // The timer bar runs along the row's bottom edge, the row's whole width, clear of the arrows.
        private const float BarHeight = 3f;
        // The panel is drawn at 80% of its first version, by the icon: 57 px then, 57.5 px in the reference.
        private const float BaseScale = 0.79f;

        // The faint shadow down and to the right under the arrows and the header mark, as in the game. Text gets its
        // own from its material (StratagemFont).
        private static readonly Vector2 ShadowOffset = new Vector2(1f, -1f);
        private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.35f);

        public static readonly Color Yellow = new Color32(0xff, 0xe9, 0x7c, 0xff);
        public static readonly Color Red = new Color32(0xff, 0x5a, 0x4a, 0xff);
        private static readonly Color TextColor = new Color32(0xec, 0xe9, 0xdc, 0xff);
        private static readonly Color IdleArrowColor = new Color32(0xd6, 0xd3, 0xc6, 0xff);
        private static readonly Color DimColor = new Color32(0x8d, 0x92, 0x98, 0xff);
        private static readonly Color HeaderColor = new Color(46f / 255f, 52f / 255f, 58f / 255f, 0.92f);
        private static readonly Color RowColor = new Color(14f / 255f, 18f / 255f, 22f / 255f, 0.74f);
        private static readonly Color SuccessRowColor = new Color(1f, 233f / 255f, 124f / 255f, 0.22f);
        private static readonly Color BarTrackColor = new Color(236f / 255f, 233f / 255f, 220f / 255f, 0.16f);
        private static readonly Color BadgeTextColor = new Color32(0x11, 0x14, 0x18, 0xff);

        // The game's arrows turn the same way (SetupInputUIIcons), indexed by MeditationReader's direction codes.
        private static readonly float[] ArrowAngles = { 0f, 180f, -90f, 90f };

        private RectTransform root;
        private CanvasGroup canvasGroup;
        private Image headerBackground;
        private TextMeshProUGUI headerText;
        private Image rowBackground;
        private Image tileGrey;
        private Image tile;
        private GameObject badge;
        private TextMeshProUGUI badgeText;
        private TextMeshProUGUI nameText;
        private GameObject arrowLine;
        private readonly Image[] arrows = new Image[MeditationReader.SequenceLength];
        private readonly Shadow[] arrowShadows = new Shadow[MeditationReader.SequenceLength];
        private TextMeshProUGUI statusText;
        private GameObject bar;
        private RectTransform barFill;
        private Image barFillImage;

        private int shownGates = -1;
        private float shownHeaderWidth = -1f;
        private float shownRowWidth = -1f;
        private float widestStatusWidth = -1f;
        private string shownStatus;

        // Read by the tests.
        public string Header => headerText.text;
        public string Name => nameText.text;
        public string Status => statusText.gameObject.activeSelf ? statusText.text : null;
        public bool ArrowsShown => arrowLine.activeSelf;
        public bool BarShown => bar.activeSelf;
        public int BadgeCount => badge.activeSelf ? shownGates : 0;
        public float Alpha => canvasGroup.alpha;
        public bool ShowsMeditateTile => tile.sprite && tile.sprite == EmbeddedSprites.MeditateTile;
        public float TileFill => tile.fillAmount;
        public bool TileGreyShown => tileGrey.enabled;
        public bool InStratagemFont => StratagemFont.IsStratagemFont(headerText) && StratagemFont.IsStratagemFont(badgeText) &&
            StratagemFont.IsStratagemFont(nameText) && StratagemFont.IsStratagemFont(statusText);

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
            rect.sizeDelta = new Vector2(MaxWidth, HeaderHeight + HeaderToRow + RowHeight);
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
            Place(headerBackground.rectTransform, 0f, 0f, MaxWidth, HeaderHeight);
            Image headerIcon = NewImage("Icon", headerBackground.rectTransform, TextColor, ShapeSprites.Target);
            Place(headerIcon.rectTransform, HeaderPadLeft, (HeaderHeight - HeaderIconSize) / 2f, HeaderIconSize, HeaderIconSize);
            AddShadow(headerIcon);
            headerText = NewText("Label", headerBackground.rectTransform, HeaderFontSize, TextColor, TextAlignmentOptions.Left);
            Place(headerText.rectTransform, HeaderPadLeft + HeaderIconSize + HeaderGap, 0f, MaxWidth, HeaderHeight);

            rowBackground = NewImage("Row", root, RowColor, null);
            Place(rowBackground.rectTransform, 0f, HeaderHeight + HeaderToRow, MaxWidth, RowHeight);
            RectTransform row = rowBackground.rectTransform;

            // While Meditate recharges the tile is grey, and its colour fills back in from the top, as in the game.
            tileGrey = NewImage("TileGrey", row, Color.white, EmbeddedSprites.MeditateTileGrey);
            tileGrey.preserveAspect = true;
            Place(tileGrey.rectTransform, RowPad, RowPad, IconSize, IconSize);
            tileGrey.enabled = false;
            tile = NewImage("Tile", row, Color.white, null);
            tile.preserveAspect = true;
            tile.type = Image.Type.Filled;
            tile.fillMethod = Image.FillMethod.Vertical;
            tile.fillOrigin = (int)Image.OriginVertical.Top;
            Place(tile.rectTransform, RowPad, RowPad, IconSize, IconSize);

            Image badgeBackground = NewImage("Badge", tile.rectTransform, TextColor, null);
            badge = badgeBackground.gameObject;
            Place(badgeBackground.rectTransform, IconSize - BadgeWidth + BadgeOverhangRight, IconSize - BadgeHeight,
                BadgeWidth, BadgeHeight);
            badgeText = NewText("Count", badgeBackground.rectTransform, BadgeFontSize, BadgeTextColor, TextAlignmentOptions.Center);
            Inset(badgeText.rectTransform, 0f);

            nameText = NewText("Name", row, NameFontSize, TextColor, TextAlignmentOptions.Left);
            PlaceText(nameText, NameMiddle);

            RectTransform line = NewObject("Arrows", row);
            arrowLine = line.gameObject;
            Place(line, TextLeft, LineMiddle - ArrowSize / 2f, ArrowsWidth, ArrowSize);
            for (int i = 0; i < arrows.Length; i++)
            {
                arrows[i] = NewImage("Arrow" + (i + 1), line, IdleArrowColor, ShapeSprites.Arrow);
                Place(arrows[i].rectTransform, i * ArrowPitch, 0f, ArrowSize, ArrowSize);
                // Turn about the arrow's centre.
                arrows[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                arrows[i].rectTransform.anchoredPosition = new Vector2(i * ArrowPitch + ArrowSize / 2f, -ArrowSize / 2f);
                arrowShadows[i] = AddShadow(arrows[i]);
            }

            statusText = NewText("Status", row, StatusFontSize, TextColor, TextAlignmentOptions.Left);
            PlaceText(statusText, LineMiddle);
            statusText.characterSpacing = StatusSpacing;

            Image barTrack = NewImage("TimerBar", row, BarTrackColor, null);
            bar = barTrack.gameObject;
            RectTransform track = barTrack.rectTransform;
            track.anchorMin = Vector2.zero;
            track.anchorMax = new Vector2(1f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.anchoredPosition = Vector2.zero;
            track.sizeDelta = new Vector2(0f, BarHeight);
            barFillImage = NewImage("Fill", barTrack.rectTransform, Yellow, null);
            barFill = barFillImage.rectTransform;
            barFill.anchorMin = Vector2.zero;
            barFill.anchorMax = Vector2.one;
            barFill.offsetMin = barFill.offsetMax = Vector2.zero;

            foreach (TextMeshProUGUI text in new[] { headerText, badgeText, nameText, statusText })
            {
                // Chakra Petch where it can be used; otherwise the game's font, or under RiskUI its font, as the HUD around it.
                if (!StratagemFont.Apply(text, text == badgeText, text != badgeText) && RiskUICompat.IsRiskUIHud(hud))
                {
                    RiskUICompat.ApplyFont(hud, text);
                }
            }
        }

        // The tab fits the label. Its width is read from the text each time, as the font (Chakra Petch, the game's, or RiskUI's) can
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
            headerBackground.rectTransform.sizeDelta = new Vector2(Mathf.Min(width, MaxWidth), HeaderHeight);
        }

        public void SetSkill(Sprite sprite, string name)
        {
            // The stratagem tile, or the game's icon if it couldn't be loaded.
            Sprite shown = EmbeddedSprites.MeditateTile ? EmbeddedSprites.MeditateTile : sprite;
            if (tile.sprite != shown)
            {
                tile.sprite = shown;
                tile.enabled = shown;
            }
            if (nameText.text != name)
            {
                nameText.text = name;
                FitRow();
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
        // recharged: how far the cooldown has come, 0 to 1, for the tile's colour filling back in.
        public void ShowStatus(string status, bool cooling, float recharged)
        {
            arrowLine.SetActive(false);
            bar.SetActive(false);
            statusText.gameObject.SetActive(true);
            if (status != shownStatus)
            {
                shownStatus = status;
                statusText.text = status;
            }
            // As in the game, the name greys while the countdown stays bright.
            statusText.color = cooling ? TextColor : IdleArrowColor;
            nameText.color = cooling ? DimColor : TextColor;
            ShowRecharge(cooling ? recharged : 1f);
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
                // The shadow is offset in the arrow's own turned space, so turn its offset back to stay down-right.
                arrowShadows[i].effectDistance = Quaternion.Euler(0f, 0f, -angle) * ShadowOffset;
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
            ShowRecharge(1f);
            rowBackground.color = succeeded ? SuccessRowColor : RowColor;
        }

        // position: the panel's top-left corner in its parent, from the parent's top-left.
        public void Place(Vector2 position, float scale)
        {
            root.anchoredPosition = position;
            float size = scale * BaseScale;
            root.localScale = new Vector3(size, size, 1f);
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

        // A text box across the row from TextLeft, its line (and so its capitals) centred on the given height.
        private static void PlaceText(TMP_Text text, float middle)
        {
            float height = text.fontSize + TextBoxExtra;
            Place(text.rectTransform, TextLeft, middle - height / 2f, MaxWidth - TextLeft - RowPadRight, height);
        }

        private static float ArrowsWidth => (MeditationReader.SequenceLength - 1) * ArrowPitch + ArrowSize;

        private void ShowRecharge(float recharged)
        {
            float fill = Mathf.Clamp01(recharged);
            if (tile.fillAmount != fill)
            {
                tile.fillAmount = fill;
            }
            bool grey = fill < 1f && tileGrey.sprite;
            if (tileGrey.enabled != grey)
            {
                tileGrey.enabled = grey;
            }
        }

        // The row's width: its widest text, the arrows, or the longest status, whichever is widest. Only called when
        // the name changes, as measuring lays the text out.
        private void FitRow()
        {
            if (widestStatusWidth < 0f)
            {
                widestStatusWidth = statusText.GetPreferredValues(WidestStatus).x;
            }
            float content = Mathf.Max(nameText.preferredWidth, Mathf.Max(ArrowsWidth, widestStatusWidth));
            float width = Mathf.Min(TextLeft + content + RowPadRight, MaxWidth);
            if (width == shownRowWidth) return;
            shownRowWidth = width;
            rowBackground.rectTransform.sizeDelta = new Vector2(width, RowHeight);
            float inner = width - TextLeft - RowPadRight;
            foreach (RectTransform part in new[] { nameText.rectTransform, statusText.rectTransform })
            {
                part.sizeDelta = new Vector2(inner, part.sizeDelta.y);
            }
        }

        private static Shadow AddShadow(Graphic graphic)
        {
            Shadow shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = ShadowColor;
            shadow.effectDistance = ShadowOffset;
            return shadow;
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
