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

using System.Collections.Generic;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc.Rendering;
using MixERP.Net.WebControls.Common;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public sealed partial class StockTransactionForm
    {
        /// <summary>
        ///     The embedded DateTextBox component instance (@ref). Owned by the Blazor renderer.
        /// </summary>
        private DateTextBox dateTextBox;

        private bool disposed;
        private TagBuilder itemCodeHidden;
        private TagBuilder itemIdHidden;
        private TagBuilder modeHidden;
        private TagBuilder partyCodeHidden;
        private TagBuilder partyCodeInputText;
        private TagBuilder partyIdHidden;

        /// <summary>
        ///     The former PlaceHolder: the sections in render order.
        /// </summary>
        private List<RenderFragment> placeHolder;

        private TagBuilder priceTypeIdHidden;
        private TagBuilder productGridViewDataHidden;
        private TagBuilder referenceNumberInputText;
        private TagBuilder salesPersonIdHidden;
        private TagBuilder shipperIdHidden;
        private TagBuilder shippingAddressCodeHidden;
        private TagBuilder statementReferenceTextArea;

        /// <summary>
        ///     Text of the StatementReference textarea (the former HtmlTextArea.Value).
        /// </summary>
        private string statementReferenceText;

        private TagBuilder storeIdHidden;
        private TagBuilder title;
        private TagBuilder tranIdCollectionHidden;
        private TagBuilder unitIdHidden;
        private TagBuilder unitNameHidden;

        private PersistingComponentStateSubscription persistingSubscription;

        /// <summary>
        ///     Signature of the parameter values the form was last created from.
        /// </summary>
        private string parameterSignature;

        /// <summary>
        ///     True after the form was recreated for new parameter values, until the next render ran its scripts.
        /// </summary>
        private bool rebuildPending;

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

            // The DateTextBox and Attachment child components are disposed by the Blazor renderer;
            // only the reference is released here.
            this.dateTextBox = null;

            this.itemCodeHidden = null;
            this.itemIdHidden = null;
            this.modeHidden = null;
            this.partyCodeHidden = null;
            this.partyCodeInputText = null;
            this.partyIdHidden = null;
            this.priceTypeIdHidden = null;
            this.productGridViewDataHidden = null;
            this.referenceNumberInputText = null;
            this.statementReferenceTextArea = null;
            this.statementReferenceText = null;
            this.salesPersonIdHidden = null;
            this.shipperIdHidden = null;
            this.shippingAddressCodeHidden = null;
            this.storeIdHidden = null;
            this.title = null;
            this.tranIdCollectionHidden = null;
            this.unitIdHidden = null;
            this.unitNameHidden = null;
            this.placeHolder = null;
            this.restoredState = null;

            this.persistingSubscription.Dispose();

            this.disposed = true;
        }
    }
}
