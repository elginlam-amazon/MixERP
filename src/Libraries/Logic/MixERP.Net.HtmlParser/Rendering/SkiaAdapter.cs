using System;
using System.IO;
using System.Reflection;
using SkiaSharp;
using TheArtOfDev.HtmlRenderer.Adapters;
using TheArtOfDev.HtmlRenderer.Adapters.Entities;

namespace MixERP.Net.HtmlParser.Rendering
{
    /// <summary>
    ///     HtmlRenderer platform adapter backed by SkiaSharp.
    /// </summary>
    /// <remarks>
    ///     The .NET Framework version used HtmlRenderer.WinForms, which draws with GDI+ and only ships for Windows
    ///     desktop target frameworks. This adapter plugs the same HtmlRenderer layout engine (HtmlRenderer.Core)
    ///     into SkiaSharp, the imaging library the rest of MixERP already uses, so it works on every platform.
    ///     It follows the structure of the WinForms adapter.
    /// </remarks>
    internal sealed class SkiaAdapter : RAdapter
    {
        private static readonly SkiaAdapter instance = new SkiaAdapter();

        private SkiaAdapter()
        {
            this.AddFontFamilyMapping("monospace", "Courier New");
            this.AddFontFamilyMapping("Helvetica", "Arial");

            foreach (string family in SKFontManager.Default.GetFontFamilies())
            {
                this.AddFontFamily(new SkiaFontFamily(family));
            }
        }

        public static SkiaAdapter Instance
        {
            get { return instance; }
        }

        protected override RColor GetColorInt(string colorName)
        {
            // Same lookup as System.Drawing.Color.FromName (used by the WinForms adapter): a known color name, case-insensitive.
            PropertyInfo property = typeof(System.Drawing.Color).GetProperty(colorName,
                BindingFlags.Public | BindingFlags.Static | BindingFlags.IgnoreCase);

            if (property == null || property.PropertyType != typeof(System.Drawing.Color))
            {
                return RColor.Empty;
            }

            System.Drawing.Color color = (System.Drawing.Color)property.GetValue(null, null);
            return RColor.FromArgb(color.A, color.R, color.G, color.B);
        }

        protected override RPen CreatePen(RColor color)
        {
            return new SkiaPen(ToSkColor(color));
        }

        protected override RBrush CreateSolidBrush(RColor color)
        {
            return new SkiaBrush(ToSkColor(color), null);
        }

        protected override RBrush CreateLinearGradientBrush(RRect rect, RColor color1, RColor color2, double angle)
        {
            // GDI+ LinearGradientBrush(rect, color1, color2, angle): the gradient runs through the center of the
            // rectangle at the given angle and spans the projection of the rectangle on that direction.
            double radians = angle * Math.PI / 180.0;
            double cos = Math.Cos(radians);
            double sin = Math.Sin(radians);
            double halfLength = (Math.Abs(rect.Width * cos) + Math.Abs(rect.Height * sin)) / 2.0;
            double centerX = rect.X + rect.Width / 2.0;
            double centerY = rect.Y + rect.Height / 2.0;

            SKPoint start = new SKPoint((float)(centerX - cos * halfLength), (float)(centerY - sin * halfLength));
            SKPoint end = new SKPoint((float)(centerX + cos * halfLength), (float)(centerY + sin * halfLength));

            SKShader shader = SKShader.CreateLinearGradient(start, end, new[] {ToSkColor(color1), ToSkColor(color2)},
                null, SKShaderTileMode.Clamp);

            return new SkiaBrush(SKColors.Black, shader);
        }

        protected override RImage ConvertImageInt(object image)
        {
            SKBitmap bitmap = image as SKBitmap;
            return bitmap == null ? null : new SkiaImage(bitmap);
        }

        protected override RImage ImageFromStreamInt(Stream memoryStream)
        {
            SKBitmap bitmap = SKBitmap.Decode(memoryStream);
            return bitmap == null ? null : new SkiaImage(bitmap);
        }

        protected override RFont CreateFontInt(string family, double size, RFontStyle style)
        {
            return new SkiaFont(SKTypeface.FromFamilyName(family, ToSkFontStyle(style)), size);
        }

        protected override RFont CreateFontInt(RFontFamily family, double size, RFontStyle style)
        {
            return this.CreateFontInt(family.Name, size, style);
        }

        internal static SKColor ToSkColor(RColor color)
        {
            return new SKColor(color.R, color.G, color.B, color.A);
        }

        private static SKFontStyle ToSkFontStyle(RFontStyle style)
        {
            bool bold = (style & RFontStyle.Bold) == RFontStyle.Bold;
            bool italic = (style & RFontStyle.Italic) == RFontStyle.Italic;

            return new SKFontStyle(bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal, SKFontStyleWidth.Normal,
                italic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);
        }
    }
}
