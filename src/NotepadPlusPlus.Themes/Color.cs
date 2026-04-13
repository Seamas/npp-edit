using NotepadPlusPlus.Core;

namespace NotepadPlusPlus.Themes
{
    /// <summary>
    /// Implementation of IColor.
    /// </summary>
    public readonly struct Color : IColor
    {
        public byte R { get; }
        public byte G { get; }
        public byte B { get; }
        public byte A { get; }

        public Color(byte r, byte g, byte b, byte a = 255)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public Color(string hex)
        {
            hex = hex.TrimStart('#');
            
            if (hex.Length == 6)
            {
                R = byte.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
                G = byte.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
                B = byte.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);
                A = 255;
            }
            else if (hex.Length == 8)
            {
                A = byte.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
                R = byte.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
                G = byte.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);
                B = byte.Parse(hex.Substring(6, 2), System.Globalization.NumberStyles.HexNumber);
            }
            else
            {
                R = G = B = 0;
                A = 255;
            }
        }

        public static Color FromHex(string hex) => new(hex);
        public static Color FromRgb(byte r, byte g, byte b) => new(r, g, b);
        public static Color FromArgb(byte a, byte r, byte g, byte b) => new(r, g, b, a);

        public string ToHex()
        {
            return $"#{R:X2}{G:X2}{B:X2}";
        }

        public string ToHexWithAlpha()
        {
            return $"#{A:X2}{R:X2}{G:X2}{B:X2}";
        }

        public override string ToString() => ToHex();
    }
}
