using System.Collections.Generic;
using HarmonyLib;
using JyGame;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.60 ItemPreviewPanelUI hover tooltip positioning &amp; dynamic auto-fit:
    /// - Converts mousePosition properly into the parent RectTransform's local space.
    /// - Solid opaque black background + thin gold border (Plan A).
    /// - Dynamically measures exact wrapped text height via TextGenerator (never stale layout),
    ///   widens up to 560px and steps down font size if needed so 100% of lines always fit inside the box.
    /// - Clamps cleanly inside the screen/parent bounds and renders above sibling buttons.
    /// </summary>
    [HarmonyPatch]
    internal static class ItemPreviewTooltipPatches
    {
        private const float CursorOffsetX = 34f;
        private const float CursorOffsetY = 20f;
        private const float EdgePadding = 12f;
        private const float InnerPadX = 16f;
        private const float InnerPadY = 16f;

        private static readonly Dictionary<int, float> BaseWidths = new Dictionary<int, float>();
        private static readonly Dictionary<int, int> BaseFontSizes = new Dictionary<int, int>();

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemPreviewPanelUI), nameof(ItemPreviewPanelUI.Show))]
        private static void PositionTooltipNearCursorPostfix(ItemPreviewPanelUI __instance)
        {
            if (__instance == null) return;

            RectTransform rt = __instance.GetComponent<RectTransform>();
            if (rt == null) return;

            RectTransform parentRt = rt.parent as RectTransform;
            if (parentRt == null) return;

            // Always render above sibling buttons and never block hover/clicks on items underneath
            rt.SetAsLastSibling();
            CanvasGroup cg = __instance.GetComponent<CanvasGroup>();
            if (cg == null) cg = __instance.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            Canvas canvas = __instance.GetComponentInParent<Canvas>();
            Rect parentRect = parentRt.rect;
            RectTransform canvasRt = canvas != null ? canvas.GetComponent<RectTransform>() : null;
            float availH = parentRect.height;
            float availW = parentRect.width;
            if (canvasRt != null && canvasRt.rect.height > availH)
            {
                availH = canvasRt.rect.height;
                availW = canvasRt.rect.width;
            }

            int id = __instance.GetInstanceID();
            float baseW;
            if (!BaseWidths.TryGetValue(id, out baseW))
            {
                baseW = rt.rect.width > 1f ? rt.rect.width : Mathf.Abs(rt.sizeDelta.x);
                if (baseW <= 1f) baseW = 380f;
                BaseWidths[id] = baseW;
            }

            float w = baseW;
            float h = rt.rect.height > 1f ? rt.rect.height : Mathf.Abs(rt.sizeDelta.y);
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

            // Dynamically measure exact wrapped text height & fit 100% inside the black box
            Transform textTr = __instance.transform.FindChild("Text");
            if (textTr != null)
            {
                Text txt = textTr.GetComponent<Text>();
                RectTransform txtRt = textTr.GetComponent<RectTransform>();
                if (txt != null)
                {
                    int baseFont;
                    if (!BaseFontSizes.TryGetValue(id, out baseFont))
                    {
                        baseFont = txt.fontSize > 0 ? txt.fontSize : 18;
                        BaseFontSizes[id] = baseFont;
                    }
                    txt.fontSize = baseFont;

                    if (txtRt != null)
                    {
                        txtRt.anchorMin = Vector2.zero;
                        txtRt.anchorMax = Vector2.one;
                        txtRt.offsetMin = new Vector2(InnerPadX, InnerPadY);
                        txtRt.offsetMax = new Vector2(-InnerPadX, -InnerPadY);
                    }
                    txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                    txt.verticalOverflow = VerticalWrapMode.Overflow;
                    txt.alignment = TextAnchor.UpperLeft;

                    float maxH = Mathf.Max(260f, availH - (EdgePadding * 2f));
                    float maxW = Mathf.Clamp(availW * 0.48f, baseW, 560f);

                    float measuredH = MeasureTextHeight(txt, w - (InnerPadX * 2f));
                    float neededH = measuredH + (InnerPadY * 2f) + 8f;

                    // If too tall for the screen, widen the box first so lines wrap less
                    if (neededH > maxH && maxW > w + 10f)
                    {
                        w = maxW;
                        measuredH = MeasureTextHeight(txt, w - (InnerPadX * 2f));
                        neededH = measuredH + (InnerPadY * 2f) + 8f;
                    }

                    // If still too tall, step down fontSize gracefully so zero lines ever clip/overflow
                    while (neededH > maxH && txt.fontSize > 12)
                    {
                        txt.fontSize = txt.fontSize - 1;
                        measuredH = MeasureTextHeight(txt, w - (InnerPadX * 2f));
                        neededH = measuredH + (InnerPadY * 2f) + 8f;
                    }

                    h = Mathf.Clamp(neededH, 100f, maxH);
                    rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);
                    rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h);
                }
            }

            RepositionNearCursor(__instance, rt, parentRt, w, h);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemPreviewPanelUI), "Update")]
        private static void FollowCursorUpdatePostfix(ItemPreviewPanelUI __instance)
        {
            if (__instance == null || !__instance.gameObject.activeInHierarchy) return;

            RectTransform rt = __instance.GetComponent<RectTransform>();
            if (rt == null) return;

            RectTransform parentRt = rt.parent as RectTransform;
            if (parentRt == null) return;

            float w = rt.rect.width > 1f ? rt.rect.width : Mathf.Abs(rt.sizeDelta.x);
            float h = rt.rect.height > 1f ? rt.rect.height : Mathf.Abs(rt.sizeDelta.y);
            if (w <= 1f || h <= 1f) return;

            RepositionNearCursor(__instance, rt, parentRt, w, h);
        }

        private static void RepositionNearCursor(ItemPreviewPanelUI instance, RectTransform rt, RectTransform parentRt, float w, float h)
        {
            Canvas canvas = instance.GetComponentInParent<Canvas>();
            RectTransform spaceRt = (canvas != null ? canvas.GetComponent<RectTransform>() : null) ?? parentRt;
            if (spaceRt == null) return;

            Camera cam = null;
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            }

            Vector2 localCursor;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(spaceRt, Input.mousePosition, cam, out localCursor))
            {
                return;
            }

            // Convert tooltip size from rt local space into spaceRt (Canvas) space
            float sx = (spaceRt.lossyScale.x > 0.0001f) ? (rt.lossyScale.x / spaceRt.lossyScale.x) : 1f;
            float sy = (spaceRt.lossyScale.y > 0.0001f) ? (rt.lossyScale.y / spaceRt.lossyScale.y) : 1f;
            float cw = w * Mathf.Abs(sx);
            float ch = h * Mathf.Abs(sy);

            Rect bounds = spaceRt.rect;

            float left = localCursor.x + CursorOffsetX;
            if (left + cw > bounds.xMax - EdgePadding)
            {
                left = localCursor.x - CursorOffsetX - cw;
            }
            float maxLeft = Mathf.Max(bounds.xMin + EdgePadding, bounds.xMax - EdgePadding - cw);
            left = Mathf.Clamp(left, bounds.xMin + EdgePadding, maxLeft);

            float top = localCursor.y + CursorOffsetY;
            float minTop = bounds.yMin + EdgePadding + ch;
            float maxTop = bounds.yMax - EdgePadding;
            if (minTop <= maxTop)
            {
                top = Mathf.Clamp(top, minTop, maxTop);
            }
            else
            {
                top = maxTop;
            }

            float px = left + (cw * rt.pivot.x);
            float py = top - (ch * (1f - rt.pivot.y));
            Vector3 worldPos = spaceRt.TransformPoint(new Vector3(px, py, 0f));
            rt.position = new Vector3(worldPos.x, worldPos.y, rt.position.z);
        }

        private static float MeasureTextHeight(Text txt, float innerWidth)
        {
            if (txt == null) return 0f;
            float w = Mathf.Max(120f, innerWidth);
            string content = txt.text ?? string.Empty;
            TextGenerationSettings settings = txt.GetGenerationSettings(new Vector2(w, 0f));
            settings.horizontalOverflow = HorizontalWrapMode.Wrap;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            float ppu = Mathf.Max(1f, txt.pixelsPerUnit);
            float genH = txt.cachedTextGeneratorForLayout.GetPreferredHeight(content, settings) / ppu;
            return Mathf.Max(genH, txt.preferredHeight);
        }

        // Prevent vanilla SuggestPanelUI (map location hover box) from staying stuck over Role/Team/Item/System modals
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SuggestPanelUI), nameof(SuggestPanelUI.Show))]
        private static void HideSuggestIfModalOpenOnShowPostfix(SuggestPanelUI __instance)
        {
            HideSuggestIfModalOpen(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SuggestPanelUI), "Update")]
        private static void HideSuggestIfModalOpenUpdatePostfix(SuggestPanelUI __instance)
        {
            HideSuggestIfModalOpen(__instance);
        }

        private static void HideSuggestIfModalOpen(SuggestPanelUI panel)
        {
            if (panel == null || !panel.gameObject.activeInHierarchy) return;
            MapUI mapUI = RuntimeData.Instance != null ? RuntimeData.Instance.mapUI : null;
            if (mapUI == null) return;

            bool modalOpen = (mapUI.RolePanel != null && mapUI.RolePanel.activeInHierarchy)
                || (mapUI.TeamPanelObj != null && mapUI.TeamPanelObj.activeInHierarchy)
                || (mapUI.ItemPanel != null && mapUI.ItemPanel.activeInHierarchy)
                || (mapUI.SystemPanelObj != null && mapUI.SystemPanelObj.activeInHierarchy)
                || (mapUI.AchievementPanelObj != null && mapUI.AchievementPanelObj.activeInHierarchy)
                || (mapUI.DialogPanel != null && mapUI.DialogPanel.activeInHierarchy)
                || (mapUI.SelectPanel != null && mapUI.SelectPanel.activeInHierarchy)
                || (mapUI.LogPanel != null && mapUI.LogPanel.activeInHierarchy);

            if (modalOpen)
            {
                panel.Hide();
            }
        }
    }
}
