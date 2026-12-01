using RoR2.UI;
using UnityEngine;

namespace HelldiversStratagemForSeeker
{
    // Keeps the game's ally cards clear of the panel. The game anchors their cluster from 35% to 85% of the screen's
    // height (HUDSimple's LeftCluster), so its top, 15% down, sits behind the panel. While the panel shows, the top of the
    // cards' container is lowered to just under it, and put back when the panel hides or the HUD goes. When something
    // has already moved the cards clear (SevenUI's flat panels with tight margins put them 300 px down), it is left
    // alone. Only the container's top is touched: SevenUI moves the cluster and pulls the container's bottom down.
    internal sealed class AllyCardsClearance
    {
        private const string ContainerPath = "MainContainer/MainUIArea/SpringCanvas/LeftCluster/AllyCardContainer";
        // Between the panel's bottom and the first card, in the cluster's units (the HUD's 1920x1080 layout).
        private const float Gap = 10f;
        // Below this, in the same units, the push isn't changed, so the layout isn't dirtied every frame.
        private const float Tolerance = 0.5f;

        private readonly HUD hud;
        private readonly Vector3[] corners = new Vector3[4];
        private RectTransform container;
        // How far the container's top is lowered from where the game (or another mod) put it, and the top offset this
        // left it at.
        private float pushed;
        private float pushedTop;

        public AllyCardsClearance(HUD hud)
        {
            this.hud = hud;
        }

        // Read by the tests and the dump.
        public RectTransform Container => container;
        public float Pushed => pushed;

        // panel: the panel while it shows, or null to give the cards back their place.
        public void Update(RectTransform panel)
        {
            if (!container)
            {
                container = hud ? hud.transform.Find(ContainerPath) as RectTransform : null;
                pushed = 0f;
                if (!container) return;
            }
            // Something else set the container's top since (SevenUI putting its layout back, say): that is now where it
            // goes, unpushed.
            if (pushed != 0f && Mathf.Abs(container.offsetMax.y - pushedTop) > Tolerance)
            {
                pushed = 0f;
            }

            float wanted = 0f;
            if (panel)
            {
                Transform cluster = container.parent;
                panel.GetWorldCorners(corners);
                float panelBottom = cluster.InverseTransformPoint(corners[0]).y;
                container.GetWorldCorners(corners);
                // Where the top would be without this push, so the push never chases its own change.
                float top = cluster.InverseTransformPoint(corners[1]).y + pushed;
                wanted = Mathf.Max(0f, top - (panelBottom - Gap));
            }
            if (Mathf.Abs(wanted - pushed) < Tolerance) return;

            Vector2 max = container.offsetMax;
            container.offsetMax = new Vector2(max.x, max.y + pushed - wanted);
            pushedTop = container.offsetMax.y;
            if (HelldiversStratagemForSeekerPlugin.Settings.DebugLogging.Value)
            {
                HelldiversStratagemForSeekerPlugin.Log.LogInfo($"Ally cards' top lowered by {wanted:0.0} (was {pushed:0.0})");
            }
            pushed = wanted;
        }
    }
}
