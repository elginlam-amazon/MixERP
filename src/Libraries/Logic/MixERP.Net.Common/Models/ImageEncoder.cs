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
using SkiaSharp;

namespace MixERP.Net.Common.Models
{
    /// <summary>
    ///     An image encoder for one output format (replaces the GDI+ ImageCodecInfo returned by
    ///     <see cref="Helpers.ImageHelper.GetEncoder" />). PNG, JPEG and WEBP are encoded by Skia; BMP is written
    ///     directly as an uncompressed 32-bit bitmap, as GDI+ saved 32bpp images; GIF is written as a single-frame
    ///     GIF89a with an exact palette (up to 255 colors) or the 216-color web-safe palette GDI+ used, plus a
    ///     transparent index.
    /// </summary>
    [CLSCompliant(false)]
    public sealed class ImageEncoder
    {
        /// <summary>
        ///     JPEG/WEBP quality used when none is specified (the GDI+ encoder default).
        /// </summary>
        public const int DefaultQuality = 75;

        public ImageEncoder(SKEncodedImageFormat format, string mimeType, int quality = DefaultQuality)
        {
            this.Format = format;
            this.MimeType = mimeType;
            this.Quality = quality;
        }

        public SKEncodedImageFormat Format { get; private set; }
        public string MimeType { get; private set; }
        public int Quality { get; private set; }

        public byte[] Encode(SKBitmap image)
        {
            if (image == null)
            {
                throw new ArgumentNullException(nameof(image));
            }

            using (MemoryStream ms = new MemoryStream())
            {
                this.Save(image, ms);
                return ms.ToArray();
            }
        }

        public void Save(SKBitmap image, Stream stream)
        {
            if (image == null)
            {
                throw new ArgumentNullException(nameof(image));
            }

            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            if (this.Format == SKEncodedImageFormat.Bmp)
            {
                WriteBitmap(image, stream);
                return;
            }

            if (this.Format == SKEncodedImageFormat.Gif)
            {
                GifWriter.Write(image, stream);
                return;
            }

            using (SKData data = image.Encode(this.Format, this.Quality))
            {
                if (data == null)
                {
                    throw new InvalidOperationException("The image could not be encoded as " + this.Format + ".");
                }

                data.SaveTo(stream);
            }
        }

        public void Save(SKBitmap image, string path)
        {
            using (FileStream stream = File.Create(path))
            {
                this.Save(image, stream);
            }
        }

        private static void WriteBitmap(SKBitmap image, Stream stream)
        {
            const int fileHeaderSize = 14;
            const int infoHeaderSize = 40;

            int width = image.Width;
            int height = image.Height;
            int imageSize = width * height * 4;

            using (BinaryWriter writer = new BinaryWriter(stream, System.Text.Encoding.ASCII, true))
            {
                // BITMAPFILEHEADER
                writer.Write((byte)'B');
                writer.Write((byte)'M');
                writer.Write(fileHeaderSize + infoHeaderSize + imageSize);
                writer.Write(0);
                writer.Write(fileHeaderSize + infoHeaderSize);

                // BITMAPINFOHEADER (bottom-up, 32 bpp, BI_RGB)
                writer.Write(infoHeaderSize);
                writer.Write(width);
                writer.Write(height);
                writer.Write((short)1);
                writer.Write((short)32);
                writer.Write(0);
                writer.Write(imageSize);
                writer.Write(3780);
                writer.Write(3780);
                writer.Write(0);
                writer.Write(0);

                for (int y = height - 1; y >= 0; y--)
                {
                    for (int x = 0; x < width; x++)
                    {
                        SKColor color = image.GetPixel(x, y);
                        writer.Write(color.Blue);
                        writer.Write(color.Green);
                        writer.Write(color.Red);
                        writer.Write(color.Alpha);
                    }
                }
            }
        }
    }

    /// <summary>
    ///     Minimal single-frame GIF89a encoder (LZW, 8-bit palette).
    /// </summary>
    internal static class GifWriter
    {
        private const int MaxColors = 255;

        internal static void Write(SKBitmap image, Stream stream)
        {
            int width = image.Width;
            int height = image.Height;

            byte[] indices = new byte[width * height];
            SKColor[] palette = BuildPalette(image, indices, out int transparentIndex);

            using (BinaryWriter writer = new BinaryWriter(stream, System.Text.Encoding.ASCII, true))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("GIF89a"));

                // Logical screen descriptor with a 256-entry global color table.
                writer.Write((ushort)width);
                writer.Write((ushort)height);
                writer.Write((byte)0xF7);
                writer.Write((byte)0);
                writer.Write((byte)0);

                for (int i = 0; i < 256; i++)
                {
                    SKColor color = i < palette.Length ? palette[i] : SKColors.Black;
                    writer.Write(color.Red);
                    writer.Write(color.Green);
                    writer.Write(color.Blue);
                }

                if (transparentIndex >= 0)
                {
                    // Graphic control extension: transparent color flag.
                    writer.Write((byte)0x21);
                    writer.Write((byte)0xF9);
                    writer.Write((byte)4);
                    writer.Write((byte)1);
                    writer.Write((ushort)0);
                    writer.Write((byte)transparentIndex);
                    writer.Write((byte)0);
                }

                // Image descriptor.
                writer.Write((byte)0x2C);
                writer.Write((ushort)0);
                writer.Write((ushort)0);
                writer.Write((ushort)width);
                writer.Write((ushort)height);
                writer.Write((byte)0);

                WriteLzw(writer, indices);

                writer.Write((byte)0x3B);
            }
        }

        private static SKColor[] BuildPalette(SKBitmap image, byte[] indices, out int transparentIndex)
        {
            int width = image.Width;
            int height = image.Height;
            var exact = new System.Collections.Generic.Dictionary<uint, int>();
            bool hasTransparency = false;
            bool fitsExact = true;

            for (int y = 0; y < height && fitsExact; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    SKColor color = image.GetPixel(x, y);

                    if (color.Alpha < 128)
                    {
                        hasTransparency = true;
                        continue;
                    }

                    uint rgb = (uint)((color.Red << 16) | (color.Green << 8) | color.Blue);

                    if (!exact.ContainsKey(rgb))
                    {
                        if (exact.Count == MaxColors)
                        {
                            fitsExact = false;
                            break;
                        }

                        exact.Add(rgb, exact.Count);
                    }
                }
            }

            SKColor[] palette;

            if (fitsExact)
            {
                palette = new SKColor[exact.Count + 1];

                foreach (var entry in exact)
                {
                    palette[entry.Value] = new SKColor((byte)(entry.Key >> 16), (byte)(entry.Key >> 8), (byte)entry.Key);
                }

                transparentIndex = hasTransparency ? exact.Count : -1;
            }
            else
            {
                // 6x6x6 web-safe cube (the GDI+ halftone palette) + transparent slot.
                palette = new SKColor[217];

                for (int i = 0; i < 216; i++)
                {
                    palette[i] = new SKColor((byte)(i / 36 * 51), (byte)(i / 6 % 6 * 51), (byte)(i % 6 * 51));
                }

                transparentIndex = 216;
            }

            int transparentSlot = palette.Length - 1;
            bool usedTransparent = false;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    SKColor color = image.GetPixel(x, y);
                    int index;

                    if (color.Alpha < 128)
                    {
                        index = transparentSlot;
                        usedTransparent = true;
                    }
                    else if (fitsExact)
                    {
                        index = exact[(uint)((color.Red << 16) | (color.Green << 8) | color.Blue)];
                    }
                    else
                    {
                        index = (color.Red + 25) / 51 * 36 + (color.Green + 25) / 51 * 6 + (color.Blue + 25) / 51;
                    }

                    indices[y * width + x] = (byte)index;
                }
            }

            if (!usedTransparent)
            {
                transparentIndex = -1;
            }

            return palette;
        }

        private static void WriteLzw(BinaryWriter writer, byte[] indices)
        {
            const int minCodeSize = 8;
            const int maxCodes = 4096;

            int clearCode = 1 << minCodeSize;
            int endCode = clearCode + 1;
            int codeSize = minCodeSize + 1;
            int maxCode = (1 << codeSize) - 1;
            int nextCode = endCode + 1;
            bool clearFlag = false;

            var dictionary = new System.Collections.Generic.Dictionary<int, int>();
            byte[] block = new byte[255];
            int blockLength = 0;
            int bitBuffer = 0;
            int bitCount = 0;

            writer.Write((byte)minCodeSize);

            void AddByte(byte value)
            {
                block[blockLength++] = value;

                if (blockLength == 255)
                {
                    writer.Write((byte)blockLength);
                    writer.Write(block, 0, blockLength);
                    blockLength = 0;
                }
            }

            void Output(int code)
            {
                bitBuffer |= code << bitCount;
                bitCount += codeSize;

                while (bitCount >= 8)
                {
                    AddByte((byte)(bitBuffer & 0xFF));
                    bitBuffer >>= 8;
                    bitCount -= 8;
                }

                if (nextCode > maxCode || clearFlag)
                {
                    if (clearFlag)
                    {
                        codeSize = minCodeSize + 1;
                        maxCode = (1 << codeSize) - 1;
                        clearFlag = false;
                    }
                    else if (codeSize < 12)
                    {
                        codeSize++;
                        maxCode = codeSize == 12 ? maxCodes : (1 << codeSize) - 1;
                    }
                }
            }

            Output(clearCode);

            if (indices.Length > 0)
            {
                int prefix = indices[0];

                for (int i = 1; i < indices.Length; i++)
                {
                    int suffix = indices[i];
                    int key = (prefix << 8) | suffix;

                    if (dictionary.TryGetValue(key, out int existing))
                    {
                        prefix = existing;
                        continue;
                    }

                    Output(prefix);

                    if (nextCode < maxCodes)
                    {
                        dictionary.Add(key, nextCode++);
                    }
                    else
                    {
                        dictionary.Clear();
                        nextCode = endCode + 1;
                        clearFlag = true;
                        Output(clearCode);
                    }

                    prefix = suffix;
                }

                Output(prefix);
            }

            Output(endCode);

            if (bitCount > 0)
            {
                AddByte((byte)(bitBuffer & 0xFF));
            }

            if (blockLength > 0)
            {
                writer.Write((byte)blockLength);
                writer.Write(block, 0, blockLength);
            }

            writer.Write((byte)0);
        }
    }
}
