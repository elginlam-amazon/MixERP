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
using System.Globalization;
using System.IO;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Html;
using Microsoft.JSInterop;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;

namespace MixERP.Net.WebControls.PartyControl
{
    /// <summary>
    ///     Party (customer/supplier) selector with summary tabs. Usage: <c>&lt;PartyControl /&gt;</c>.
    ///     The client-side behaviour lives in the embedded PartyControl.js, which is served by
    ///     <c>MapCommonEmbeddedScripts()</c> and registered through <see cref="ClientPageRegistry" />.
    /// </summary>
    [CLSCompliant(false)]
    public sealed partial class PartyControl : ComponentBase, IDisposable
    {
        private const string ScriptResourceName = "MixERP.Net.WebControls.PartyControl.PartyControl.js";
        private const string ScriptKey = "PartyControl";

        /// <summary>
        ///     Reference to the root container element (formerly the WebForms Panel).
        /// </summary>
        public ElementReference container;

        private bool disposed;

        [Inject]
        private ClientPageRegistry Registry { get; set; }

        [Inject]
        private IJSRuntime JS { get; set; }

        protected override void OnInitialized()
        {
            this.AddScript();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender)
            {
                return;
            }

            // Interactive rendering: the markup now exists in the DOM, so execute the registered
            // script once (static rendering emits it through the layout's RenderScripts()).
            try
            {
                await this.Registry.FlushAsync(this.JS).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit was closed before the script could run; there is no page to bind to.
            }
        }

        /// <summary>
        ///     Builds the content of the root container, in the same order as the original
        ///     CreateChildControls: header, tabs, tab bodies and the three hidden fields.
        /// </summary>
        private string RenderContents()
        {
            HtmlContentBuilder content = new HtmlContentBuilder();

            content.AppendHtml(GetHeader());
            content.AppendHtml(this.GetTabs());
            this.AddTabBody(content);
            this.AddHiddenField(content, "TotalDueAmountHidden");
            this.AddHiddenField(content, "OfficeDueAmountHidden");
            this.AddHiddenField(content, "AccruedInterestHidden");

            using (StringWriter writer = new StringWriter(CultureInfo.InvariantCulture))
            {
                content.WriteTo(writer, HtmlEncoder.Default);
                return writer.ToString();
            }
        }

        private void AddScript()
        {
            JSUtility.AddJSReference(this.Registry, ScriptResourceName, ScriptKey, typeof(PartyControl));
        }

        #region IDisposable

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

            // Release the reference to the rendered root container.
            this.container = default(ElementReference);
            this.disposed = true;
        }

        #endregion
    }
}
