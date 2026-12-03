/********************************************************************************
Copyright (C) Binod Nepal, Mix Open Foundation (http://mixof.org).

This file is part of MixERP.

MixERP is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

MixERP is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with MixERP.  If not, see <http://www.gnu.org/licenses/>.
***********************************************************************************/

using System;
using System.IO;
using MixERP.Net.Common.Models;
using SkiaSharp;

namespace MixERP.Net.Common.Helpers
{
    /// <summary>
    ///     Image helpers on SkiaSharp (cross-platform replacement for System.Drawing / GDI+).
    /// </summary>
    [CLSCompliant(false)]
    public static class ImageHelper
    {
        public static string GetContentType(string extension)
        {
            switch (extension)
            {
                case ".bmp": return "Image/bmp";
                case ".gif": return "Image/gif";
                case ".jpg": return "Image/jpeg";
                case ".jpeg": return "Image/jpeg";
                case ".png": return "Image/png";
                default: return "text/plain";
            }
        }

        /// <summary>
        ///     Gets the encoder for the format (BMP, GIF, JPEG, PNG, WEBP), or null when no encoder exists for it
        ///     (for example ICO, which GDI+ could not save either).
        /// </summary>
        public static ImageEncoder GetEncoder(SKEncodedImageFormat format)
        {
            switch (format)
            {
                case SKEncodedImageFormat.Bmp: return new ImageEncoder(format, "image/bmp");
                case SKEncodedImageFormat.Gif: return new ImageEncoder(format, "image/gif");
                case SKEncodedImageFormat.Jpeg: return new ImageEncoder(format, "image/jpeg");
                case SKEncodedImageFormat.Png: return new ImageEncoder(format, "image/png");
                case SKEncodedImageFormat.Webp: return new ImageEncoder(format, "image/webp");
                default: return null;
            }
        }

        /// <summary>
        ///     The primary file extension of the format, upper-cased with a leading dot (".BMP", ".JPG", ".PNG", ...),
        ///     matching the first entry of the GDI+ codec FilenameExtension list.
        /// </summary>
        public static string GetFileExtension(SKEncodedImageFormat format)
        {
            switch (format)
            {
                case SKEncodedImageFormat.Bmp: return ".BMP";
                case SKEncodedImageFormat.Gif: return ".GIF";
                case SKEncodedImageFormat.Ico: return ".ICO";
                case SKEncodedImageFormat.Jpeg: return ".JPG";
                case SKEncodedImageFormat.Png: return ".PNG";
                default: return "." + format.ToString().ToUpperInvariant();
            }
        }

        public static SKEncodedImageFormat GetImageFormat(String path)
        {
            switch (Path.GetExtension(path))
            {
                case ".bmp": return SKEncodedImageFormat.Bmp;
                case ".gif": return SKEncodedImageFormat.Gif;
                case ".jpg": return SKEncodedImageFormat.Jpeg;
                case ".png": return SKEncodedImageFormat.Png;
            }
            return SKEncodedImageFormat.Jpeg;
        }

        public static byte[] GetResizedImage(SKBitmap image, int width, int height)
        {
            SKSizeI thumbnailSize = new SKSizeI(width, height);

            if (image == null)
            {
                return null;
            }

            SKSizeI imageSize = new SKSizeI(image.Width, image.Height);

            if (thumbnailSize.Width.Equals(0))
            {
                thumbnailSize.Width = imageSize.Width;
            }

            if (thumbnailSize.Height.Equals(0))
            {
                thumbnailSize.Height = imageSize.Height;
            }

            float scalingRatio = CalculateScalingRatio(imageSize, thumbnailSize);

            int scaledWidth = (int)Math.Round(imageSize.Width * scalingRatio);
            int scaledHeight = (int)Math.Round(imageSize.Height * scalingRatio);
            int scaledLeft = (thumbnailSize.Width - scaledWidth) / 2;
            int scaledTop = (thumbnailSize.Height - scaledHeight) / 2;

            // For portrait mode, adjust the vertical top of the crop area so that we get more of
            // the top area
            if (scaledWidth < scaledHeight && scaledHeight > thumbnailSize.Height)
            {
                scaledTop = (thumbnailSize.Height - scaledHeight) / 4;
            }

            SKRect cropArea = SKRect.Create(scaledLeft, scaledTop, scaledWidth, scaledHeight);

            SKImageInfo info = new SKImageInfo(thumbnailSize.Width, thumbnailSize.Height, SKColorType.Bgra8888, SKAlphaType.Premul);

            using (SKBitmap thumbnail = new SKBitmap(info))
            {
                using (SKCanvas thumbnailGraphics = new SKCanvas(thumbnail))
                {
                    thumbnailGraphics.Clear(SKColors.Transparent);

                    using (SKImage source = SKImage.FromBitmap(image))
                    {
                        using (SKPaint paint = new SKPaint { IsAntialias = true })
                        {
                            // High-quality bicubic interpolation (GDI+ InterpolationMode.HighQualityBicubic).
                            thumbnailGraphics.DrawImage(source, cropArea, new SKSamplingOptions(SKCubicResampler.Mitchell), paint);
                        }
                    }

                    thumbnailGraphics.Flush();
                }

                return Conversion.TryCastByteArray(thumbnail);
            }
        }

        private static float CalculateScalingRatio(SKSizeI originalSize, SKSizeI targetSize)
        {
            float originalAspectRatio = (float)originalSize.Width / originalSize.Height;
            float targetAspectRatio = (float)targetSize.Width / targetSize.Height;

            float scalingRatio;

            if (targetAspectRatio >= originalAspectRatio)
            {
                scalingRatio = (float)targetSize.Width / originalSize.Width;
            }
            else
            {
                scalingRatio = (float)targetSize.Height / originalSize.Height;
            }

            return scalingRatio;
        }
    }
}
