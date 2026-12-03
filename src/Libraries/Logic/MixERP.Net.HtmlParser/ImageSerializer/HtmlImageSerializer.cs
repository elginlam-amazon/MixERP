using MixERP.Net.Framework;
using MixERP.Net.i18n.Resources;
using MixERP.Net.Common;
using SkiaSharp;
using System;

namespace MixERP.Net.HtmlParser.ImageSerializer
{
    public class HtmlImageSerializer : IHtmlImageSerializer
    {
        public string TempDirectory { get; set; }
        public string Html { get; set; }
        [CLSCompliant(false)]
        public SKEncodedImageFormat ImageFormat { get; set; }
        public event EventHandler<ImageSavedEventArgs> ImageSaved;

        public void Serialize()
        {
            if (this.TempDirectory == null)
            {
                throw new MixERPException(Messages.TempDirectoryNullError);
            }

            string imagePath;

            try
            {
                imagePath = PageUtility.MapPath(this.TempDirectory + Guid.NewGuid());
            }
            catch (InvalidOperationException)
            {
                //The host has not configured the content root (legacy MapPath returned null outside a hosted app).
                imagePath = null;
            }

            if (string.IsNullOrWhiteSpace(imagePath))
            {
                throw new MixERPException(Messages.CouldNotDetermineVirtualPathError);
            }

            this.CreateImage(imagePath);
        }

        internal virtual void CreateImage(string imagePath)
        {
        }

        public void OnImageSaved(ImageSavedEventArgs e)
        {
            if (this.ImageSaved != null)
            {
                this.ImageSaved(this, e);
            }
        }
    }
}