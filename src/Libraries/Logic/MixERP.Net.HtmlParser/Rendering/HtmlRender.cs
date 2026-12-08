using System;
using SkiaSharp;
using TheArtOfDev.HtmlRenderer.Adapters.Entities;
using TheArtOfDev.HtmlRenderer.Core;

namespace MixERP.Net.HtmlParser.Rendering
{
    /// <summary>
    ///     Renders HTML to an image, like TheArtOfDev.HtmlRenderer.WinForms.HtmlRender.RenderToImage(html)
    ///     did on .NET Framework: the HTML uses all the width it needs (capped at 4096 pixels), the height
    ///     grows with the content and the background is white.
    /// </summary>
    internal static class HtmlRender
    {
        private const int MaxAutoWidth = 4096;

        public static SKBitmap RenderToImage(string html)
        {
            if (string.IsNullOrEmpty(html))
            {
                throw new ArgumentNullException(nameof(html));
            }

            using (HtmlContainerInt container = new HtmlContainerInt(SkiaAdapter.Instance))
            {
                container.AvoidAsyncImagesLoading = true;
                container.AvoidImagesLateLoading = true;
                container.SetHtml(html, null);

                RSize finalSize = MeasureHtml(container);
                container.MaxSize = finalSize;

                int width = Math.Max(1, (int)Math.Round(finalSize.Width));
                int height = Math.Max(1, (int)Math.Round(finalSize.Height));

                SKBitmap image = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));

                using (SKCanvas canvas = new SKCanvas(image))
                using (SkiaGraphics graphics = new SkiaGraphics(canvas, new RRect(0, 0, width, height)))
                {
                    canvas.Clear(SKColors.White);
                    container.PerformPaint(graphics);
                }

                return image;
            }
        }

        private static RSize MeasureHtml(HtmlContainerInt container)
        {
            using (SKBitmap measureSurface = new SKBitmap(1, 1))
            using (SKCanvas canvas = new SKCanvas(measureSurface))
            using (SkiaGraphics graphics = new SkiaGraphics(canvas, new RRect(0, 0, double.MaxValue, double.MaxValue)))
            {
                RSize size = HtmlRendererUtils.MeasureHtmlByRestrictions(graphics, container, RSize.Empty, RSize.Empty);

                if (size.Width > MaxAutoWidth)
                {
                    size.Width = MaxAutoWidth;
                }

                return size;
            }
        }
    }
}
