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
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        private void CreateHiddenFields(ICollection<RenderFragment> container)
        {
            HtmlContentBuilder hiddenFields = new HtmlContentBuilder();

            this.CreateItemCodeHidden(hiddenFields);
            this.CreateItemIdHidden(hiddenFields);
            this.CreateModeHidden(hiddenFields);
            this.CreatePartyCodeHidden(hiddenFields);
            this.CreatePartyIdHidden(hiddenFields);
            this.CreateProductGridViewDataHidden(hiddenFields);
            this.CreatePriceTypeIdHidden(hiddenFields);
            this.CreateTranIdCollectionHidden(hiddenFields);
            this.CreateUnitIdHidden(hiddenFields);
            this.CreateUnitNameHidden(hiddenFields);
            this.CreateStoreIdHidden(hiddenFields);
            this.CreateShipperIdHidden(hiddenFields);
            this.CreateShippingAddressCodeHidden(hiddenFields);
            this.CreateSalesPersonIdHidden(hiddenFields);

            AddContent(container, hiddenFields);
        }

        /// <summary>
        ///     The former HiddenField: always renders <c>&lt;input type="hidden" name="id" id="id" value="" /&gt;</c>.
        /// </summary>
        private static TagBuilder CreateHiddenField(string id)
        {
            TagBuilder hidden = CreateInput(id, "hidden");
            hidden.Attributes["value"] = string.Empty;
            return hidden;
        }

        private void CreateItemCodeHidden(HtmlContentBuilder container)
        {
            this.itemCodeHidden = CreateHiddenField("ItemCodeHidden");
            container.AppendHtml(this.itemCodeHidden);
        }

        private void CreateItemIdHidden(HtmlContentBuilder container)
        {
            this.itemIdHidden = CreateHiddenField("ItemIdHidden");
            container.AppendHtml(this.itemIdHidden);
        }

        private void CreateModeHidden(HtmlContentBuilder container)
        {
            this.modeHidden = CreateHiddenField("ModeHiddenField");
            container.AppendHtml(this.modeHidden);
        }

        private void CreatePartyCodeHidden(HtmlContentBuilder container)
        {
            this.partyCodeHidden = CreateHiddenField("PartyCodeHidden");
            container.AppendHtml(this.partyCodeHidden);
        }

        private void CreatePartyIdHidden(HtmlContentBuilder container)
        {
            this.partyIdHidden = CreateHiddenField("PartyIdHidden");
            container.AppendHtml(this.partyIdHidden);
        }

        private void CreateProductGridViewDataHidden(HtmlContentBuilder container)
        {
            this.productGridViewDataHidden = CreateHiddenField("ProductGridViewDataHidden");
            container.AppendHtml(this.productGridViewDataHidden);
        }

        private void CreatePriceTypeIdHidden(HtmlContentBuilder container)
        {
            this.priceTypeIdHidden = CreateHiddenField("PriceTypeIdHidden");
            container.AppendHtml(this.priceTypeIdHidden);
        }

        private void CreateTranIdCollectionHidden(HtmlContentBuilder container)
        {
            this.tranIdCollectionHidden = CreateHiddenField("TranIdCollectionHiddenField");
            container.AppendHtml(this.tranIdCollectionHidden);
        }

        private void CreateUnitIdHidden(HtmlContentBuilder container)
        {
            this.unitIdHidden = CreateHiddenField("UnitIdHidden");
            container.AppendHtml(this.unitIdHidden);
        }

        private void CreateUnitNameHidden(HtmlContentBuilder container)
        {
            this.unitNameHidden = CreateHiddenField("UnitNameHidden");
            container.AppendHtml(this.unitNameHidden);
        }

        private void CreateStoreIdHidden(HtmlContentBuilder container)
        {
            this.storeIdHidden = CreateHiddenField("StoreIdHidden");
            container.AppendHtml(this.storeIdHidden);
        }

        private void CreateShipperIdHidden(HtmlContentBuilder container)
        {
            this.shipperIdHidden = CreateHiddenField("ShipperIdHidden");
            container.AppendHtml(this.shipperIdHidden);
        }

        private void CreateShippingAddressCodeHidden(HtmlContentBuilder container)
        {
            this.shippingAddressCodeHidden = CreateHiddenField("ShippingAddressCodeHidden");
            container.AppendHtml(this.shippingAddressCodeHidden);
        }

        private void CreateSalesPersonIdHidden(HtmlContentBuilder container)
        {
            this.salesPersonIdHidden = CreateHiddenField("SalesPersonIdHidden");
            container.AppendHtml(this.salesPersonIdHidden);
        }
    }
}
