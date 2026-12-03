using SkiaSharp;
using System;

namespace MixERP.Net.HtmlParser.ImageSerializer
{
    [CLSCompliant(false)]
    public interface IHtmlImageSerializer
    {
        string TempDirectory { get; set; }

        string Html { get; set; }

        [CLSCompliant(false)]
        SKEncodedImageFormat ImageFormat { get; set; }

        event EventHandler<ImageSavedEventArgs> ImageSaved;

        void Serialize();
    }
}