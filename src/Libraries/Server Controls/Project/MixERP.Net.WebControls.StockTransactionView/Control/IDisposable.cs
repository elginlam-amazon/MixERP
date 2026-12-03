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
﻿
using System;
using System.Collections.Generic;
using MixERP.Net.WebControls.Common;
using MixERP.Net.WebControls.StockTransactionViewFactory.Helpers;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    /// <summary>
    ///     Component state that replaces the former child-control fields. The filter inputs, date text boxes,
    ///     error label and hidden field keep their state in the partial file of the element they belong to.
    /// </summary>
    public partial class StockTransactionView : IDisposable
    {
        private readonly Dictionary<int, GridViewColumnHelper.StockTransactionViewActionTemplate> actionTemplates =
            new Dictionary<int, GridViewColumnHelper.StockTransactionViewActionTemplate>();

        private readonly Dictionary<int, GridViewColumnHelper.StockTransactionViewSelectTemplate> selectTemplates =
            new Dictionary<int, GridViewColumnHelper.StockTransactionViewSelectTemplate>();

        private bool disposed;
        private IList<MixERPGridColumn> gridColumns;
        private object gridDataSource;
        private int gridLoadCounter;
        private MixERPGridView productViewGridView;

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

            // The WebForms child controls (grid, row templates, inputs) are now component state.
            this.ReleaseRowTemplates();

            if (this.gridColumns != null)
            {
                this.gridColumns.Clear();
                this.gridColumns = null;
            }

            this.gridDataSource = null;
            this.productViewGridView = null;
            this.disposed = true;
        }

        private void ReleaseRowTemplates()
        {
            foreach (GridViewColumnHelper.StockTransactionViewActionTemplate template in this.actionTemplates.Values)
            {
                template.Dispose();
            }

            foreach (GridViewColumnHelper.StockTransactionViewSelectTemplate template in this.selectTemplates.Values)
            {
                template.Dispose();
            }

            this.actionTemplates.Clear();
            this.selectTemplates.Clear();
        }
    }
}
