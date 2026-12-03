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
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using MixERP.Net.Common.Helpers;
using MixERP.Net.Entities.Models.Transactions;
using MixERP.Net.WebControls.StockTransactionViewFactory.Data.Models;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        private const string sessionKey = "StockTransactionFactory";
        private const string mergeModelSessionKey = "Product";

        /// <summary>
        ///     Values read from the session during the prerender request, carried into the interactive render.
        /// </summary>
        private FormState restoredState;

        private void LoadValuesFromSession()
        {
            MergeModel sessionModel = SessionHelper.GetSessionKey<MergeModel>(mergeModelSessionKey);

            if (sessionModel == null)
            {
                return;
            }

            this.model = sessionModel;

            SetValue(this.partyCodeHidden, ToInvariantString(this.model.PartyCode));
            SetValue(this.partyCodeInputText, ToInvariantString(this.model.PartyCode));
            SetValue(this.priceTypeIdHidden, this.model.PriceTypeId.ToString(CultureInfo.InvariantCulture));
            SetValue(this.storeIdHidden, this.model.StoreId.ToString(CultureInfo.InvariantCulture));
            SetValue(this.shipperIdHidden, this.model.ShippingCompanyId.ToString(CultureInfo.InvariantCulture));
            SetValue(this.shippingAddressCodeHidden, ToInvariantString(this.model.ShippingAddressCode));
            SetValue(this.salesPersonIdHidden, this.model.SalesPersonId.ToString(CultureInfo.InvariantCulture));
            SetValue(this.referenceNumberInputText, this.model.ReferenceNumber);
            this.SetStatementReference(this.model.StatementReference);

            SessionHelper.AddSessionKey(sessionKey, this.model.View);
            SetValue(this.tranIdCollectionHidden, string.Join(",", this.model.TransactionIdCollection));
        }

        private void ClearSession()
        {
            SessionHelper.RemoveSessionKey(mergeModelSessionKey);
            SessionHelper.RemoveSessionKey(sessionKey);
        }

        private Collection<ProductDetail> GetTable()
        {
            Collection<ProductDetail> productCollection = new Collection<ProductDetail>();

            Collection<ProductDetail> stored = SessionHelper.GetSessionKey<Collection<ProductDetail>>(sessionKey);

            if (stored != null)
            {
                //Get an instance of the ProductDetailsModel collection stored in session.
                productCollection = stored;

                //Summate the collection.
                productCollection = SummateProducts(productCollection);

                //Store the summated table in session.
                SessionHelper.AddSessionKey(sessionKey, productCollection);
            }

            return productCollection;
        }

        private static Collection<ProductDetail> SummateProducts(IEnumerable<ProductDetail> productCollection)
        {
            //Create a new collection of products.
            Collection<ProductDetail> collection = new Collection<ProductDetail>();

            //Iterate through the supplied product collection.
            foreach (ProductDetail product in productCollection)
            {
                //Create a product
                ProductDetail productInCollection = null;

                if (collection.Count > 0)
                {
                    productInCollection = collection.FirstOrDefault(x => x.ItemCode == product.ItemCode && x.ItemName == product.ItemName && x.Unit == product.Unit && x.Price == product.Price && x.TaxCode == product.TaxCode);
                }

                if (productInCollection == null)
                {
                    collection.Add(product);
                }
                else
                {
                    productInCollection.Quantity += product.Quantity;
                    productInCollection.Amount += product.Amount;
                    productInCollection.Discount += product.Discount;
                    productInCollection.Subtotal += product.Subtotal;
                    productInCollection.ShippingCharge += product.ShippingCharge;
                    productInCollection.Tax += product.Tax;
                    productInCollection.Total += product.Total;
                }
            }

            return collection;
        }

        private static string ToInvariantString(string value)
        {
            // string.ToString(IFormatProvider) returns the string itself.
            return value == null ? null : value.ToString(CultureInfo.InvariantCulture);
        }

        private string PersistenceKey
        {
            get { return "MixERP.StockTransactionForm." + (this.ID ?? string.Empty); }
        }

        private void TakePersistedState()
        {
            FormState state;

            if (this.ApplicationState.TryTakeFromJson(this.PersistenceKey, out state) && state != null)
            {
                this.restoredState = state;
            }
        }

        private Task PersistState()
        {
            this.ApplicationState.PersistAsJson(this.PersistenceKey, this.CaptureState());
            return Task.CompletedTask;
        }

        private FormState CaptureState()
        {
            return new FormState
            {
                AttachmentCatalog = this.attachmentCatalog,
                PartyCodeHidden = GetValue(this.partyCodeHidden),
                PartyCodeInputText = GetValue(this.partyCodeInputText),
                PriceTypeIdHidden = GetValue(this.priceTypeIdHidden),
                ProductGridViewDataHidden = GetValue(this.productGridViewDataHidden),
                ReferenceNumberInputText = GetValue(this.referenceNumberInputText),
                SalesPersonIdHidden = GetValue(this.salesPersonIdHidden),
                ShipperIdHidden = GetValue(this.shipperIdHidden),
                ShippingAddressCodeHidden = GetValue(this.shippingAddressCodeHidden),
                StatementReference = this.statementReferenceText,
                StoreIdHidden = GetValue(this.storeIdHidden),
                TranIdCollectionHidden = GetValue(this.tranIdCollectionHidden)
            };
        }

        private void ApplyPersistedState()
        {
            FormState state = this.restoredState;

            SetValue(this.partyCodeHidden, state.PartyCodeHidden);
            SetValue(this.partyCodeInputText, state.PartyCodeInputText);
            SetValue(this.priceTypeIdHidden, state.PriceTypeIdHidden);
            SetValue(this.storeIdHidden, state.StoreIdHidden);
            SetValue(this.shipperIdHidden, state.ShipperIdHidden);
            SetValue(this.shippingAddressCodeHidden, state.ShippingAddressCodeHidden);
            SetValue(this.salesPersonIdHidden, state.SalesPersonIdHidden);
            SetValue(this.referenceNumberInputText, state.ReferenceNumberInputText);
            this.SetStatementReference(state.StatementReference);
            SetValue(this.tranIdCollectionHidden, state.TranIdCollectionHidden);
            SetValue(this.productGridViewDataHidden, state.ProductGridViewDataHidden);
        }

        /// <summary>
        ///     Form values carried from the prerender request into the interactive render
        ///     (see <see cref="Microsoft.AspNetCore.Components.PersistentComponentState" />).
        /// </summary>
        internal sealed class FormState
        {
            public string AttachmentCatalog { get; set; }
            public string PartyCodeHidden { get; set; }
            public string PartyCodeInputText { get; set; }
            public string PriceTypeIdHidden { get; set; }
            public string ProductGridViewDataHidden { get; set; }
            public string ReferenceNumberInputText { get; set; }
            public string SalesPersonIdHidden { get; set; }
            public string ShipperIdHidden { get; set; }
            public string ShippingAddressCodeHidden { get; set; }
            public string StatementReference { get; set; }
            public string StoreIdHidden { get; set; }
            public string TranIdCollectionHidden { get; set; }
        }
    }
}
