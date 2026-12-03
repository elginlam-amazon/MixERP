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
using System.Data;

namespace MixERP.Net.WebControls.ReportEngine
{
    public partial class Report : IDisposable
    {
        private string bodyContentsLiteral;
        private string bottomSectionLiteral;
        private CommandButton closeImageButton;

        /// <summary>
        ///     CommandPanel is displayed at the top of the report.
        /// </summary>
        private List<CommandButton> commandPanel;

        private Collection<DataTable> dataTableCollection;
        private Collection<string> decimalFieldIndicesCollection;
        private bool disposed;
        private CommandButton emailImageButton;
        private CommandButton filterImageButton;
        private CommandButton goBottomImageButton;
        private CommandButton goTopImageButton;
        private List<ReportGrid> gridPlaceHolder;

        /// <summary>
        ///     The path passed to the ReportHeader component; null when <see cref="NoHeader" /> is set.
        /// </summary>
        private string header;

        private string pageTitle;
        private CommandButton printImageButton;

        private string reportHiddenValue;
        private string reportPath;
        private string reportTitleHiddenValue;
        private string reportTitleLiteral;
        private Collection<string> runningTotalFieldIndicesCollection;
        private Collection<int> runningTotalTextColumnIndexCollection;
        private string topSectionLiteral;

        public void Dispose()
        {
            if (!this.disposed)
            {
                this.Dispose(true);
                GC.SuppressFinalize(this);
            }
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            this.bodyContentsLiteral = null;
            this.bottomSectionLiteral = null;
            this.closeImageButton = null;

            if (this.commandPanel != null)
            {
                this.commandPanel.Clear();
                this.commandPanel = null;
            }

            this.DisposeDataTables();

            this.emailImageButton = null;
            this.filterImageButton = null;
            this.goBottomImageButton = null;
            this.goTopImageButton = null;

            if (this.gridPlaceHolder != null)
            {
                this.gridPlaceHolder.Clear();
                this.gridPlaceHolder = null;
            }

            this.header = null;
            this.printImageButton = null;
            this.reportHiddenValue = null;
            this.reportTitleHiddenValue = null;
            this.reportTitleLiteral = null;
            this.topSectionLiteral = null;
            this.pageTitle = null;

            this.disposed = true;
        }

        private void DisposeDataTables()
        {
            if (this.dataTableCollection != null && this.dataTableCollection.Count > 0)
            {
                for (int i = 0; i < this.dataTableCollection.Count; i++)
                {
                    if (this.dataTableCollection[i] != null)
                    {
                        this.dataTableCollection[i].Dispose();
                        this.dataTableCollection[i] = null;
                    }
                }

                this.dataTableCollection = null;
            }
        }
    }
}
