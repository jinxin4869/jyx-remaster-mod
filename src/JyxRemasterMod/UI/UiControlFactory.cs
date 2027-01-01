using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.UI
{
    /// <summary>
    /// Reusable uGUI builders for Unity 5.1 compatible sliders, labels, and aligned rows.
    /// </summary>
    internal static class UiControlFactory
    {
        public static GameObject CreateLabeledSliderRow(
            Transform parent,
            int layer,
            string rowName,
            Font font,
            int fontSize,
            float sliderWidth,
            out Slider slider,
            out Text valueText)
        {
            Sprite solid = ModTheme.GetSolidSprite();

            GameObject rowObj = new GameObject(rowName, typeof(RectTransform));
            rowObj.layer = layer;
            rowObj.transform.SetParent(parent, false);

            RectTransform rowRect = rowObj.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0.5f, 0.5f);
            rowRect.anchorMax = new Vector2(0.5f, 0.5f);
            rowRect.pivot = new Vector2(0f, 0.5f);
            rowRect.sizeDelta = new Vector2(sliderWidth + 80f, 36f);

            GameObject sliderObj = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderObj.layer = layer;
            sliderObj.transform.SetParent(rowObj.transform, false);

            RectTransform sliderRect = sliderObj.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0f, 0.5f);
            sliderRect.anchorMax = new Vector2(0f, 0.5f);
            sliderRect.pivot = new Vector2(0f, 0.5f);
            sliderRect.anchoredPosition = Vector2.zero;
            sliderRect.sizeDelta = new Vector2(sliderWidth, 28f);

            // Track background
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(Outline));
            bgObj.layer = layer;
            bgObj.transform.SetParent(sliderObj.transform, false);

            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(0f, 12f);

            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = solid;
            bgImg.color = ModTheme.TrackBackground;

            Outline bgOutline = bgObj.GetComponent<Outline>();
            bgOutline.effectColor = ModTheme.TrackBorder;
            bgOutline.effectDistance = new Vector2(1.5f, -1.5f);

            // Fill Area + Fill
            GameObject fillAreaObj = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaObj.layer = layer;
            fillAreaObj.transform.SetParent(sliderObj.transform, false);

            RectTransform fillAreaRect = fillAreaObj.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRect.anchoredPosition = Vector2.zero;
            fillAreaRect.sizeDelta = new Vector2(-4f, 10f);

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.layer = layer;
            fillObj.transform.SetParent(fillAreaObj.transform, false);

            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = solid;
            fillImg.color = ModTheme.FillActive;

            // Handle Slide Area + Handle
            GameObject handleAreaObj = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleAreaObj.layer = layer;
            handleAreaObj.transform.SetParent(sliderObj.transform, false);

            RectTransform handleAreaRect = handleAreaObj.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = new Vector2(0f, 0f);
            handleAreaRect.anchorMax = new Vector2(1f, 1f);
            handleAreaRect.offsetMin = new Vector2(8f, 0f);
            handleAreaRect.offsetMax = new Vector2(-8f, 0f);

            GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(Image), typeof(Outline));
            handleObj.layer = layer;
            handleObj.transform.SetParent(handleAreaObj.transform, false);

            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(16f, 24f);

            Image handleImg = handleObj.GetComponent<Image>();
            handleImg.sprite = solid;
            handleImg.color = ModTheme.HandleActive;

            Outline handleOutline = handleObj.GetComponent<Outline>();
            handleOutline.effectColor = ModTheme.HandleOutline;
            handleOutline.effectDistance = new Vector2(1.5f, -1.5f);

            slider = sliderObj.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;

            // Right-side value text
            GameObject pctObj = new GameObject("PercentText", typeof(RectTransform), typeof(Text), typeof(Outline));
            pctObj.layer = layer;
            pctObj.transform.SetParent(rowObj.transform, false);

            RectTransform pctRect = pctObj.GetComponent<RectTransform>();
            pctRect.anchorMin = new Vector2(0f, 0.5f);
            pctRect.anchorMax = new Vector2(0f, 0.5f);
            pctRect.pivot = new Vector2(0f, 0.5f);
            pctRect.anchoredPosition = new Vector2(sliderWidth + 13f, 0f);
            pctRect.sizeDelta = new Vector2(68f, 34f);

            valueText = pctObj.GetComponent<Text>();
            valueText.font = font;
            valueText.fontSize = fontSize;
            valueText.alignment = TextAnchor.MiddleLeft;
            valueText.color = ModTheme.TextPrimary;
            valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
            valueText.verticalOverflow = VerticalWrapMode.Overflow;

            Outline pctOutline = pctObj.GetComponent<Outline>();
            pctOutline.effectColor = ModTheme.TextOutline;
            pctOutline.effectDistance = new Vector2(1.5f, -1.5f);

            return rowObj;
        }
    }
}
