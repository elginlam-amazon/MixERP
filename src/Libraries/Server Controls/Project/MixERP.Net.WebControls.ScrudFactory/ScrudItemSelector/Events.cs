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
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using MixERP.Net.WebControls.Common;
using MixERP.Net.WebControls.ScrudFactory.Data;
using MixERP.Net.WebControls.ScrudFactory.Helpers;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudItemSelector
    {
        /// <summary>
        ///     Formerly the DataBound handler of the filter DropDownList: localizes the text of every item.
        /// </summary>
        private void FilterSelectDataBound()
        {
            if (this.filterItems == null)
            {
                return;
            }

            foreach (FilterItem item in this.filterItems)
            {
                item.Text = ScrudLocalizationHelper.GetResourceString(this.GetResourceClassName(), item.Text);
            }
        }

        private string GetResourceClassName()
        {
            if (string.IsNullOrWhiteSpace(this.ResourceClassName))
            {
                return DbConfig.GetScrudParameter(this.Catalog, "ResourceClassName");
            }

            return this.ResourceClassName;
        }

        /// <summary>Formerly Page.Request["Schema"]; read from the query string of the current location.</summary>
        private string GetSchema()
        {
            return Conversion.TryCastString(this.GetRequestValue("Schema"));
        }

        /// <summary>Formerly Page.Request["View"]; read from the query string of the current location.</summary>
        private string GetView()
        {
            return Conversion.TryCastString(this.GetRequestValue("View"));
        }

        /// <summary>
        ///     Looks up a query string value case-insensitively, like the NameValueCollection behind HttpRequest[key].
        ///     Returns null when the key is absent (as HttpRequest[key] did).
        /// </summary>
        private string GetRequestValue(string key)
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

        /// <summary>Formerly the Click handler of the GoButton postback button.</summary>
        private void GoButton_Click()
        {
            if (string.IsNullOrWhiteSpace(this.GetSchema()))
            {
                return;
            }
            if (string.IsNullOrWhiteSpace(this.GetView()))
            {
                return;
            }

            // filterSelect.SelectedItem.Value: the selected option (the first one when nothing was chosen).
            this.SetGridDataSource(FormHelper.GetTable(this.Catalog, this.GetSchema(), this.GetView(),
                this.selectedFilter, this.filterText, 10, "1"));
        }

        private void SearchGridView_RowDataBound(MixERPGridRowEventArgs e)
        {
            if (e == null)
            {
                return;
            }

            if (e.Row.RowType == MixERPGridRowType.Header)
            {
                for (int i = 1; i < e.Row.Cells.Count; i++)
                {
                    string cellText = e.Row.Cells[i].Text;

                    if (!string.IsNullOrWhiteSpace(cellText))
                    {
                        cellText =
                            ScrudLocalizationHelper.GetResourceString(this.GetResourceClassName(), cellText);
                        e.Row.Cells[i].Text = cellText;
                    }
                }
            }
        }
    }
}
