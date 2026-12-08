using System.IO;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using MixERP.Net.HtmlParser.Rendering;
using SkiaSharp;

namespace MixERP.Net.HtmlParser.ImageSerializer
{
    /// <summary>
    ///     Renders the HTML document to an image file with HtmlRenderer.
    /// </summary>
    /// <remarks>
    ///     The .NET Framework version used HtmlRenderer.WinForms (GDI+) on an STA thread. HtmlRenderer.WinForms only
    ///     ships for Windows desktop target frameworks, so the same HtmlRenderer engine (HtmlRenderer.Core) now draws
    ///     with SkiaSharp (see the Rendering folder), which needs no STA thread.
    /// </remarks>
    public sealed class HtmlRendererImageSerializer : HtmlImageSerializer
    {
        internal override void CreateImage(string imagePath)
        {
            SKEncodedImageFormat format = this.ImageFormat;
            SKEncodedImageFormat? encoder = ImageHelper.GetEncoder(format);

            if (encoder == null)
            {
                // SkiaSharp cannot encode BMP or GIF (GDI+ could): save a PNG, a lossless format every mail client shows.
                format = SKEncodedImageFormat.Png;
                encoder = format;
            }

            string path = imagePath + ImageHelper.GetFileExtension(format);

            using (SKBitmap image = HtmlRender.RenderToImage(this.Html))
            using (SKData data = image.Encode(encoder.Value, Conversion.DefaultJpegQuality))
            using (FileStream stream = File.Create(path))
            {
                data.SaveTo(stream);
            }

            this.OnImageSaved(new ImageSavedEventArgs(path));

            base.CreateImage(imagePath);
        }
    }
}
