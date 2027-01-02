using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.52 ItemPreviewPanelUI hover tooltip positioning fix:
    /// Vanilla ItemPreviewPanelUI.Show() converts mousePosition with Camera.main.ScreenToWorldPoint
    /// and writes the world coordinate directly into localPosition with a hardcoded y=84f, causing
    /// tooltips to appear far away from the hovered item icon and spill below the bottom edge.
    /// This postfix converts mousePosition properly into the parent RectTransform's local space,
    /// places the tooltip right beside the cursor (auto-flipping left if near the right edge),
    /// resizes height to fit long item descriptions, clamps cleanly inside the parent rect,
    /// and brings the tooltip to the front so buttons never obscure it.
    /// </summary>
    [HarmonyPatch]
    internal static class ItemPreviewTooltipPatches
    {
        private const float CursorOffsetX = 22f;
        private const float CursorOffsetY = 18f;
        private const float EdgePadding = 12f;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemPreviewPanelUI), nameof(ItemPreviewPanelUI.Show))]
        private static void PositionTooltipNearCursorPostfix(ItemPreviewPanelUI __instance)
        {
            if (__instance == null) return;

            RectTransform rt = __instance.GetComponent<RectTransform>();
            if (rt == null) return;

            RectTransform parentRt = rt.parent as RectTransform;
            if (parentRt == null) return;

            // Always render above sibling buttons (e.g. Confirm / Retry)
            rt.SetAsLastSibling();

            Canvas canvas = __instance.GetComponentInParent<Canvas>();
            Camera cam = null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            }

            Vector2 localCursor;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, Input.mousePosition, cam, out localCursor))
            {
                return;
            }

            Rect parentRect = parentRt.rect;
            float w = rt.rect.width > 1f ? rt.rect.width : Mathf.Abs(rt.sizeDelta.x);
            float h = rt.rect.height > 1f ? rt.rect.height : Mathf.Abs(rt.sizeDelta.y);
            if (w <= 1f) w = 360f;
            if (h <= 1f) h = 180f;

            // Expand dark background height when item description is taller than the default box
            Transform textTr = __instance.transform.FindChild("Text");
            if (textTr != null)
            {
                Text txt = textTr.GetComponent<Text>();
                if (txt != null)
                {
                    float maxH = Mathf.Max(220f, parentRect.height - (EdgePadding * 2f));
                    float prefH = txt.preferredHeight + 28f;
                    float targetH = Mathf.Clamp(prefH, 120f, maxH);
                    if (Mathf.Abs(targetH - h) > 2f)
                    {
                        h = targetH;
                        rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h);
                    }
                }
            }

            float left = localCursor.x + CursorOffsetX;
            if (left + w > parentRect.xMax - EdgePadding)
            {
                left = localCursor.x - CursorOffsetX - w;
            }
            float maxLeft = Mathf.Max(parentRect.xMin + EdgePadding, parentRect.xMax - EdgePadding - w);
            left = Mathf.Clamp(left, parentRect.xMin + EdgePadding, maxLeft);

            float top = localCursor.y + CursorOffsetY;
            float minTop = parentRect.yMin + EdgePadding + h;
            float maxTop = parentRect.yMax - EdgePadding;
            if (minTop <= maxTop)
            {
                top = Mathf.Clamp(top, minTop, maxTop);
            }
            else
            {
                top = maxTop;
            }

            float px = left + (w * rt.pivot.x);
            float py = top - (h * (1f - rt.pivot.y));
            rt.localPosition = new Vector3(px, py, rt.localPosition.z);
        }
    }
}
