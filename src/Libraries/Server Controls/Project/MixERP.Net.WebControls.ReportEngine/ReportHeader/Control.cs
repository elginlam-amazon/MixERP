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
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using MixERP.Net.Common;
using MixERP.Net.WebControls.ReportEngine.Helpers;

namespace MixERP.Net.WebControls.ReportEngine
{
    /// <summary>
    ///     Report header (formerly a WebForms CompositeControl). Usage: <c>&lt;ReportHeader Path="~/Reports/Assets/Header.html" /&gt;</c>.
    ///     When <see cref="Path" /> is empty, the "HeaderPath" report parameter is used. Nothing is rendered when the
    ///     header file does not exist. The markup is rendered by ReportHeader.razor.
    /// </summary>
    [CLSCompliant(false)]
    public partial class ReportHeader : ComponentBase, IDisposable
    {
        private bool disposed;
        private string globalLoginId;
        private string html;
        private bool valid;

        /// <summary>
        ///     The signed-in user of the circuit, used to resolve {CurrentOffice.*} tokens when there is no HTTP request
        ///     (interactive rendering). Supplied by the host's cascading authentication state, when configured.
        /// </summary>
        [CascadingParameter]
        private Task<AuthenticationState> AuthenticationStateTask { get; set; }

        public string GetHtml()
        {
            return this.html;
        }

        protected override async Task OnInitializedAsync()
        {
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
        ///     Ports the former Render override: validates the header path and prepares the header HTML.
        /// </summary>
        protected override void OnParametersSet()
        {
            this.valid = this.IsValid();

            if (!this.valid)
            {
                return;
            }

            this.PrepareReportHeader();
        }

        private string GetPath()
        {
            if (!string.IsNullOrWhiteSpace(this.Path))
            {
                return this.Path;
            }

            return Net.Common.Helpers.ConfigurationHelper.GetReportParameter("HeaderPath");
        }

        private bool IsValid()
        {
            string headerPath = this.GetPath();

            if (string.IsNullOrWhiteSpace(headerPath))
            {
                return false;
            }

            if (!File.Exists(PageUtility.MapPath(headerPath)))
            {
                return false;
            }

            return true;
        }

        private void PrepareReportHeader()
        {
            string header = File.ReadAllText(PageUtility.MapPath(this.GetPath()));
            this.html = ReportParser.ParseExpression(header, null, this.globalLoginId);
        }

        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (this.disposed)
            {
                return;
            }

            if (disposing)
            {
                this.html = null;
                this.valid = false;
            }

            this.disposed = true;
        }
    }
}
