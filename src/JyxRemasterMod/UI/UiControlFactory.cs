using System;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.UI
{
    /// <summary>
    /// Reusable Unity 5.1 uGUI builders following World A (宋版書閣 · 宣紙墨韻) tokens.
    /// </summary>
    internal static class UiControlFactory
    {
        private static void DisableRaycasts(GameObject obj)
        {
            CanvasGroup cg = obj.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = obj.AddComponent<CanvasGroup>();
            }
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }

        public static GameObject CreateFullScreenScrim(Transform parent, int layer, string name, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.layer = layer;
            obj.transform.SetParent(parent, false);

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = obj.GetComponent<Image>();
            img.sprite = ModTheme.GetSolidSprite();
            img.color = color;
            DisableRaycasts(obj);
            return obj;
        }

        public static GameObject CreateXuanPaperCard(
            Transform parent,
            int layer,
            string name,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite skinSprite = null)
        {
            GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image));
            card.layer = layer;
            card.transform.SetParent(parent, false);

            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image bg = card.GetComponent<Image>();
            DisableRaycasts(card);

            if (skinSprite != null)
            {
                bg.sprite = skinSprite;
                bg.type = Image.Type.Simple;
                bg.color = Color.white;
                return card;
            }

            // Procedural World A fallback when custom skin PNG is absent
            bg.sprite = ModTheme.GetSolidSprite();
            bg.color = ModTheme.XuanPaper;

            Outline outerBorder = card.AddComponent<Outline>();
            outerBorder.effectColor = ModTheme.BronzeOuter;
            outerBorder.effectDistance = new Vector2(2f, -2f);

            // Inner hairline border (4 thin non-blocking edges inset by 6px)
            float inset = 6f;
            CreateRectLine(card.transform, layer, "InnerTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(inset, -inset - 1f), new Vector2(-inset, -inset), ModTheme.GoldInner);
            CreateRectLine(card.transform, layer, "InnerBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(inset, inset), new Vector2(-inset, inset + 1f), ModTheme.GoldInner);
            CreateRectLine(card.transform, layer, "InnerLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(inset, inset), new Vector2(inset + 1f, -inset), ModTheme.GoldInner);
            CreateRectLine(card.transform, layer, "InnerRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-inset - 1f, inset), new Vector2(-inset, -inset), ModTheme.GoldInner);

            // Four classical cinnabar corner L-brackets
            CreateCornerBracket(card.transform, layer, "CornerTL", new Vector2(0f, 1f), 1f, -1f, ModTheme.CinnabarSeal);
            CreateCornerBracket(card.transform, layer, "CornerTR", new Vector2(1f, 1f), -1f, -1f, ModTheme.CinnabarSeal);
            CreateCornerBracket(card.transform, layer, "CornerBL", new Vector2(0f, 0f), 1f, 1f, ModTheme.CinnabarSeal);
            CreateCornerBracket(card.transform, layer, "CornerBR", new Vector2(1f, 0f), -1f, 1f, ModTheme.CinnabarSeal);

            return card;
        }

        private static void CreateRectLine(
            Transform parent,
            int layer,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = layer;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Image img = go.GetComponent<Image>();
            img.sprite = ModTheme.GetSolidSprite();
            img.color = color;
        }

        private static void CreateCornerBracket(
            Transform parent,
            int layer,
            string namePrefix,
            Vector2 anchor,
            float dirX,
            float dirY,
            Color color)
        {
            const float length = 18f;
            const float thickness = 3f;

            // Horizontal bar
            GameObject h = new GameObject(namePrefix + "_H", typeof(RectTransform), typeof(Image));
            h.layer = layer;
            h.transform.SetParent(parent, false);
            RectTransform hrt = h.GetComponent<RectTransform>();
            hrt.anchorMin = anchor;
            hrt.anchorMax = anchor;
            hrt.pivot = new Vector2(dirX > 0 ? 0f : 1f, dirY > 0 ? 0f : 1f);
            hrt.anchoredPosition = Vector2.zero;
            hrt.sizeDelta = new Vector2(length, thickness);
            Image himg = h.GetComponent<Image>();
            himg.sprite = ModTheme.GetSolidSprite();
            himg.color = color;

            // Vertical bar
            GameObject v = new GameObject(namePrefix + "_V", typeof(RectTransform), typeof(Image));
            v.layer = layer;
            v.transform.SetParent(parent, false);
            RectTransform vrt = v.GetComponent<RectTransform>();
            vrt.anchorMin = anchor;
            vrt.anchorMax = anchor;
            vrt.pivot = new Vector2(dirX > 0 ? 0f : 1f, dirY > 0 ? 0f : 1f);
            vrt.anchoredPosition = Vector2.zero;
            vrt.sizeDelta = new Vector2(thickness, length);
            Image vimg = v.GetComponent<Image>();
            vimg.sprite = ModTheme.GetSolidSprite();
            vimg.color = color;
        }

        public static void CreateSectionHeader(
            Transform parent,
            int layer,
            string name,
            string title,
            Font font,
            Vector2 pos,
            float ruleWidth)
        {
            GameObject txtObj = new GameObject(name, typeof(RectTransform), typeof(Text));
            txtObj.layer = layer;
            txtObj.transform.SetParent(parent, false);

            RectTransform rt = txtObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(ruleWidth, 42f);

            Text t = txtObj.GetComponent<Text>();
            t.font = font;
            t.fontSize = 23;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleLeft;
            t.color = ModTheme.CinnabarHeading;
            t.text = title;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            GameObject ruleObj = new GameObject(name + "_Rule", typeof(RectTransform), typeof(Image));
            ruleObj.layer = layer;
            ruleObj.transform.SetParent(parent, false);

            RectTransform rrt = ruleObj.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.5f, 0.5f);
            rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.pivot = new Vector2(0f, 0.5f);
            rrt.anchoredPosition = new Vector2(pos.x, pos.y - 19f);
            rrt.sizeDelta = new Vector2(ruleWidth, 1.5f);

            Image rimg = ruleObj.GetComponent<Image>();
            rimg.sprite = ModTheme.GetSolidSprite();
            rimg.color = ModTheme.GoldInner;
        }

        public static void CreateVerticalDivider(Transform parent, int layer, string name, float x, float height)
        {
            GameObject div = new GameObject(name, typeof(RectTransform), typeof(Image));
            div.layer = layer;
            div.transform.SetParent(parent, false);

            RectTransform rt = div.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, -4f);
            rt.sizeDelta = new Vector2(1.5f, height);

            Image img = div.GetComponent<Image>();
            img.sprite = ModTheme.GetSolidSprite();
            img.color = ModTheme.GoldInner;
        }

        public static GameObject CreateSegmentedRow(
            Transform parent,
            int layer,
            string rowName,
            string label,
            string[] options,
            Font font,
            Vector2 anchoredPos,
            float labelWidth,
            float buttonsTotalWidth,
            Action<int> onSelect,
            out Image[] pillBackgrounds,
            out Text[] pillTexts)
        {
            Sprite solid = ModTheme.GetSolidSprite();
            GameObject row = new GameObject(rowName, typeof(RectTransform));
            row.layer = layer;
            row.transform.SetParent(parent, false);

            RectTransform rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowRt.pivot = new Vector2(0f, 0.5f);
            rowRt.anchoredPosition = anchoredPos;
            rowRt.sizeDelta = new Vector2(labelWidth + buttonsTotalWidth + 12f, 36f);

            // Row label
            GameObject lblObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblObj.layer = layer;
            lblObj.transform.SetParent(row.transform, false);
            RectTransform lblRt = lblObj.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0f, 0.5f);
            lblRt.anchorMax = new Vector2(0f, 0.5f);
            lblRt.pivot = new Vector2(0f, 0.5f);
            lblRt.anchoredPosition = Vector2.zero;
            lblRt.sizeDelta = new Vector2(labelWidth, 34f);

            Text lblText = lblObj.GetComponent<Text>();
            lblText.font = font;
            lblText.fontSize = 19;
            lblText.alignment = TextAnchor.MiddleLeft;
            lblText.color = ModTheme.InkTextPrimary;
            lblText.text = label;
            lblText.horizontalOverflow = HorizontalWrapMode.Overflow;
            lblText.verticalOverflow = VerticalWrapMode.Overflow;
            DisableRaycasts(lblObj);

            pillBackgrounds = new Image[options.Length];
            pillTexts = new Text[options.Length];

            float gap = 6f;
            float btnWidth = (buttonsTotalWidth - gap * (options.Length - 1)) / options.Length;

            for (int i = 0; i < options.Length; i++)
            {
                int optionIndex = i;
                GameObject btnObj = new GameObject("Option_" + i, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
                btnObj.layer = layer;
                btnObj.transform.SetParent(row.transform, false);

                RectTransform brt = btnObj.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0f, 0.5f);
                brt.anchorMax = new Vector2(0f, 0.5f);
                brt.pivot = new Vector2(0f, 0.5f);
                brt.anchoredPosition = new Vector2(labelWidth + 10f + i * (btnWidth + gap), 0f);
                brt.sizeDelta = new Vector2(btnWidth, 30f);

                Image bimg = btnObj.GetComponent<Image>();
                bimg.sprite = solid;
                bimg.color = ModTheme.PillInactiveBg;
                pillBackgrounds[i] = bimg;

                Outline bout = btnObj.GetComponent<Outline>();
                bout.effectColor = ModTheme.BronzeOuter;
                bout.effectDistance = new Vector2(1f, -1f);

                Button btn = btnObj.GetComponent<Button>();
                btn.targetGraphic = bimg;
                btn.onClick.AddListener(delegate
                {
                    if (onSelect != null)
                    {
                        onSelect(optionIndex);
                    }
                });

                GameObject btxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                btxtObj.layer = layer;
                btxtObj.transform.SetParent(btnObj.transform, false);
                RectTransform btrt = btxtObj.GetComponent<RectTransform>();
                btrt.anchorMin = Vector2.zero;
                btrt.anchorMax = Vector2.one;
                btrt.offsetMin = Vector2.zero;
                btrt.offsetMax = Vector2.zero;

                Text bt = btxtObj.GetComponent<Text>();
                bt.font = font;
                bt.fontSize = 16;
                bt.alignment = TextAnchor.MiddleCenter;
                bt.color = ModTheme.ParchmentMutedText;
                bt.text = options[i];
                bt.horizontalOverflow = HorizontalWrapMode.Overflow;
                bt.verticalOverflow = VerticalWrapMode.Overflow;
                DisableRaycasts(btxtObj);
                pillTexts[i] = bt;
            }

            return row;
        }

        public static void SyncSegmentedSelection(Image[] pillBackgrounds, Text[] pillTexts, int activeIndex)
        {
            if (pillBackgrounds == null || pillTexts == null)
            {
                return;
            }

            for (int i = 0; i < pillBackgrounds.Length; i++)
            {
                bool active = (i == activeIndex);
                if (pillBackgrounds[i] != null)
                {
                    pillBackgrounds[i].color = active ? ModTheme.PillActiveBg : ModTheme.PillInactiveBg;
                }
                if (i < pillTexts.Length && pillTexts[i] != null)
                {
                    pillTexts[i].color = active ? ModTheme.IvoryText : ModTheme.ParchmentMutedText;
                    pillTexts[i].fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
                }
            }
        }

        public static void RestyleActionButton(
            Transform buttonTf,
            Vector2 anchoredPos,
            Vector2 size,
            Color fillColor,
            string labelOverride = null)
        {
            if (buttonTf == null)
            {
                return;
            }

            RectTransform rt = buttonTf as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = size;
            }

            Image img = buttonTf.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = ModTheme.GetSolidSprite();
                img.type = Image.Type.Simple;
                img.color = fillColor;
            }

            Outline outline = buttonTf.GetComponent<Outline>();
            if (outline == null)
            {
                outline = buttonTf.gameObject.AddComponent<Outline>();
            }
            outline.effectColor = ModTheme.GoldInner;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            Text[] texts = buttonTf.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text txt = texts[i];
                if (i > 0)
                {
                    txt.gameObject.SetActive(false);
                    continue;
                }

                if (!string.IsNullOrEmpty(labelOverride))
                {
                    txt.text = labelOverride;
                }
                txt.color = ModTheme.IvoryText;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.fontSize = 24;
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                txt.verticalOverflow = VerticalWrapMode.Overflow;

                Outline[] textOutlines = txt.GetComponents<Outline>();
                for (int j = 0; j < textOutlines.Length; j++)
                {
                    textOutlines[j].enabled = false;
                }

                Shadow[] textShadows = txt.GetComponents<Shadow>();
                for (int j = 0; j < textShadows.Length; j++)
                {
                    textShadows[j].enabled = false;
                }

                RectTransform trt = txt.GetComponent<RectTransform>();
                if (trt != null)
                {
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.one;
                    trt.offsetMin = Vector2.zero;
                    trt.offsetMax = Vector2.zero;
                }
            }
        }

        public static GameObject CreateLabeledSliderRow(
            Transform parent,
            int layer,
            string rowName,
            Font font,
            int fontSize,
            float sliderWidth,
            out Slider slider,
            out Text valueText,
            bool onLightSurface = false)
        {
            Sprite solid = ModTheme.GetSolidSprite();

            GameObject rowObj = new GameObject(rowName, typeof(RectTransform));
            rowObj.layer = layer;
            rowObj.transform.SetParent(parent, false);

            RectTransform rowRect = rowObj.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0.5f, 0.5f);
            rowRect.anchorMax = new Vector2(0.5f, 0.5f);
            rowRect.pivot = new Vector2(0f, 0.5f);
            rowRect.sizeDelta = new Vector2(sliderWidth + 74f, 36f);

            GameObject sliderObj = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderObj.layer = layer;
            sliderObj.transform.SetParent(rowObj.transform, false);

            RectTransform sliderRect = sliderObj.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0f, 0.5f);
            sliderRect.anchorMax = new Vector2(0f, 0.5f);
            sliderRect.pivot = new Vector2(0f, 0.5f);
            sliderRect.anchoredPosition = Vector2.zero;
            sliderRect.sizeDelta = new Vector2(sliderWidth, 24f);

            // Track background
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(Outline));
            bgObj.layer = layer;
            bgObj.transform.SetParent(sliderObj.transform, false);

            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(0f, 11f);

            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = solid;
            bgImg.color = ModTheme.TrackBackground;

            Outline bgOutline = bgObj.GetComponent<Outline>();
            bgOutline.effectColor = ModTheme.TrackBorder;
            bgOutline.effectDistance = new Vector2(1.2f, -1.2f);

            // Fill Area + Fill
            GameObject fillAreaObj = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaObj.layer = layer;
            fillAreaObj.transform.SetParent(sliderObj.transform, false);

            RectTransform fillAreaRect = fillAreaObj.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRect.anchoredPosition = Vector2.zero;
            fillAreaRect.sizeDelta = new Vector2(-4f, 9f);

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
            handleRect.sizeDelta = new Vector2(14f, 0f);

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
            GameObject pctObj = new GameObject("PercentText", typeof(RectTransform), typeof(Text));
            pctObj.layer = layer;
            pctObj.transform.SetParent(rowObj.transform, false);

            RectTransform pctRect = pctObj.GetComponent<RectTransform>();
            pctRect.anchorMin = new Vector2(0f, 0.5f);
            pctRect.anchorMax = new Vector2(0f, 0.5f);
            pctRect.pivot = new Vector2(0f, 0.5f);
            pctRect.anchoredPosition = new Vector2(sliderWidth + 10f, 0f);
            pctRect.sizeDelta = new Vector2(64f, 34f);

            valueText = pctObj.GetComponent<Text>();
            valueText.font = font;
            valueText.fontSize = fontSize;
            valueText.alignment = TextAnchor.MiddleLeft;
            valueText.color = onLightSurface ? ModTheme.InkTextPrimary : ModTheme.IvoryText;
            valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
            valueText.verticalOverflow = VerticalWrapMode.Overflow;

            if (!onLightSurface)
            {
                Outline pctOutline = pctObj.AddComponent<Outline>();
                pctOutline.effectColor = ModTheme.TextOutline;
                pctOutline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            return rowObj;
        }
    }
}
