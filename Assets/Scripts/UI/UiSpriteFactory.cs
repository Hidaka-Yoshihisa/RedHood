using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Generates crisp procedural 64px UI sprites and rounded/solid panel sprites
    /// so Image.Type.Filled bars and uGUI panels never render with default skin or null sprite.
    /// </summary>
    public static class UiSpriteFactory
    {
        private static Sprite _whiteSolid;
        private static Sprite _roundedPanel;
        private static Sprite _focusOutline;
        private static Sprite _vignetteOverlay;
        private static Sprite _fistIcon;
        private static Sprite _hoodIcon;
        private static Sprite _starIcon;
        private static Sprite _gearIcon;

        public static Sprite Solid()
        {
            if (_whiteSolid != null) return _whiteSolid;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color32[16];
            for (int i = 0; i < 16; i++) cols[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(cols);
            tex.Apply();
            _whiteSolid = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            return _whiteSolid;
        }

        public static Sprite RoundedPanel()
        {
            if (_roundedPanel != null) return _roundedPanel;
            const int size = 32;
            const int radius = 6;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = x < radius ? radius - x : (x >= size - radius ? x - (size - radius - 1) : 0);
                    int dy = y < radius ? radius - y : (y >= size - radius ? y - (size - radius - 1) : 0);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = d <= radius ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _roundedPanel = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            return _roundedPanel;
        }

        /// <summary>
        /// Crisp 9-sliced rounded outline ring with transparent interior for keyboard/gamepad focus highlights.
        /// </summary>
        public static Sprite FocusOutline()
        {
            if (_focusOutline != null) return _focusOutline;
            const int size = 48;
            const int radius = 10;
            const float thickness = 4.5f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x < radius ? radius - x : (x >= size - radius ? x - (size - radius - 1) : 0f);
                    float dy = y < radius ? radius - y : (y >= size - radius ? y - (size - radius - 1) : 0f);
                    float outerD = Mathf.Sqrt(dx * dx + dy * dy);
                    bool inOuter = outerD <= radius;

                    int innerPad = Mathf.RoundToInt(thickness);
                    int iSize = size - innerPad * 2;
                    int ix = x - innerPad;
                    int iy = y - innerPad;
                    float iRad = Mathf.Max(2f, radius - thickness);
                    bool inInner = false;
                    if (ix >= 0 && ix < iSize && iy >= 0 && iy < iSize)
                    {
                        float idx = ix < iRad ? iRad - ix : (ix >= iSize - iRad ? ix - (iSize - iRad - 1) : 0f);
                        float idy = iy < iRad ? iRad - iy : (iy >= iSize - iRad ? iy - (iSize - iRad - 1) : 0f);
                        inInner = Mathf.Sqrt(idx * idx + idy * idy) <= iRad;
                    }

                    float alpha = (inOuter && !inInner) ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            _focusOutline = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
            return _focusOutline;
        }

        /// <summary>
        /// Soft radial edge-vignette texture: transparent across the inner 60% of the screen,
        /// smoothly glowing around outer borders & corners for Damage, Mikiri, and Shura Awakening frames.
        /// </summary>
        public static Sprite VignetteOverlay()
        {
            if (_vignetteOverlay != null) return _vignetteOverlay;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float radial = Mathf.Sqrt(nx * nx + ny * ny) * 0.85f;
                    float dist = Mathf.Max(edge, radial);
                    float a = Mathf.Clamp01((dist - 0.62f) / 0.38f);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _vignetteOverlay = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _vignetteOverlay;
        }

        public static Sprite FistGlyph()
        {
            if (_fistIcon != null) return _fistIcon;
            _fistIcon = DrawIcon(64, (x, y) =>
            {
                float nx = (x - 32f) / 22f;
                float ny = (y - 30f) / 20f;
                bool palm = Mathf.Abs(nx) < 0.72f && ny > -0.8f && ny < 0.45f;
                bool knuckles = Mathf.Abs(nx) < 0.78f && ny >= 0.35f && ny < 0.80f;
                return palm || knuckles;
            });
            return _fistIcon;
        }

        public static Sprite HoodGlyph()
        {
            if (_hoodIcon != null) return _hoodIcon;
            _hoodIcon = DrawIcon(64, (x, y) =>
            {
                float nx = (x - 32f) / 24f;
                float ny = (y - 26f) / 24f;
                bool cone = ny > -0.7f && ny < 0.95f && Mathf.Abs(nx) < (1f - (ny + 0.7f) * 0.52f);
                return cone;
            });
            return _hoodIcon;
        }

        public static Sprite StarGlyph()
        {
            if (_starIcon != null) return _starIcon;
            _starIcon = DrawIcon(64, (x, y) =>
            {
                float dx = x - 32f;
                float dy = y - 32f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                float limit = 16f + 9f * Mathf.Cos(a * 4f);
                return r <= limit;
            });
            return _starIcon;
        }

        /// <summary>
        /// Anti-aliased 8-tooth mechanical gear icon for Options buttons.
        /// </summary>
        public static Sprite GearGlyph()
        {
            if (_gearIcon != null) return _gearIcon;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            const float cx = 31.5f;
            const float cy = 31.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    float tooth = Mathf.Clamp(Mathf.Cos(angle * 8f) * 2.2f, -1f, 1f);
                    float outerR = 21.2f + 4.8f * tooth;
                    const float holeR = 8.8f;

                    float aOuter = Mathf.Clamp01((outerR - r) / 1.25f + 0.5f);
                    float aHole = Mathf.Clamp01((r - holeR) / 1.25f + 0.5f);
                    float a = aOuter * aHole;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _gearIcon = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _gearIcon;
        }

        static Sprite DrawIcon(int size, System.Func<int, int, bool> inside)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool hit = inside(x, y);
                    tex.SetPixel(x, y, hit ? new Color(1f, 1f, 1f, 1f) : new Color(0f, 0f, 0f, 0f));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
