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

namespace MixERP.Net.WebControls.TransactionChecklist
{
    public partial class TransactionChecklistForm : IDisposable
    {
        private bool disposed;

        public void Dispose()
        {
            if (!this.disposed)
            {
                this.Dispose(true);
                GC.SuppressFinalize(this);
            }
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            if (this.Navigation != null)
            {
                this.Navigation.LocationChanged -= this.Navigation_LocationChanged;
            }

            this.subTitleText = null;
            this.titleText = null;
            this.verificationText = null;
            this.verificationCssClass = null;
            this.reasonText = null;
            this.messageText = null;
            this.messageCssClass = null;
            this.attachmentUrl = null;
            this.customerReportUrl = null;
            this.glAdviceUrl = null;
            this.addNewUrl = null;
            this.receiptUrl = null;
            this.viewUrl = null;
            this.reportUrl = null;

            this.disposed = true;
        }
    }
}
