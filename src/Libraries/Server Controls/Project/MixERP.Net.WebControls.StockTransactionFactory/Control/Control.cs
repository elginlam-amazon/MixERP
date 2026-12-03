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
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.JSInterop;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    /// <summary>
    ///     Sales/Purchase stock transaction entry form. Usage:
    ///     <c>&lt;StockTransactionForm ID="..." Book="TranBook.Sales" SubBook="SubTranBook.Direct" Text="..." Catalog="@catalog" OfficeId="@officeId" /&gt;</c>.
    ///     The client-side behaviour lives in the embedded StockTransactionForm.js, served by
    ///     <c>MapCommonEmbeddedScripts()</c> and registered through <see cref="ClientPageRegistry" />.
    /// </summary>
    [CLSCompliant(false)]
    public sealed partial class StockTransactionForm : ComponentBase, IDisposable
    {
        /// <summary>
        ///     Parameterless constructor used by the Blazor renderer.
        /// </summary>
        public StockTransactionForm()
        {
        }

        [Inject]
        private ClientPageRegistry Registry { get; set; }

        [Inject]
        private IJSRuntime JS { get; set; }

        [Inject]
        private PersistentComponentState ApplicationState { get; set; }

        /// <summary>
        ///     Ports CreateChildControls in the original sequence. The sections are created here (as the former
        ///     controls were) and rendered by StockTransactionForm.razor from <see cref="placeHolder" />.
        /// </summary>
        protected override void OnInitialized()
        {
            this.TakePersistedState();
            this.persistingSubscription = this.ApplicationState.RegisterOnPersisting(this.PersistState);

            this.CreateChildControls();
        }

        /// <summary>
        ///     The original control rebuilt its children on every request from the current property values. A component
        ///     instance can receive new parameter values from its parent, so the form is recreated when one changes;
        ///     the values already loaded (from the session or the persisted state) are kept.
        /// </summary>
        protected override void OnParametersSet()
        {
            string signature = this.GetParameterSignature();

            if (this.parameterSignature != null && !string.Equals(signature, this.parameterSignature, StringComparison.Ordinal))
            {
                this.restoredState = this.CaptureState();
                this.CreateChildControls();
                this.rebuildPending = true;
            }

            this.parameterSignature = signature;
        }

        /// <summary>
        ///     Ports CreateChildControls in the original sequence. The sections are created here (as the former
        ///     controls were) and rendered by StockTransactionForm.razor from <see cref="placeHolder" />.
        /// </summary>
        private void CreateChildControls()
        {
            this.placeHolder = new List<RenderFragment>();

            this.CreateTitle(this.placeHolder);
            this.CreateTopFormPanel(this.placeHolder);

            if (this.restoredState == null)
            {
                // Every component initialization is the first (GET) render of the form; there are no
                // server postbacks, so the former "if (!Page.IsPostBack)" always holds.
                SessionHelper.RemoveSessionKey(this.ID);
            }

            this.AddStylesheet();
            this.CreateGrid(this.placeHolder);
            CreateErrorLabel(this.placeHolder);
            this.CreateAttachmentPanel(this.placeHolder);
            this.CreateBottomFormPanel(this.placeHolder);
            this.CreateHiddenFields(this.placeHolder);
            CreateErrorLabelBottom(this.placeHolder);

            this.AddJavascript();
            this.RegisterJavascript();

            if (this.restoredState != null)
            {
                // Interactive render after prerendering (or a rebuild): the session was already read and
                // cleared, so the values come from the persisted/captured state.
                this.ApplyPersistedState();
                return;
            }

            this.LoadValuesFromSession();
            this.BindGridView();
            this.ClearSession();
        }

        private string GetParameterSignature()
        {
            return string.Join("|",
                this.ID,
                this.Book.ToString(),
                this.SubBook.ToString(),
                this.Text,
                this.ShowCostCenter.ToString(),
                this.ShowPaymentTerms.ToString(),
                this.ShowPriceTypes.ToString(),
                this.ShowSalesAgents.ToString(),
                this.ShowSalesType.ToString(),
                this.ShowShippingInformation.ToString(),
                this.ShowStore.ToString(),
                this.ShowTransactionType.ToString(),
                this.VerifyStock.ToString(),
                this.OfficeId.ToString(CultureInfo.InvariantCulture),
                this.Catalog);
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender && !this.rebuildPending)
            {
                return;
            }

            this.rebuildPending = false;

            try
            {
                if (firstRender)
                {
                    // Interactive rendering: the markup now exists in the DOM, so execute the registered scripts
                    // (static rendering emits them through the layout's RenderScripts()).
                    await this.Registry.FlushAsync(this.JS).ConfigureAwait(true);
                }

                if (this.reexecuteScript)
                {
                    // The script was already delivered in this circuit (a previous form, or this form before it was
                    // recreated). Re-run it so its top-level element bindings attach to the new markup and its vars
                    // reflect this form.
                    this.reexecuteScript = false;
                    await this.JS.InvokeVoidAsync("eval", this.GetReexecuteScript()).ConfigureAwait(true);
                }
            }
            catch (JSDisconnectedException)
            {
                // The circuit was closed before the scripts could run; there is no page to bind to.
            }
        }

        /// <summary>
        ///     Adds HTML content to the placeholder (the former container.Controls.Add). The content is written
        ///     when the component renders, so values assigned afterwards (LoadValuesFromSession) are included,
        ///     exactly like the WebForms controls rendered at the end of the page lifecycle.
        /// </summary>
        private static void AddContent(ICollection<RenderFragment> container, IHtmlContent content)
        {
            container.Add(builder => builder.AddMarkupContent(0, ToHtml(content)));
        }

        private static string ToHtml(IHtmlContent content)
        {
            if (content == null)
            {
                return string.Empty;
            }

            using (StringWriter writer = new StringWriter(CultureInfo.InvariantCulture))
            {
                content.WriteTo(writer, HtmlEncoder.Default);
                return writer.ToString();
            }
        }

        /// <summary>
        ///     The former HtmlInputText/HtmlInputButton/HtmlInputCheckBox/HiddenField: renders
        ///     <c>&lt;input name="id" type="type" id="id" /&gt;</c>.
        /// </summary>
        private static TagBuilder CreateInput(string id, string type)
        {
            TagBuilder input = new TagBuilder("input");
            input.TagRenderMode = TagRenderMode.SelfClosing;
            input.Attributes["name"] = id;
            input.Attributes["type"] = type;
            input.Attributes["id"] = id;
            return input;
        }

        /// <summary>
        ///     The former HtmlSelect: renders <c>&lt;select name="id" id="id"&gt;&lt;/select&gt;</c>.
        /// </summary>
        private static TagBuilder CreateSelect(string id)
        {
            TagBuilder select = new TagBuilder("select");
            select.Attributes["name"] = id;
            select.Attributes["id"] = id;
            return select;
        }

        /// <summary>
        ///     The former HtmlTextArea: renders <c>&lt;textarea name="id" id="id"&gt;&lt;/textarea&gt;</c>.
        /// </summary>
        private static TagBuilder CreateTextArea(string id)
        {
            TagBuilder textArea = new TagBuilder("textarea");
            textArea.Attributes["name"] = id;
            textArea.Attributes["id"] = id;
            return textArea;
        }

        private static void SetValue(TagBuilder input, string value)
        {
            if (input == null)
            {
                return;
            }

            if (value == null)
            {
                string type;

                if (input.Attributes.TryGetValue("type", out type) && type == "hidden")
                {
                    // HiddenField always rendered a value attribute.
                    input.Attributes["value"] = string.Empty;
                    return;
                }

                input.Attributes.Remove("value");
                return;
            }

            input.Attributes["value"] = value;
        }

        private static string GetValue(TagBuilder input)
        {
            string value;

            if (input != null && input.Attributes.TryGetValue("value", out value))
            {
                return value;
            }

            return null;
        }
    }
}
