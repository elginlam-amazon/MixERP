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
using System.Collections.ObjectModel;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using MixERP.Net.Common;
using MixERP.Net.WebControls.ReportEngine.Helpers;

namespace MixERP.Net.WebControls.ReportEngine
{
    /// <summary>
    ///     MixERP report engine component (formerly a WebForms CompositeControl). Markup usage:
    ///     <c>&lt;Report Path="~/Modules/.../Reports/Source/X.xml" AutoInitialize="true" Parameters="@lists" /&gt;</c>.
    ///     Imperative usage through <c>@ref</c>: <c>report.AddParameterToCollection(list); report.InitializeReport();</c>.
    ///     The markup of the former child controls is rendered by Report.razor.
    /// </summary>
    [CLSCompliant(false)]
    public partial class Report : ComponentBase
    {
        private bool attached;
        private bool autoInitialized;
        private string globalLoginId;
        private bool inLifecycle;
        private string initializedCatalog;
        private IEnumerable<Collection<KeyValuePair<string, object>>> initializedParameters;
        private string initializedPath;
        private bool metaAdded;

        /// <summary>
        ///     Parameterless constructor used by the Blazor renderer and by derived reports (e.g. WebReport).
        /// </summary>
        public Report()
        {
        }

        [Inject]
        private ClientPageRegistry Registry { get; set; }

        [Inject]
        private IJSRuntime JS { get; set; }

        /// <summary>
        ///     The signed-in user of the circuit, used to resolve {CurrentOffice.*} tokens when there is no HTTP request
        ///     (interactive rendering). Supplied by the host's cascading authentication state, when configured.
        /// </summary>
        [CascadingParameter]
        private Task<AuthenticationState> AuthenticationStateTask { get; set; }

        protected override async Task OnInitializedAsync()
        {
            this.attached = true;
            this.globalLoginId = ReportParser.GetCurrentLoginId();

            if (string.IsNullOrWhiteSpace(this.globalLoginId) && this.AuthenticationStateTask != null)
            {
                AuthenticationState state = await this.AuthenticationStateTask.ConfigureAwait(true);

                if (state != null && state.User != null && state.User.Identity != null)
                {
                    this.globalLoginId = state.User.Identity.Name;
                }
            }
        }

        /// <summary>
        ///     Ports CreateChildControls: builds the hidden fields, the command panel and the report body, registers the
        ///     generator meta tag and, when <see cref="AutoInitialize" /> is set, initializes the report. The report is
        ///     initialized again only when Path, Catalog or the supplied Parameters change.
        /// </summary>
        protected override void OnParametersSet()
        {
            this.inLifecycle = true;

            try
            {
                this.ApplyParameters();

                this.AddHiddenControls();
                this.AddCommandPanel();
                this.AddReportBody();

                if (!this.metaAdded)
                {
                    PageUtility.AddMeta(this.Registry, "generator", Assembly.GetAssembly(typeof(Report)).GetName().Name);
                    this.metaAdded = true;
                }

                if (this.AutoInitialize)
                {
                    bool changed = !this.autoInitialized ||
                                   !string.Equals(this.initializedPath, this.Path, StringComparison.Ordinal) ||
                                   !string.Equals(this.initializedCatalog, this.Catalog, StringComparison.Ordinal) ||
                                   !ReferenceEquals(this.initializedParameters, this.Parameters);

                    if (changed)
                    {
                        this.InitializeReport();
                    }
                }
            }
            finally
            {
                this.inLifecycle = false;
            }
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            try
            {
                // Interactive rendering: the report markup now exists in the DOM, so execute the scripts registered by
                // InitializeReport (embedded barcode/QR code scripts and pie charts). Each script runs only once; static
                // rendering emits them through the layout's RenderScripts().
                await this.Registry.FlushAsync(this.JS).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit was closed before the scripts could run; there is no page to bind to.
            }
        }

        private void ApplyParameters()
        {
            if (this.Parameters == null || ReferenceEquals(this.appliedParameters, this.Parameters))
            {
                return;
            }

            this.parameterCollection.Clear();

            foreach (Collection<KeyValuePair<string, object>> parameter in this.Parameters)
            {
                this.parameterCollection.Add(parameter);
            }

            this.appliedParameters = this.Parameters;
        }

        private void OnReportInitialized()
        {
            this.autoInitialized = true;
            this.initializedPath = this.Path;
            this.initializedCatalog = this.Catalog;
            this.initializedParameters = this.Parameters;

            if (this.attached && !this.inLifecycle)
            {
                // Imperative InitializeReport() call (e.g. from the host's Update button handler) after the component
                // was rendered: re-render with the new report output.
                _ = this.InvokeAsync(this.StateHasChanged);
            }
        }
    }
}
