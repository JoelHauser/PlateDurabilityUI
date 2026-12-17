using System.Collections.Generic;
using UnityEngine;

namespace PlateDurabilityUI
{
    /// <summary>
    /// Everything one <see cref="GaugeStyle"/> changes: the gauge's sizes, sprites and colours.
    /// Each is built once, on first use (its sprites are textures, so on the main thread).
    /// </summary>
    internal sealed class GaugeLook
    {
        // Layout, in UI units at Size 1.
        internal float BarWidth = 7f;
        internal float BarHeight = 20f;
        internal float BarGap = 2f;
        internal float Pad = 3f;
        internal float SoftHeight = 3f;
        internal float SoftGap = 2f;

        /// <summary>False: this style never draws slot letters, whatever "Show slot letters" says.</summary>
        internal bool Letters = true;

        internal Sprite Panel;
        internal Color PanelColor = UMath.ColorWhite;

        internal Sprite Track;
        internal Color TrackColor = UMath.ColorWhite;

        /// <summary>How far the track reaches outside the bar. Styles with no backing use it as an outline.</summary>
        internal float TrackOutset;

        /// <summary>The gap between the bar's edge and its coloured fill.</summary>
        internal float FillInset = 1f;

        /// <summary>The dashed outline of an empty slot.</summary>
        internal Color32 Dash;

        internal Color LetterColor;
        internal bool LetterBold;

        /// <summary>Clear: no shadow under the letters.</summary>
        internal Color LetterShadow = UMath.ColorClear;
        internal Vector2 ShadowOffset = new Vector2 { x = 0f, y = -1f };

        private Color32 _red;
        private Color32 _amber;
        private Color32 _green;

        private static readonly Dictionary<GaugeStyle, GaugeLook> Built = new Dictionary<GaugeStyle, GaugeLook>();

        internal Color Ramp(float fraction)
        {
            return Sprites.Blend(fraction, UMath.ToColor(_red), UMath.ToColor(_amber), UMath.ToColor(_green));
        }

        internal static GaugeLook For(GaugeStyle style)
        {
            if (!Built.TryGetValue(style, out GaugeLook look))
            {
                look = Make(style);
                Built[style] = look;
            }
            return look;
        }

        private static GaugeLook Make(GaugeStyle style)
        {
            // Softer than Classic's: on the game's grey cells, full health should be the quiet state.
            Color32 red = new Color32 { r = 196, g = 86, b = 66, a = 255 };
            Color32 amber = new Color32 { r = 206, g = 168, b = 78, a = 255 };
            Color32 green = new Color32 { r = 130, g = 160, b = 92, a = 255 };
            Color32 pale = new Color32 { r = 226, g = 222, b = 206, a = 230 };

            switch (style)
            {
                case GaugeStyle.Classic:
                    return new GaugeLook
                    {
                        Panel = Sprites.Panel,
                        Track = Sprites.Track,
                        Dash = Sprites.EmptyEdge,
                        LetterColor = UMath.ToColor(Sprites.Letter),
                        _red = Sprites.Red,
                        _amber = Sprites.Amber,
                        _green = Sprites.Green
                    };

                case GaugeStyle.Bare:
                    return new GaugeLook
                    {
                        Pad = 2f,
                        Panel = Sprites.White,
                        PanelColor = UMath.ColorClear,
                        Track = Sprites.Framed(new Color32 { r = 14, g = 15, b = 15, a = 140 }, new Color32 { r = 0, g = 0, b = 0, a = 140 }),
                        TrackOutset = 1f,
                        Dash = pale,
                        LetterColor = UMath.ToColor(new Color32 { r = 226, g = 222, b = 207, a = 255 }),
                        LetterBold = true,
                        LetterShadow = new Color { r = 0f, g = 0f, b = 0f, a = 0.75f },
                        ShadowOffset = new Vector2 { x = 1f, y = -1f },
                        _red = red,
                        _amber = amber,
                        _green = green
                    };

                case GaugeStyle.Slim:
                    return new GaugeLook
                    {
                        BarWidth = 4f,
                        BarHeight = 24f,
                        BarGap = 3f,
                        Pad = 2f,
                        SoftHeight = 2f,
                        Letters = false,
                        Panel = Sprites.White,
                        PanelColor = UMath.ColorClear,
                        Track = Sprites.Framed(new Color32 { r = 12, g = 13, b = 13, a = 153 }, new Color32 { r = 0, g = 0, b = 0, a = 128 }),
                        TrackOutset = 1f,
                        FillInset = 0f,
                        Dash = pale,
                        _red = red,
                        _amber = amber,
                        _green = green
                    };

                default:
                    return new GaugeLook
                    {
                        Panel = Sprites.Rounded(new Color32 { r = 10, g = 12, b = 12, a = 107 }),
                        Track = Sprites.White,
                        TrackColor = UMath.ToColor(new Color32 { r = 0, g = 0, b = 0, a = 97 }),
                        FillInset = 0f,
                        Dash = new Color32 { r = 220, g = 216, b = 200, a = 204 },
                        LetterColor = UMath.ToColor(new Color32 { r = 220, g = 216, b = 200, a = 255 }),
                        LetterShadow = new Color { r = 0f, g = 0f, b = 0f, a = 0.7f },
                        _red = red,
                        _amber = amber,
                        _green = green
                    };
            }
        }
    }
}
