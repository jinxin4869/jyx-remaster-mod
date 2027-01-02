namespace JyxRemasterMod.Logic
{
    public struct HdSpriteRectParams
    {
        public float RectX;
        public float RectY;
        public float RectWidth;
        public float RectHeight;
        public float NormPivotX;
        public float NormPivotY;
        public float PixelsPerUnit;
    }

    /// <summary>
    /// Pure-C# coordinate mapping from a vanilla Unity packed Sprite (trimmed textureRect + textureRectOffset + pivot)
    /// onto an upscaled 2x/4x SpriteAtlasTexture with zero world-size drift and zero foot-anchor shift.
    /// </summary>
    public static class BattleSpriteRectMath
    {
        public static HdSpriteRectParams ComputeScaledSpriteParams(
            float texRectX,
            float texRectY,
            float texRectW,
            float texRectH,
            float texRectOffsetX,
            float texRectOffsetY,
            float pivotX,
            float pivotY,
            float origPixelsPerUnit,
            float scaleX,
            float scaleY,
            int hdTexWidth,
            int hdTexHeight)
        {
            float sx = texRectX * scaleX;
            float sy = texRectY * scaleY;
            float sw = texRectW * scaleX;
            float sh = texRectH * scaleY;

            if (sx < 0f) sx = 0f;
            if (sy < 0f) sy = 0f;
            if (sx + sw > hdTexWidth) sw = hdTexWidth - sx;
            if (sy + sh > hdTexHeight) sh = hdTexHeight - sy;
            if (sw < 1f) sw = 1f;
            if (sh < 1f) sh = 1f;

            float normPx = texRectW > 0.0001f ? (pivotX - texRectOffsetX) / texRectW : 0.5f;
            float normPy = texRectH > 0.0001f ? (pivotY - texRectOffsetY) / texRectH : 0.5f;

            return new HdSpriteRectParams
            {
                RectX = sx,
                RectY = sy,
                RectWidth = sw,
                RectHeight = sh,
                NormPivotX = normPx,
                NormPivotY = normPy,
                PixelsPerUnit = origPixelsPerUnit * scaleX
            };
        }
    }
}
