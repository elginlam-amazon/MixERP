using SkiaSharp;
using System.Drawing.Imaging;

namespace MixERP.Net.HtmlParser.ImageSerializer
{
    /// <summary>
    ///     Maps the SkiaSharp image format exposed by the serializer API back to the GDI+ codec used to save the
    ///     rendered System.Drawing bitmaps (keeps the original GDI+ encoding and DPI metadata).
    /// </summary>
    internal static class GdiImageCodec
    {
        internal static ImageFormat ToGdiFormat(SKEncodedImageFormat format)
        {
            switch (format)
            {
                case SKEncodedImageFormat.Bmp: return ImageFormat.Bmp;
                case SKEncodedImageFormat.Gif: return ImageFormat.Gif;
                case SKEncodedImageFormat.Jpeg: return ImageFormat.Jpeg;
                case SKEncodedImageFormat.Png: return ImageFormat.Png;
                case SKEncodedImageFormat.Ico: return ImageFormat.Icon;
                default: return null;
            }
        }

        internal static ImageCodecInfo GetEncoder(SKEncodedImageFormat format)
        {
            ImageFormat gdiFormat = ToGdiFormat(format);

            if (gdiFormat == null)
            {
                return null;
            }

            ImageCodecInfo[] codecs = ImageCodecInfo.GetImageDecoders();

            foreach (ImageCodecInfo codec in codecs)
            {
                if (codec.FormatID == gdiFormat.Guid)
                {
                    return codec;
                }
            }

            return null;
        }
    }
}
