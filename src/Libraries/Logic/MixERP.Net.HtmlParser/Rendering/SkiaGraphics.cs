using System;
using SkiaSharp;
using TheArtOfDev.HtmlRenderer.Adapters;
using TheArtOfDev.HtmlRenderer.Adapters.Entities;

namespace MixERP.Net.HtmlParser.Rendering
{
    /// <summary>
    ///     HtmlRenderer graphics adapter that draws on a SkiaSharp canvas (the WinForms adapter draws on GDI+ Graphics).
    /// </summary>
    internal sealed class SkiaGraphics : RGraphics
    {
        private readonly SKCanvas canvas;
        private bool antiAlias;

        public SkiaGraphics(SKCanvas canvas, RRect initialClip)
            : base(SkiaAdapter.Instance, initialClip)
        {
            this.canvas = canvas;
        }

        public override void PopClip()
        {
            this._clipStack.Pop();
            this.canvas.Restore();
        }

        public override void PushClip(RRect rect)
        {
            this._clipStack.Push(rect);
            this.canvas.Save();
            this.canvas.ClipRect(ToSkRect(rect));
        }

        public override void PushClipExclude(RRect rect)
        {
            this._clipStack.Push(this._clipStack.Peek());
            this.canvas.Save();
            this.canvas.ClipRect(ToSkRect(rect), SKClipOperation.Difference);
        }

        public override object SetAntiAliasSmoothingMode()
        {
            bool previous = this.antiAlias;
            this.antiAlias = true;
            return previous;
        }

        public override void ReturnPreviousSmoothingMode(object prevMode)
        {
            if (prevMode is bool)
            {
                this.antiAlias = (bool)prevMode;
            }
        }

        public override RBrush GetTextureBrush(RImage image, RRect dstRect, RPoint translateTransformLocation)
        {
            SKBitmap bitmap = ((SkiaImage)image).Bitmap;
            SKMatrix translation = SKMatrix.CreateTranslation((float)translateTransformLocation.X, (float)translateTransformLocation.Y);
            SKShader shader = SKShader.CreateBitmap(bitmap, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, translation);

            return new SkiaBrush(SKColors.Black, shader);
        }

        public override RGraphicsPath GetGraphicsPath()
        {
            return new SkiaGraphicsPath();
        }

        public override RSize MeasureString(string str, RFont font)
        {
            SkiaFont skiaFont = (SkiaFont)font;
            float width = skiaFont.Font.MeasureText(str);

            return new RSize(width, skiaFont.Height);
        }

        public override void MeasureString(string str, RFont font, double maxWidth, out int charFit, out double charFitWidth)
        {
            SkiaFont skiaFont = (SkiaFont)font;
            float measuredWidth;

            charFit = skiaFont.Font.BreakText(str, (float)maxWidth, out measuredWidth);
            charFitWidth = measuredWidth;
        }

        public override void DrawString(string str, RFont font, RColor color, RPoint point, RSize size, bool rtl)
        {
            SkiaFont skiaFont = (SkiaFont)font;

            using (SKPaint paint = this.CreatePaint())
            {
                paint.Color = SkiaAdapter.ToSkColor(color);

                float x = (float)(rtl ? point.X + size.Width : point.X);
                float baseline = (float)(point.Y + skiaFont.Ascent);

                this.canvas.DrawText(str, x, baseline, rtl ? SKTextAlign.Right : SKTextAlign.Left, skiaFont.Font, paint);
            }
        }

        public override void DrawLine(RPen pen, double x1, double y1, double x2, double y2)
        {
            using (SKPaint paint = this.CreatePaint())
            {
                ((SkiaPen)pen).Apply(paint);
                this.canvas.DrawLine((float)x1, (float)y1, (float)x2, (float)y2, paint);
            }
        }

        public override void DrawRectangle(RPen pen, double x, double y, double width, double height)
        {
            using (SKPaint paint = this.CreatePaint())
            {
                ((SkiaPen)pen).Apply(paint);
                this.canvas.DrawRect((float)x, (float)y, (float)width, (float)height, paint);
            }
        }

        public override void DrawRectangle(RBrush brush, double x, double y, double width, double height)
        {
            using (SKPaint paint = this.CreatePaint())
            {
                ((SkiaBrush)brush).Apply(paint);
                this.canvas.DrawRect((float)x, (float)y, (float)width, (float)height, paint);
            }
        }

        public override void DrawImage(RImage image, RRect destRect, RRect srcRect)
        {
            using (SKImage source = SKImage.FromBitmap(((SkiaImage)image).Bitmap))
            using (SKPaint paint = this.CreatePaint())
            {
                this.canvas.DrawImage(source, ToSkRect(srcRect), ToSkRect(destRect), new SKSamplingOptions(SKCubicResampler.Mitchell), paint);
            }
        }

        public override void DrawImage(RImage image, RRect destRect)
        {
            SKBitmap bitmap = ((SkiaImage)image).Bitmap;
            this.DrawImage(image, destRect, new RRect(0, 0, bitmap.Width, bitmap.Height));
        }

        public override void DrawPath(RPen pen, RGraphicsPath path)
        {
            using (SKPath skPath = ((SkiaGraphicsPath)path).ToPath())
            using (SKPaint paint = this.CreatePaint())
            {
                ((SkiaPen)pen).Apply(paint);
                this.canvas.DrawPath(skPath, paint);
            }
        }

        public override void DrawPath(RBrush brush, RGraphicsPath path)
        {
            using (SKPath skPath = ((SkiaGraphicsPath)path).ToPath())
            using (SKPaint paint = this.CreatePaint())
            {
                ((SkiaBrush)brush).Apply(paint);
                this.canvas.DrawPath(skPath, paint);
            }
        }

        public override void DrawPolygon(RBrush brush, RPoint[] points)
        {
            if (points == null || points.Length == 0)
            {
                return;
            }

            using (SKPathBuilder builder = new SKPathBuilder())
            {
                builder.MoveTo((float)points[0].X, (float)points[0].Y);

                for (int i = 1; i < points.Length; i++)
                {
                    builder.LineTo((float)points[i].X, (float)points[i].Y);
                }

                builder.Close();

                using (SKPath path = builder.Snapshot())
                using (SKPaint paint = this.CreatePaint())
                {
                    ((SkiaBrush)brush).Apply(paint);
                    this.canvas.DrawPath(path, paint);
                }
            }
        }

        public override void Dispose()
        {
        }

        private SKPaint CreatePaint()
        {
            return new SKPaint {IsAntialias = this.antiAlias};
        }

        private static SKRect ToSkRect(RRect rect)
        {
            return SKRect.Create((float)rect.X, (float)rect.Y, (float)rect.Width, (float)rect.Height);
        }
    }
}
