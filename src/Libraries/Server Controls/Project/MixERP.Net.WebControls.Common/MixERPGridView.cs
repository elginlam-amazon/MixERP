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
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace MixERP.Net.WebControls.Common
{
    /// <summary>
    ///     Data grid with the MixERP defaults ("ui striped table" class, no grid lines, localized empty text,
    ///     numeric/date formatting of auto-generated columns). Replaces the WebForms MixERPGridView (GridView).
    ///     Usage: <c>&lt;MixERPGridView ID="GridView" DataSource="@table" HtmlEncode="false" RowDataBound="OnRow" /&gt;</c>.
    /// </summary>
    [CLSCompliant(false)]
    public sealed partial class MixERPGridView : ComponentBase
    {
        private MixERPGrid grid = new MixERPGrid();
        private object boundDataSource;
        private IList<MixERPGridColumn> boundColumns;
        private string boundSignature;
        private bool bound;
        private bool raiseDataBound;

        [Parameter]
        public string ID { get; set; }

        /// <summary>The table class. Defaults to "ui striped table " (assigning a value replaces it, as before).</summary>
        [Parameter]
        public string CssClass { get; set; }

        /// <summary>HTML-encodes auto-generated string columns. <c>HtmlEncode="false"</c> replaces <c>new MixERPGridView(false)</c>.</summary>
        [Parameter]
        public bool HtmlEncode { get; set; } = true;

        [Parameter]
        public MixERPGridLines GridLines { get; set; } = MixERPGridLines.None;

        [Parameter]
        public string BorderStyle { get; set; }

        /// <summary>Text of the empty data row. Defaults to the localized "no record found".</summary>
        [Parameter]
        public string EmptyDataText { get; set; }

        [Parameter]
        public bool AutoGenerateColumns { get; set; } = true;

        [Parameter]
        public bool ShowHeader { get; set; } = true;

        [Parameter]
        public string RowCssClass { get; set; }

        [Parameter]
        public string AlternatingRowCssClass { get; set; }

        /// <summary>Explicit columns (BoundField/TemplateField equivalents), rendered before auto-generated columns.</summary>
        [Parameter]
        public IList<MixERPGridColumn> Columns { get; set; }

        /// <summary>A DataTable, DataView, DataSet (first table), IListSource or IEnumerable.</summary>
        [Parameter]
        public object DataSource { get; set; }

        [Parameter]
        public Action<MixERPGridRowEventArgs> RowCreated { get; set; }

        [Parameter]
        public Action<MixERPGridRowEventArgs> RowDataBound { get; set; }

        /// <summary>Raised after binding when there are rows and a header row (the original OnDataBound).</summary>
        [Parameter]
        public EventCallback DataBound { get; set; }

        [Parameter(CaptureUnmatchedValues = true)]
        public Dictionary<string, object> AdditionalAttributes { get; set; }

        public MixERPGridRow HeaderRow
        {
            get { return this.grid.HeaderRow; }
        }

        public IReadOnlyList<MixERPGridRow> Rows
        {
            get { return this.grid.Rows; }
        }

        /// <summary>The underlying binding engine.</summary>
        public MixERPGrid Grid
        {
            get { return this.grid; }
        }

        protected override void OnParametersSet()
        {
            string signature = string.Join("|", this.HtmlEncode, this.AutoGenerateColumns, this.ShowHeader, this.EmptyDataText, this.RowCssClass, this.AlternatingRowCssClass);

            bool rebind = !this.bound ||
                          !ReferenceEquals(this.boundDataSource, this.DataSource) ||
                          !ReferenceEquals(this.boundColumns, this.Columns) ||
                          !string.Equals(this.boundSignature, signature, StringComparison.Ordinal);

            this.ApplyPresentation();

            if (rebind)
            {
                this.boundSignature = signature;
                this.Bind();
            }
        }

        protected override async Task OnParametersSetAsync()
        {
            await this.RaiseDataBoundAsync().ConfigureAwait(true);
        }

        /// <summary>
        ///     Re-binds the current data source (the equivalent of GridView.DataBind()), e.g. after the same
        ///     DataTable instance was modified, and re-renders.
        /// </summary>
        public async Task DataBindAsync()
        {
            this.ApplyPresentation();
            this.Bind();
            this.StateHasChanged();
            await this.RaiseDataBoundAsync().ConfigureAwait(true);
        }

        private void ApplyPresentation()
        {
            this.grid.ID = this.ID;
            this.grid.GridLines = this.GridLines;
            this.grid.BorderStyle = this.BorderStyle;

            if (this.CssClass != null)
            {
                this.grid.CssClass = this.CssClass;
            }
        }

        private void Bind()
        {
            MixERPGrid next = new MixERPGrid(this.HtmlEncode)
            {
                ID = this.ID,
                GridLines = this.GridLines,
                BorderStyle = this.BorderStyle,
                AutoGenerateColumns = this.AutoGenerateColumns,
                ShowHeader = this.ShowHeader,
                RowCssClass = this.RowCssClass,
                AlternatingRowCssClass = this.AlternatingRowCssClass,
                DataSource = this.DataSource,
                RowCreated = this.RowCreated,
                RowDataBound = this.RowDataBound,
                DataBound = () => this.raiseDataBound = true
            };

            if (this.CssClass != null)
            {
                next.CssClass = this.CssClass;
            }

            if (this.EmptyDataText != null)
            {
                next.EmptyDataText = this.EmptyDataText;
            }

            if (this.Columns != null)
            {
                next.Columns = this.Columns;
            }

            next.DataBind();

            this.grid = next;
            this.boundDataSource = this.DataSource;
            this.boundColumns = this.Columns;
            this.bound = true;
        }

        private async Task RaiseDataBoundAsync()
        {
            if (!this.raiseDataBound)
            {
                return;
            }

            this.raiseDataBound = false;
            await this.DataBound.InvokeAsync().ConfigureAwait(true);
        }

        private static string CellColumnSpan(MixERPGridCell cell)
        {
            return cell.ColumnSpan > 0 ? cell.ColumnSpan.ToString(System.Globalization.CultureInfo.InvariantCulture) : null;
        }
    }
}
