using System.Drawing;

namespace TitleBarKit
{
    public sealed class TitleBarOptions
    {
        public bool DarkMode { get; set; } = true;
        public bool RoundedCorners { get; set; } = true;
        public bool AllowResize { get; set; } = true;
        public bool TrimDesignerCaption { get; set; } = true;

        public bool WireButtonClicks { get; set; } = true;
        public bool StyleButtons { get; set; } = true;
        public bool ShowBottomLine { get; set; } = false;
        public bool DimWhenInactive { get; set; } = true;

        public Color WindowBorderColor { get; set; } = Color.FromArgb(56, 56, 56);
        public Color BottomLineColor { get; set; } = Color.FromArgb(56, 56, 56);
        public Color InactiveForeColor { get; set; } = Color.FromArgb(128, 128, 128);

        public Color ButtonForeColor { get; set; } = Color.White;
        public Color ButtonHoverColor { get; set; } = Color.FromArgb(62, 62, 62);
        public Color ButtonPressedColor { get; set; } = Color.FromArgb(78, 78, 78);
        public Color CloseHoverColor { get; set; } = Color.FromArgb(232, 17, 35);
        public Color ClosePressedColor { get; set; } = Color.FromArgb(150, 40, 48);

        public Font GlyphFont { get; set; } = new Font("Segoe MDL2 Assets", 7.5f);
        public string MinimizeGlyph { get; set; } = "\uE921";
        public string MaximizeGlyph { get; set; } = "\uE922";
        public string RestoreGlyph { get; set; } = "\uE923";
        public string CloseGlyph { get; set; } = "\uE8BB";

        public Image MaximizeImage { get; set; }
        public Image RestoreImage { get; set; }
    }
}

// source by l8z4
