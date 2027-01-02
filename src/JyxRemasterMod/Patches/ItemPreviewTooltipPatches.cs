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

            // Solid opaque black background + thin gold frame (Plan A) so nothing behind bleeds through
            Image bgImg = __instance.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.color = new Color(0.071f, 0.063f, 0.055f, 1.0f);
            }
            Outline outline = __instance.GetComponent<Outline>();
            if (outline == null)
            {
                outline = __instance.gameObject.AddComponent<Outline>();
            }
            outline.effectColor = new Color(0.737f, 0.596f, 0.361f, 1.0f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            // Expand black background height & anchor Text cleanly inside so no line overflows top/bottom
            Transform textTr = __instance.transform.FindChild("Text");
            if (textTr != null)
            {
                Text txt = textTr.GetComponent<Text>();
                RectTransform txtRt = textTr.GetComponent<RectTransform>();
                if (txt != null)
                {
                    if (txtRt != null)
                    {
                        txtRt.anchorMin = Vector2.zero;
                        txtRt.anchorMax = Vector2.one;
                        txtRt.offsetMin = new Vector2(14f, 14f);
                        txtRt.offsetMax = new Vector2(-14f, -14f);
                    }
                    txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                    txt.verticalOverflow = VerticalWrapMode.Overflow;
                    txt.alignment = TextAnchor.UpperLeft;

                    float maxH = Mathf.Max(220f, parentRect.height - (EdgePadding * 2f));
                    float prefH = txt.preferredHeight + 32f;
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
