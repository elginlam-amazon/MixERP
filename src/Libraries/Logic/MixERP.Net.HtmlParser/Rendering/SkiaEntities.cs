using System;
using SkiaSharp;
using TheArtOfDev.HtmlRenderer.Adapters;
using TheArtOfDev.HtmlRenderer.Adapters.Entities;

namespace MixERP.Net.HtmlParser.Rendering
{
    internal sealed class SkiaFontFamily : RFontFamily
    {
        private readonly string name;

        public SkiaFontFamily(string name)
        {
            this.name = name;
        }

        public override string Name
        {
            get { return this.name; }
        }
    }

    /// <summary>
    ///     HtmlRenderer font sizes are in points; the image is rendered at 96 DPI, like GDI+ did.
    ///     Bold and italic come from the typeface; HtmlRenderer draws underline and strikeout itself.
    /// </summary>
    internal sealed class SkiaFont : RFont
    {
        private const float PixelsPerPoint = 96f / 72f;

        private readonly double size;
        private double whitespaceWidth = -1;

        public SkiaFont(SKTypeface typeface, double size)
        {
            this.size = size;
            this.Font = new SKFont(typeface ?? SKTypeface.Default, (float)size * PixelsPerPoint);

            SKFontMetrics metrics = this.Font.Metrics;

            // GDI text metrics: tmHeight = ascent + descent, the WinForms adapter's underline offset = ascent.
            this.Ascent = -metrics.Ascent;
            this.TextHeight = Math.Ceiling(-metrics.Ascent + metrics.Descent);
        }

        public SKFont Font { get; private set; }

        /// <summary>
        ///     Distance from the top of the text box to the baseline.
        /// </summary>
        public double Ascent { get; private set; }

        private double TextHeight { get; set; }

        public override double Size
        {
            get { return this.size; }
        }

        public override double Height
        {
            get { return this.TextHeight; }
        }

        public override double UnderlineOffset
        {
            get { return this.Ascent; }
        }

        public override double LeftPadding
        {
            get { return this.TextHeight / 6f; }
        }

        public override double GetWhitespaceWidth(RGraphics graphics)
        {
            if (this.whitespaceWidth < 0)
            {
                this.whitespaceWidth = graphics.MeasureString(" ", this).Width;
            }

            return this.whitespaceWidth;
        }
    }

    internal sealed class SkiaImage : RImage
    {
        public SkiaImage(SKBitmap bitmap)
        {
            this.Bitmap = bitmap;
        }

        public SKBitmap Bitmap { get; private set; }

        public override double Width
        {
            get { return this.Bitmap.Width; }
        }

        public override double Height
        {
            get { return this.Bitmap.Height; }
        }

        public override void Dispose()
        {
            this.Bitmap.Dispose();
        }
    }

    internal sealed class SkiaBrush : RBrush
    {
        public SkiaBrush(SKColor color, SKShader shader)
        {
            this.Color = color;
            this.Shader = shader;
        }

        public SKColor Color { get; private set; }
        public SKShader Shader { get; private set; }

        public void Apply(SKPaint paint)
        {
            paint.Style = SKPaintStyle.Fill;
            paint.Color = this.Color;
            paint.Shader = this.Shader;
        }

        public override void Dispose()
        {
            if (this.Shader != null)
            {
                this.Shader.Dispose();
            }
        }
    }

    internal sealed class SkiaPen : RPen
    {
        private RDashStyle dashStyle = RDashStyle.Solid;

        public SkiaPen(SKColor color)
        {
            this.Color = color;
            this.Width = 1;
        }

        public SKColor Color { get; private set; }

        public override double Width { get; set; }

        public override RDashStyle DashStyle
        {
            set { this.dashStyle = value; }
        }

        public void Apply(SKPaint paint)
        {
            paint.Style = SKPaintStyle.Stroke;
            paint.Color = this.Color;
            paint.StrokeWidth = (float)this.Width;
            paint.Shader = null;
            paint.PathEffect = this.CreateDashEffect();
        }

        /// <summary>
        ///     Dash patterns of GDI+ (DashStyle), in multiples of the pen width.
        /// </summary>
        private SKPathEffect CreateDashEffect()
        {
            float[] pattern;

            switch (this.dashStyle)
            {
                case RDashStyle.Dash:
                    pattern = new float[] {3, 1};
                    break;
                case RDashStyle.Dot:
                    pattern = new float[] {1, 1};
                    break;
                case RDashStyle.DashDot:
                    pattern = new float[] {3, 1, 1, 1};
                    break;
                case RDashStyle.DashDotDot:
                    pattern = new float[] {3, 1, 1, 1, 1, 1};
                    break;
                default:
                    return null;
            }

            float width = Math.Max(1f, (float)this.Width);

            for (int i = 0; i < pattern.Length; i++)
            {
                pattern[i] *= width;
            }

            return SKPathEffect.CreateDash(pattern, 0);
        }
    }

    internal sealed class SkiaGraphicsPath : RGraphicsPath
    {
        private RPoint lastPoint;

        private readonly SKPathBuilder builder = new SKPathBuilder();

        /// <summary>
        ///     Returns the path built so far; the caller disposes it.
        /// </summary>
        public SKPath ToPath()
        {
            return this.builder.Snapshot();
        }

        public override void Start(double x, double y)
        {
            this.lastPoint = new RPoint(x, y);
            this.builder.MoveTo((float)x, (float)y);
        }

        public override void LineTo(double x, double y)
        {
            this.builder.LineTo((float)x, (float)y);
            this.lastPoint = new RPoint(x, y);
        }

        public override void ArcTo(double x, double y, double size, Corner corner)
        {
            // Same arc geometry as the WinForms adapter (GraphicsPath.AddArc with a 90 degree sweep).
            float left = (float)(Math.Min(x, this.lastPoint.X) - (corner == Corner.TopRight || corner == Corner.BottomRight ? size : 0));
            float top = (float)(Math.Min(y, this.lastPoint.Y) - (corner == Corner.BottomLeft || corner == Corner.BottomRight ? size : 0));

            SKRect oval = SKRect.Create(left, top, (float)size * 2, (float)size * 2);
            this.builder.ArcTo(oval, GetStartAngle(corner), 90, false);
            this.lastPoint = new RPoint(x, y);
        }

        public override void Dispose()
        {
            this.builder.Dispose();
        }

        private static float GetStartAngle(Corner corner)
        {
            switch (corner)
            {
                case Corner.TopLeft:
                    return 180;
                case Corner.TopRight:
                    return 270;
                case Corner.BottomLeft:
                    return 90;
                case Corner.BottomRight:
                    return 0;
                default:
                    throw new ArgumentOutOfRangeException("corner");
            }
        }
    }
}
