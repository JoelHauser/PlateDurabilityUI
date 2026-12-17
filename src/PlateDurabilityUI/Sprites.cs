using SPTushonka.Reflection.Il2Cpp;
using System.Collections.Generic;
using UnityEngine;

namespace PlateDurabilityUI
{
    /// <summary>
    /// The gauge's few sprites, drawn in code at start-up so the mod ships as one DLL. All are
    /// point-filtered: at icon size a soft edge reads as blur, and the game's own UI is crisp.
    /// </summary>
    internal static class Sprites
    {
        internal static readonly Color32 PanelFill = new Color32 { r = 6, g = 7, b = 7, a = 225 };
        internal static readonly Color32 PanelEdge = new Color32 { r = 48, g = 53, b = 49, a = 255 };
        internal static readonly Color32 TrackFill = new Color32 { r = 20, g = 23, b = 21, a = 255 };
        internal static readonly Color32 TrackEdge = new Color32 { r = 62, g = 68, b = 62, a = 255 };
        internal static readonly Color32 Wear = new Color32 { r = 92, g = 38, b = 30, a = 255 };
        internal static readonly Color32 EmptyEdge = new Color32 { r = 196, g = 192, b = 174, a = 255 };
        internal static readonly Color32 Broken = new Color32 { r = 229, g = 85, b = 61, a = 255 };
        internal static readonly Color32 Letter = new Color32 { r = 201, g = 197, b = 180, a = 255 };

        // The Classic ramp, which the tooltip numbers use in every style.
        internal static readonly Color32 Red = new Color32 { r = 229, g = 85, b = 61, a = 255 };
        internal static readonly Color32 Amber = new Color32 { r = 227, g = 178, b = 60, a = 255 };
        internal static readonly Color32 Green = new Color32 { r = 127, g = 178, b = 74, a = 255 };

        private static Sprite _white;
        private static Sprite _panel;
        private static Sprite _track;
        private static readonly Dictionary<(bool, uint, int, int), Sprite> Patterned = new Dictionary<(bool, uint, int, int), Sprite>();

        /// <summary>Plain white, for filled images tinted in code.</summary>
        internal static Sprite White => _white ? _white : _white = Framed(UMath.ToColor32(UMath.ColorWhite), UMath.ToColor32(UMath.ColorWhite));

        /// <summary>The gauge's backing: dark, a one-pixel lighter edge. Nine-sliced.</summary>
        internal static Sprite Panel => _panel ? _panel : _panel = Framed(PanelFill, PanelEdge);

        /// <summary>An empty bar: near-black, one-pixel edge. Nine-sliced.</summary>
        internal static Sprite Track => _track ? _track : _track = Framed(TrackFill, TrackEdge);

        /// <summary>
        /// A dashed outline (an empty slot) or a red-striped box (a broken plate) at an exact
        /// pixel size. Dashes do not survive nine-slice stretching, so each size gets its own.
        /// </summary>
        internal static Sprite Pattern(bool broken, Color32 dash, int width, int height)
        {
            width = UMath.Max(width, 2);
            height = UMath.Max(height, 2);
            uint rgba = ((uint)dash.r << 24) | ((uint)dash.g << 16) | ((uint)dash.b << 8) | dash.a;
            (bool, uint, int, int) key = (broken, broken ? 0u : rgba, width, height);
            if (Patterned.TryGetValue(key, out Sprite cached) && cached)
            {
                return cached;
            }

            Texture2D texture = NewTexture(width, height);
            Color32 clear = new Color32 { r = 0, g = 0, b = 0, a = 0 };
            Color32 stripe = new Color32 { r = Broken.r, g = Broken.g, b = Broken.b, a = 150 };
            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool edge = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                    Color32 c;
                    if (broken)
                    {
                        c = edge ? Broken : (((x + y) & 3) < 2 ? stripe : clear);
                    }
                    else
                    {
                        // Two on, two off, running round the outline.
                        c = edge && ((x + y) & 3) < 2 ? dash : clear;
                    }
                    pixels[y * width + x] = c;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = (Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2 { x = 0.5f, y = 0.5f }, 100f)).KeepLoaded();
            sprite.name = broken ? "PlateGauge.Broken" : "PlateGauge.Empty";
            Patterned[key] = sprite;
            return sprite;
        }

        /// <summary>A flat fill with its four corner pixels at half strength, for a slightly rounded box. Nine-sliced.</summary>
        internal static Sprite Rounded(Color32 fill)
        {
            const int size = 5;
            Texture2D texture = NewTexture(size, size);
            Color32 corner = new Color32 { r = fill.r, g = fill.g, b = fill.b, a = (byte)(fill.a / 2) };
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isCorner = (x == 0 || x == size - 1) && (y == 0 || y == size - 1);
                    pixels[y * size + x] = isCorner ? corner : fill;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = (Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2 { x = 0.5f, y = 0.5f }, 100f, 0,
                                          SpriteMeshType.FullRect, new Vector4 { x = 2, y = 2, z = 2, w = 2 })).KeepLoaded();
            sprite.name = "PlateGauge.Rounded";
            return sprite;
        }

        /// <summary>A fill with a one-pixel edge in another colour. Nine-sliced.</summary>
        internal static Sprite Framed(Color32 fill, Color32 edge)
        {
            Texture2D texture = NewTexture(3, 3);
            Color32[] pixels = new Color32[9];
            for (int i = 0; i < 9; i++)
            {
                pixels[i] = i == 4 ? fill : edge;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = (Sprite.Create(texture, new Rect(0, 0, 3, 3), new Vector2 { x = 0.5f, y = 0.5f }, 100f, 0,
                                          SpriteMeshType.FullRect, new Vector4 { x = 1, y = 1, z = 1, w = 1 })).KeepLoaded();
            sprite.name = "PlateGauge.Framed";
            return sprite;
        }

        private static Texture2D NewTexture(int width, int height)
        {
            Texture2D texture = (new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            }).KeepLoaded();
            return texture;
        }

        /// <summary>The Classic ramp. The tooltip's numbers use it whatever the gauge style.</summary>
        internal static Color Ramp(float fraction)
        {
            return Blend(fraction, UMath.ToColor(Red), UMath.ToColor(Amber), UMath.ToColor(Green));
        }

        /// <summary>
        /// Bar colour for a durability fraction: red at nothing, amber at half, green when full,
        /// blended continuously so every percent has its own shade.
        /// </summary>
        internal static Color Blend(float fraction, Color red, Color amber, Color green)
        {
            fraction = UMath.Clamp01(fraction);
            return fraction <= 0.5f
                ? UMath.Lerp(red, amber, fraction / 0.5f)
                : UMath.Lerp(amber, green, (fraction - 0.5f) / 0.5f);
        }
    }
}
