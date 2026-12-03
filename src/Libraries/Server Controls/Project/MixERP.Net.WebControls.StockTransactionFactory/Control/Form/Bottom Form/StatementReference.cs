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

using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using MixERP.Net.Common.Helpers;
using MixERP.Net.i18n.Resources;

namespace MixERP.Net.WebControls.StockTransactionFactory
{
    public partial class StockTransactionForm
    {
        private void AddStatementReferenceField(TagBuilder container)
        {
            TagBuilder field = HtmlControlHelper.GetField();

            TagBuilder label = HtmlControlHelper.GetLabel(Titles.StatementReference, "StatementReferenceTextArea");
            field.InnerHtml.AppendHtml(label);

            this.statementReferenceTextArea = CreateTextArea("StatementReferenceTextArea");
            this.SetStatementReference(this.model.StatementReference);
            field.InnerHtml.AppendHtml(this.statementReferenceTextArea);

            container.InnerHtml.AppendHtml(field);
        }

        /// <summary>
        ///     Sets the textarea text (the former HtmlTextArea.Value; HTML-encoded on render).
        /// </summary>
        private void SetStatementReference(string value)
        {
            this.statementReferenceText = value;

            if (this.statementReferenceTextArea != null)
            {
                this.statementReferenceTextArea.InnerHtml.SetContent(value ?? string.Empty);
            }
        }
    }
}
