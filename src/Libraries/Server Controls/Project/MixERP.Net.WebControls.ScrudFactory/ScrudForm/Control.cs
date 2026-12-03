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

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using Microsoft.JSInterop;
using MixERP.Net.Common;
using MixERP.Net.WebControls.ScrudFactory.Controls;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        private string imageColumn = string.Empty;

        /// <summary>The former scrudContainer Panel: true once the control tree (render state) was created.</summary>
        private bool scrudContainer;

        private string initializedSignature;
        private string loadedDescription;
        private string loadedText;
        private bool locationChangedSubscribed;
        private string lastPageQuery;
        private string lastShowQuery;

        /// <summary>The id of the control to focus after the next render (validator SetFocusOnError).</summary>
        private string pendingFocusControlId;

        /// <summary>The update panel version for which scrudInitialize() last ran.</summary>
        private int initializedUpdatePanelVersion;

        /// <summary>True when the ScrudFormScript variable block must be re-evaluated after the next render.</summary>
        private bool scriptVariablesPending;

        [Inject]
        private ClientPageRegistry Registry { get; set; }

        [Inject]
        private IJSRuntime JS { get; set; }

        [Inject]
        private NavigationManager Navigation { get; set; }

        /// <summary>
        ///     Ports CreateChildControls. The control tree is created once, and again when the data source parameters
        ///     (Catalog, TableSchema, Table, ViewSchema, View, KeyColumn, Exclude) change. Plain re-renders keep the
        ///     user's input and the panel state; server events emulate the postback lifecycle themselves.
        /// </summary>
        protected override void OnParametersSet()
        {
            string signature = string.Join("\u001F", this.Catalog, this.TableSchema, this.Table, this.ViewSchema, this.View, this.KeyColumn, this.Exclude);

            if (this.scrudContainer && string.Equals(this.initializedSignature, signature, StringComparison.Ordinal))
            {
                //The title and the description follow their parameters (they were set on every request).
                if (!string.Equals(this.loadedText, this.Text, StringComparison.Ordinal))
                {
                    this.LoadTitle();
                    this.loadedText = this.Text;
                }

                if (!string.Equals(this.loadedDescription, this.Description, StringComparison.Ordinal))
                {
                    this.AddDescription();
                    this.LoadDescription();
                    this.loadedDescription = this.Description;
                }

                return;
            }

            bool recreate = this.scrudContainer;

            this.CreateChildControls();
            this.initializedSignature = signature;

            if (recreate)
            {
                //RecreateChildControls: the new control tree replaces the update panel content.
                this.updatePanelVersion++;
            }
        }

        private void CreateChildControls()
        {
            this.Validate();

            this.LoadScrudContainer();
            this.scrudContainer = true;

            this.LoadTitle();
            this.loadedText = this.Text;

            this.LoadDescription();
            this.loadedDescription = this.Description;

            this.LoadGrid();
            this.CreatePager();
            this.InitializeScrudControl();

            this.AddGeneratorMeta();

            this.lastPageQuery = this.GetQueryStringValue("page");
            this.lastShowQuery = this.GetQueryStringValue("show");

            if (!this.locationChangedSubscribed)
            {
                this.Navigation.LocationChanged += this.Navigation_LocationChanged;
                this.locationChangedSubscribed = true;
            }

            if (this.scrudScriptAlreadyRegistered)
            {
                this.scriptVariablesPending = true;
            }
        }

        /// <summary>
        ///     PageUtility.AddMeta(Page, "generator", assembly name). The page header held it once per request; the
        ///     registry lives for the whole circuit, so it is added only once.
        /// </summary>
        private void AddGeneratorMeta()
        {
            string generator = Assembly.GetAssembly(typeof(ScrudForm)).GetName().Name;

            if (this.Registry.MetaTags.Any(meta => meta.Key == "generator" && meta.Value == generator))
            {
                return;
            }

            PageUtility.AddMeta(this.Registry, "generator", generator);
        }

        /// <summary>
        ///     The host page hooks that ASP.NET AJAX ran after each partial postback: <c>pageLoad()</c> (which wires
        ///     the item selector anchors and the colorbox links) or, when the page defines no pageLoad, the host's
        ///     end-request handler <c>initializeItemSelector()</c>.
        /// </summary>
        private const string HostPageLoadScript = "if (typeof pageLoad === 'function') { pageLoad(); } else if (typeof initializeItemSelector === 'function') { initializeItemSelector(); }";

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            try
            {
                //Interactive rendering: execute the registered scripts (ScrudFormScript, the date pickers) once per
                //circuit; static rendering emits them through the layout's RenderScripts().
                await this.Registry.FlushAsync(this.JS).ConfigureAwait(true);

                if (this.scriptVariablesPending)
                {
                    //Scrud.js was delivered earlier in this circuit: apply this instance's variables (keyColumn,
                    //customFormUrl, the report paths, date, ...) and initialize the new content.
                    this.scriptVariablesPending = false;
                    await this.JS.InvokeVoidAsync("eval", this.GetScrudScriptVariables()).ConfigureAwait(true);
                    await this.JS.InvokeVoidAsync("scrudInitialize").ConfigureAwait(true);
                    await this.JS.InvokeVoidAsync("eval", HostPageLoadScript).ConfigureAwait(true);
                    this.initializedUpdatePanelVersion = this.updatePanelVersion;
                }

                if (this.initializedUpdatePanelVersion != this.updatePanelVersion)
                {
                    //Formerly the ASP.NET AJAX end-request hook that called scrudInitialize.
                    this.initializedUpdatePanelVersion = this.updatePanelVersion;
                    await this.JS.InvokeVoidAsync("scrudInitialize").ConfigureAwait(true);

                    //ASP.NET AJAX also called the host's pageLoad() (and the host's end-request handler,
                    //initializeItemSelector()) after each partial postback: the refreshed item selector anchors
                    //are rewired to open the modal popup.
                    await this.JS.InvokeVoidAsync("eval", HostPageLoadScript).ConfigureAwait(true);
                }

                if (this.pendingFocusControlId != null)
                {
                    //Validator SetFocusOnError.
                    string id = this.pendingFocusControlId;
                    this.pendingFocusControlId = null;
                    await this.JS.InvokeVoidAsync("eval", "(function(e){if(e&&e.focus){e.focus();}})(document.getElementById(" + JsonSerializer.Serialize(id) + "));").ConfigureAwait(true);
                }
            }
            catch (JSDisconnectedException)
            {
                // The circuit was closed before the scripts could run; there is no page to bind to.
            }
            catch (InvalidOperationException)
            {
                // JS interop is not available (static rendering); the layout's RenderScripts() emits the scripts.
            }
            catch (JSException ex)
            {
                Log.Warning("ScrudFactory: a client script failed after rendering: {Message}.", ex.Message);
            }
        }

        /// <summary>
        ///     The pager anchors (?page=N) and scrudShowAll/scrudShowCompact (?show=...) change the location. When the
        ///     component survives the navigation (same page, enhanced navigation), the grid and the pager are rebound for
        ///     the new query string, as the new request did.
        /// </summary>
        private void Navigation_LocationChanged(object sender, LocationChangedEventArgs e)
        {
            if (this.disposed || !this.scrudContainer)
            {
                return;
            }

            string page = this.GetQueryStringValue("page");
            string show = this.GetQueryStringValue("show");

            if (string.Equals(page, this.lastPageQuery, StringComparison.Ordinal) && string.Equals(show, this.lastShowQuery, StringComparison.Ordinal))
            {
                return;
            }

            this.lastPageQuery = page;
            this.lastShowQuery = show;

            _ = this.InvokeAsync(async () =>
            {
                if (this.disposed)
                {
                    return;
                }

                try
                {
                    this.BindGridView();
                    this.CreatePager();
                    this.RefreshUpdatePanel();
                }
                catch (Exception ex)
                {
                    //Surface the failure like an exception of a render or an event handler (error boundary / circuit).
                    await this.DispatchExceptionAsync(ex).ConfigureAwait(true);
                }
            });
        }

        /// <summary>
        ///     The start of a server event, emulating the WebForms postback lifecycle (the FrontEnd disables ViewState):
        ///     the posted values are read from the DOM, the transient state (message label, panel styles) starts from
        ///     its created state, the form is rebuilt and the posted values restored (LoadPostData), and the grid radio
        ///     selection is captured.
        /// </summary>
        private async Task BeginPostBackAsync(Dictionary<string, string> postedValues)
        {
            if (postedValues == null)
            {
                postedValues = await this.ReadPostedValuesAsync().ConfigureAwait(true);
            }

            string selected = await this.GetSelectedValueAsync().ConfigureAwait(true);
            this.selectedRadioValue = string.IsNullOrEmpty(selected) ? null : selected;

            this.imageColumn = string.Empty;
            this.ResetMessage();
            this.gridPanelAttributeStyle = string.IsNullOrWhiteSpace(this.GetGridPanelStyle()) ? null : this.GetGridPanelStyle();
            this.formPanelStyle = "display:none;";

            string lastValue;

            if (postedValues.TryGetValue(LastValueHiddenId, out lastValue) && lastValue != null)
            {
                this.lastValueHiddenText = lastValue;
            }

            this.RebuildFormFromPostedValues(postedValues);
        }

        /// <summary>The end of a server event: the form reset, then the update panel refresh.</summary>
        private async Task EndPostBackAsync()
        {
            await this.RunResetFormAsync().ConfigureAwait(true);
            this.RefreshUpdatePanel();
        }

        /// <summary>
        ///     Runs the requested form reset in the current page through JS interop, before the refreshed update panel
        ///     is rendered (the refreshed fields then show their server values, as the reset to the server-rendered
        ///     values did). Without JS interop the ScrudFormReset startup script is registered instead.
        /// </summary>
        private async Task RunResetFormAsync()
        {
            if (!this.resetFormRequested)
            {
                return;
            }

            this.resetFormRequested = false;

            if (!await this.InvokeScriptVoidAsync("eval", ResetFormScript).ConfigureAwait(true))
            {
                PageUtility.RegisterJavascript(ScrudFormResetKey, ResetFormScript, this.Registry, true);
            }
        }

        /// <summary>
        ///     Page.Validate() / Page.IsValid replacement: runs every field validator. On failure the first invalid
        ///     control with SetFocusOnError is focused after the render.
        /// </summary>
        private bool ValidateForm()
        {
            ScrudFieldControl focusControl;
            bool valid = ScrudFormRow.ValidateRows(this.formContainer, out focusControl);

            if (!valid)
            {
                this.pendingFocusControlId = focusControl != null ? focusControl.Id : null;
                this.StateHasChanged();
            }

            return valid;
        }

        /// <summary>
        ///     Looks up a query string value of the current location case-insensitively, like the NameValueCollection
        ///     behind Request.QueryString[key]. Returns null when the key is absent.
        /// </summary>
        private string GetQueryStringValue(string key)
        {
            if (this.Navigation == null)
            {
                return null;
            }

            Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(new Uri(this.Navigation.Uri).Query);
            Dictionary<string, StringValues> lookup = new Dictionary<string, StringValues>(query, StringComparer.OrdinalIgnoreCase);

            StringValues value;

            if (lookup.TryGetValue(key, out value))
            {
                // NameValueCollection joins repeated keys with a comma; StringValues.ToString() does the same.
                return value.ToString();
            }

            return null;
        }

        /// <summary>Invokes a Scrud.js function and returns its result, or the default value when the script cannot run.</summary>
        private async Task<T> InvokeScriptAsync<T>(string identifier, params object[] args)
        {
            try
            {
                return await this.JS.InvokeAsync<T>(identifier, args).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                return default(T);
            }
            catch (JSException ex)
            {
                Log.Warning("ScrudFactory: the client function {Function} failed: {Message}.", identifier, ex.Message);
                return default(T);
            }
            catch (InvalidOperationException)
            {
                return default(T);
            }
        }

        /// <summary>
        ///     Invokes a client function that formerly ran as <c>OnClientClick="return(f());"</c>. As with the inline
        ///     handler, only an explicit <c>false</c> cancels the action; any other result (true, undefined, null) lets it
        ///     proceed. Returns false when the script could not run.
        /// </summary>
        private async Task<bool> InvokeScriptNotVetoedAsync(string identifier, params object[] args)
        {
            try
            {
                JsonElement result = await this.JS.InvokeAsync<JsonElement>(identifier, args).ConfigureAwait(true);
                return result.ValueKind != JsonValueKind.False;
            }
            catch (JSDisconnectedException)
            {
                return false;
            }
            catch (JSException ex)
            {
                Log.Warning("ScrudFactory: the client function {Function} failed: {Message}.", identifier, ex.Message);
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        /// <summary>Invokes a Scrud.js function; returns false when the script could not run.</summary>
        private async Task<bool> InvokeScriptVoidAsync(string identifier, params object[] args)
        {
            try
            {
                await this.JS.InvokeVoidAsync(identifier, args).ConfigureAwait(true);
                return true;
            }
            catch (JSDisconnectedException)
            {
                return false;
            }
            catch (JSException ex)
            {
                Log.Warning("ScrudFactory: the client function {Function} failed: {Message}.", identifier, ex.Message);
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }
    }
}
