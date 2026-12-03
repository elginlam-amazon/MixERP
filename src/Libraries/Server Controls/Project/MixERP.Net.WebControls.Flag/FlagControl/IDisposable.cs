using System;

namespace MixERP.Net.WebControls.Flag
{
    public partial class FlagControl : IDisposable
    {
        private bool disposed;

        public void Dispose()
        {
            if (!this.disposed)
            {
                this.Dispose(true);
            }
        }

        private void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            // The WebForms container, drop-down list and button controls are now the flag type list and the
            // selected value bound to the rendered markup.
            if (this.flagTypes != null)
            {
                this.flagTypes.Clear();
                this.flagTypes = null;
            }

            this.selectedFlagTypeValue = null;
            this.disposed = true;
        }
    }
}
