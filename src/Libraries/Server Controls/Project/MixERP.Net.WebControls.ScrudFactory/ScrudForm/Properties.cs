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
using MixERP.Net.Common.Models;
using System;
using System.ComponentModel;

namespace MixERP.Net.WebControls.ScrudFactory
{
    /// <summary>
    ///     Metadata-driven CRUD (SCRUD) form. Formerly a WebForms CompositeControl; now a Blazor component
    ///     (<c>ScrudForm.razor</c> + the partial class files under <c>ScrudForm/</c>). It is not sealed: the FrontEnd
    ///     <c>Scrud</c> component derives from it and assigns UserId, UserName, OfficeCode, OfficeId and Catalog in its
    ///     constructor; parameters the parent does not pass keep those values.
    /// </summary>
    [CLSCompliant(false)]
    public partial class ScrudForm : ComponentBase, IDisposable
    {
        /// <summary>
        ///     The control ID (formerly the inherited Control.ID). It is captured but not rendered, as before: the
        ///     container panel never rendered an id.
        /// </summary>
        [Parameter]
        public string ID { get; set; }

        [Parameter]
        public string AddButtonIconCssClass { get; set; }
        [Parameter]
        public string AllButtonIconCssClass { get; set; }
        [Parameter]
        public string ButtonCssClass { get; set; }
        [Parameter]
        public string CommandPanelButtonCssClass { get; set; }
        [Parameter]
        public string CommandPanelCssClass { get; set; }
        [Parameter]
        public string CompactButtonIconCssClass { get; set; }

        /// <summary>
        ///     Use this parameter to override the ScrudFactory's
        ///     default Add/Edit event implementation by redirecting to a custom url.
        ///     The edit event redirects to the custom url with the KeyColumn parameter
        ///     and the selected value appended as query string data.
        /// </summary>
        [Parameter]
        public string CustomFormUrl { get; set; }

        [Parameter]
        public string DateControlCssClass { get; set; }
        [Parameter]
        public string DeleteButtonIconCssClass { get; set; }

        /// <summary>
        ///     This property when set to true will restrict a user from adding a new row to the view.
        ///     This property could be enabled at runtime depending upon
        ///     the currently signed in user's role or authorization policy defined by the administrator.
        /// </summary>
        [Parameter]
        public bool DenyAdd { get; set; }

        /// <summary>
        ///     This property when set to true will restrict a user from deleting the selected row.
        ///     This property could be enabled at runtime depending upon
        ///     the currently signed in user's role or authorization policy defined by the administrator.
        /// </summary>
        [Parameter]
        public bool DenyDelete { get; set; }

        /// <summary>
        ///     This property when set to true will restrict a user from editing the selected row.
        ///     This property could be enabled at runtime depending upon
        ///     the currently signed in user's role or authorization policy defined by the administrator.
        /// </summary>
        [Parameter]
        public bool DenyEdit { get; set; }

        /// <summary>
        ///     Description is displayed under the form title.
        ///     Use this property if you want to provide a special hint to the user.
        /// </summary>
        [Parameter]
        public string Description { get; set; }

        [Parameter]
        public string DescriptionCssClass { get; set; }

        /// <summary>
        ///     If the table has foreign keys, set this to a comma separated list of
        ///     the name of the field or Column Expression to be displayed on the
        ///     respective DropDownList control.
        ///     <strong>About Column Expression</strong>
        ///     Expressions could be used instead of column name.
        ///     Please refer to the following MSDN articles for more information on using Expression Columns:
        ///     http://msdn.microsoft.com/en-us/library/zwxk25bd(v=vs.100).aspx
        ///     http://msdn.microsoft.com/en-us/library/system.data.datacolumn.expression(v=vs.100).aspx
        ///     <strong>Syntax</strong>
        ///     Comma separated list of [Fully qualified column]-->[display_column or expression]
        ///     as in
        ///     DisplayFields="office.users.user_id-->user_name, core.accounts.account_id-->account_number + ' (' + account_name +
        ///     ')'"
        /// </summary>
        [Parameter]
        public string DisplayFields { get; set; }

        /// <summary>
        ///     This property when set a value will enable a popup selection of foreign keys
        ///     by displaying the base tables. Set this to a comma separated list of the name of
        ///     the Database View or Database Table to be displayed on the popup window.
        ///     <strong>Syntax</strong>
        ///     Comma separated list of [Fully qualified column]-->[fully qualified PostgreSQL view]
        ///     as in
        ///     DisplayViews="office.users.user_id-->office.user_view, core.accounts.account_id-->core.account_view"
        ///     Refer to the source code of BankAccount.aspx:
        ///     https://github.com/binodnp/mixerp/blob/master/MixERP.Net.FrontEnd/Finance/Setup/BankAccounts.aspx
        /// </summary>
        [Parameter]
        public string DisplayViews { get; set; }

        [Parameter]
        public string EditButtonIconCssClass { get; set; }
        [Parameter]
        public string ErrorCssClass { get; set; }

        /// <summary>
        ///     Comma separated list of columns to exclude for CRUD operation.
        /// </summary>
        [Parameter]
        public string Exclude { get; set; }

        /// <summary>
        ///     Comma separated list of columns to exclude during the edit operation.
        /// </summary>
        [Parameter]
        public string ExcludeEdit { get; set; }

        [Parameter]
        public string FailureCssClass { get; set; }
        [Parameter]
        public string FormCssClass { get; set; }
        [Parameter]
        public string FormPanelCssClass { get; set; }
        [Parameter]
        public string GridPanelCssClass { get; set; }

        /// <summary>
        ///     Custom CSS style for grid container.
        /// </summary>
        [Parameter]
        public string GridPanelStyle { get; set; }

        /// <summary>
        ///     The outer width of grid container.
        /// </summary>
        [Parameter]
        public Unit GridPanelWidth { get; set; }

        [Parameter]
        public string GridViewAlternateRowCssClass { get; set; }
        [Parameter]
        public string GridViewCssClass { get; set; }
        [Parameter]
        public string GridViewRowCssClass { get; set; }

        /// <summary>
        ///     The full inner width of the grid.
        /// </summary>
        [Parameter]
        public Unit GridViewWidth { get; set; }

        /// <summary>
        ///     Use this parameter to override "ItemSelectorPath" key in the configuration file.
        ///     ItemSelectorPath is a page which pops up on iframe and provides
        ///     some basic search functionalities for the dropdownlist control.
        /// </summary>
        [Parameter]
        public string ItemSelectorPath { get; set; }

        [Parameter]
        public int UserId { get; set; }
        [Parameter]
        public string UserName { get; set; }
        [Parameter]
        public string OfficeCode { get; set; }
        [Parameter]
        public int OfficeId { get; set; }

        /// <summary>
        ///     The name of the primary key column.
        /// </summary>
        [Parameter]
        public string KeyColumn { get; set; }

        [Parameter]
        public string PagerCssClass { get; set; }
        [Parameter]
        public string PagerCurrentPageCssClass { get; set; }
        [Parameter]
        public string PagerPageButtonCssClass { get; set; }

        /// <summary>
        ///     Set this to override the default page size of the view, which is 10.
        /// </summary>
        [Parameter]
        public int PageSize { get; set; }

        /// <summary>Gets or sets the maximum row limit.</summary>
        /// Set this to -1 if you want to display all the rows of your database
        /// table no matter how big it is. Default value is: 1000
        /// <value>The maximum row limit.</value>
        [Parameter]
        public int MaxRowLimit { get; set; }

        [Parameter]
        public string PrintButtonIconCssClass { get; set; }

        /// <summary>
        ///     Use this parameter to override the "ResourceClassName" key in the configuration file.
        ///     ResourceClassName contains localized resource strings of database table column names.
        /// </summary>
        [Parameter]
        public string ResourceClassName { get; set; }

        [Parameter]
        public string SaveButtonCssClass { get; set; }
        [Parameter]
        public string SelectButtonIconCssClass { get; set; }

        /// <summary>
        ///     If the table has foreign keys, set this to a comma separated list of
        ///     the selected values to be displayed on the respective DropDownList control.
        /// </summary>
        [Parameter]
        public string SelectedValues { get; set; }

        [Parameter]
        public string SuccessCssClass { get; set; }


        /// <summary>
        /// The name of the database to perform CRUD operation against.
        /// </summary>
        [Parameter]
        public string Catalog { get; set; }

        /// <summary>
        ///     The name of the table to perform CRUD operation against.
        /// </summary>
        [Parameter]
        public string Table { get; set; }

        /// <summary>
        ///     The database schema container of the "Table" property of this control.
        /// </summary>
        [Parameter]
        public string TableSchema { get; set; }

        /// <summary>
        ///     The heading or title of this form.
        /// </summary>
        [Localizable(true)]
        [Parameter]
        public string Text { get; set; }

        /// <summary>
        ///     CssClass of the title label.
        /// </summary>
        [Parameter]
        public string TitleLabelCssClass { get; set; }

        /// <summary>
        ///     If the table has foreign keys, set this to override the data being populated on the
        ///     respective DropDownList control. Setting this will allow the Scrud to
        ///     fetch the data from the DisplayViews Expression Tables instead of the original parent table.
        /// </summary>
        [Parameter]
        public bool UseDisplayViewsAsParents { get; set; }

        /// <summary>
        ///     The name of the database view or table to select and display the resultset from.
        /// </summary>
        [Parameter]
        public string View { get; set; }

        /// <summary>
        ///     The database schema container of the "View" property of this control.
        /// </summary>
        [Parameter]
        public string ViewSchema { get; set; }
    }
}