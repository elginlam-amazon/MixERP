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
using Microsoft.JSInterop;
using MixERP.Net.Framework;
using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.ScrudFactory.Controls;
using MixERP.Net.WebControls.ScrudFactory.Data;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        /// <summary>
        ///     Formerly <c>public event EventHandler SaveButtonClick</c>. When a delegate is assigned, it replaces the
        ///     built-in save (insert/update) of the Save button, after the form was validated.
        /// </summary>
        [Parameter]
        public EventCallback<EventArgs> SaveButtonClick { get; set; }

        /// <summary>
        ///     Formerly <c>public event EventHandler UseButtonClick</c>. When a delegate is assigned, it replaces the
        ///     built-in save of the Use button (modal forms), after the form was validated.
        /// </summary>
        [Parameter]
        public EventCallback<EventArgs> UseButtonClick { get; set; }

        /// <summary>
        ///     Runs a server event (former postback handler). An exception that is not handled by the event itself
        ///     (anything other than a MixERPException, e.g. the InvalidUserId check or a database failure) was shown on
        ///     the client by the ASP.NET AJAX partial postback while the page stayed usable. Here it is logged and shown
        ///     in the form's message label (id ScrudError) instead of terminating the Blazor circuit.
        /// </summary>
        private async Task RunServerEventAsync(Func<Task> serverEvent)
        {
            try
            {
                await serverEvent().ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                //The circuit is gone; there is no page to update.
            }
            catch (Exception ex)
            {
                Log.Error(ex, "ScrudFactory: an unhandled exception occurred while processing a server event.");

                MixERPException mixerpException = ex as MixERPException ?? new MixERPException(ex.Message, ex);
                this.DisplayError(mixerpException);
                this.RefreshUpdatePanel();
            }
        }

        private async Task CancelButton_Click()
        {
            //Formerly OnClientClick = "$('#FormPanel').hide(500); $('#GridPanel').show(500);". CausesValidation = false.
            await this.InvokeScriptVoidAsync("eval", CancelButtonOnClientClick).ConfigureAwait(true);

            await this.BeginPostBackAsync(null).ConfigureAwait(true);

            //Clear the form.
            this.ReleaseFormContainer();

            //Clear grid selection.
            await this.ClearSelectedValueAsync().ConfigureAwait(true);

            //Load the form again.
            using (DataTable table = new DataTable())
            {
                table.Locale = Thread.CurrentThread.CurrentCulture;
                this.LoadForm(this.formContainer, table);
            }

            await this.EndPostBackAsync().ConfigureAwait(true);
        }

        /// <summary>
        ///     The click of a hidden Edit/Delete postback button. Its former OnClientClick,
        ///     <c>return(scrudConfirmAction());</c>, runs first: the server action is raised only when it returns true.
        /// </summary>
        private async Task CommandPanelButton_Click(CommandPanel panel, ScrudCommandButtonModel button)
        {
            if (panel == null || button == null)
            {
                return;
            }

            if (!await this.InvokeScriptNotVetoedAsync("scrudConfirmAction").ConfigureAwait(true))
            {
                return;
            }

            switch (button.Kind)
            {
                case ScrudCommandButtonKind.HiddenEditButton:
                    await panel.RaiseEditButtonClick(EventArgs.Empty).ConfigureAwait(true);
                    break;
                case ScrudCommandButtonKind.HiddenDeleteButton:
                    await panel.RaiseDeleteButtonClick(EventArgs.Empty).ConfigureAwait(true);
                    break;
            }
        }

        private async Task DeleteButton_Click(object sender, EventArgs e)
        {
            await this.BeginPostBackAsync(null).ConfigureAwait(true);

            string id = await this.GetSelectedValueAsync().ConfigureAwait(true);

            if (string.IsNullOrWhiteSpace(id))
            {
                await this.EndPostBackAsync().ConfigureAwait(true);
                return;
            }

            try
            {
                if (this.DenyDelete)
                {
                    throw new MixERPException(Titles.AccessIsDenied);
                }

                if (FormHelper.DeleteRecord(this.Catalog, this.TableSchema, this.Table, this.KeyColumn, id))
                {
                    //Refresh the grid.
                    this.BindGridView();
                    this.DisplaySuccess();
                }
            }
            catch (MixERPException ex)
            {
                this.DisplayError(ex);
            }

            await this.EndPostBackAsync().ConfigureAwait(true);
        }

        private async Task EditButton_Click(object sender, EventArgs e)
        {
            await this.BeginPostBackAsync(null).ConfigureAwait(true);

            string id = await this.GetSelectedValueAsync().ConfigureAwait(true);

            if (string.IsNullOrWhiteSpace(id))
            {
                await this.EndPostBackAsync().ConfigureAwait(true);
                return;
            }

            using (DataTable table = FormHelper.GetTable(this.Catalog, this.TableSchema, this.Table, this.KeyColumn, id, this.KeyColumn))
            {
                if (table.Rows.Count.Equals(1))
                {
                    //Clear the form container.
                    this.ReleaseFormContainer();

                    //Load the form again in the container with values
                    //retrieved from database.
                    this.LoadForm(this.formContainer, table, true);
                    this.gridPanelAttributeStyle = "display:none;";
                    this.formPanelStyle = "display:block;";
                }
            }

            await this.EndPostBackAsync().ConfigureAwait(true);
        }

        // ReSharper disable once UnusedParameter.Local
        private async Task Save(bool closeForm)
        {
            int userId = this.UserId;

            if (userId <= 0)
            {
                throw new InvalidOperationException(Errors.InvalidUserId);
            }

            Collection<KeyValuePair<string, object>> list = await this.GetFormCollection(true).ConfigureAwait(true);
            string id = await this.GetSelectedValueAsync().ConfigureAwait(true);

            this.lastValueHiddenText = id;

            if (string.IsNullOrWhiteSpace(id))
            {
                try
                {
                    if (this.DenyAdd)
                    {
                        throw new MixERPException(Titles.AccessIsDenied);
                    }

                    long lastValue = FormHelper.InsertRecord(this.Catalog, userId, this.TableSchema, this.Table, this.KeyColumn, list, this.imageColumn);

                    if (lastValue > 0)
                    {
                        this.lastValueHiddenText = lastValue.ToString(CultureInfo.InvariantCulture);
                        //Clear the form container.
                        this.ReleaseFormContainer();

                        using (DataTable table = new DataTable())
                        {
                            //Load the form again.
                            this.LoadForm(this.formContainer, table);
                        }

                        string returnUrl = this.GetQueryStringValue("ReturnUrl");

                        if (returnUrl != null)
                        {
                            //Formerly Response.Redirect(ReturnUrl). Only a local URL is followed (open redirect hardening).
                            if (this.IsLocalReturnUrl(returnUrl))
                            {
                                this.Navigation.NavigateTo(GetNavigableReturnUrl(returnUrl), true);
                                return;
                            }

                            Log.Warning("ScrudFactory: the ReturnUrl {ReturnUrl} is not a local URL and was ignored.", returnUrl);
                        }

                        //Refresh the grid.
                        this.BindGridView();
                        this.DisplaySuccess();
                    }
                }
                catch (MixERPException ex)
                {
                    this.DisplayError(ex);
                }
            }
            else
            {
                try
                {
                    if (this.DenyEdit)
                    {
                        throw new MixERPException(Titles.AccessIsDenied);
                    }

                    string[] exclusion = {""};

                    if (!string.IsNullOrWhiteSpace(this.ExcludeEdit))
                    {
                        exclusion = this.ExcludeEdit.Split(',').Select(x => x.Trim().ToUpperInvariant()).ToArray();
                    }


                    if (FormHelper.UpdateRecord(this.Catalog, userId, this.TableSchema, this.Table, list, this.KeyColumn, id, this.imageColumn, exclusion))
                    {
                        //Clear the form container.
                        this.ReleaseFormContainer();

                        //Load the form again.
                        using (DataTable table = new DataTable())
                        {
                            table.Locale = Thread.CurrentThread.CurrentCulture;

                            this.LoadForm(this.formContainer, table);
                        }

                        //Refresh the grid.
                        this.BindGridView();
                        this.DisplaySuccess();
                    }
                    else
                    {
                        this.DisplayError(new MixERPException(Titles.UnknownError));
                    }
                }
                catch (MixERPException ex)
                {
                    this.DisplayError(ex);
                }
            }
        }

        private async Task SaveButton_Click()
        {
            //The posted form values (read from the DOM), then Page.Validate() / Page.IsValid.
            Dictionary<string, string> postedValues = await this.ReadPostedValuesAsync().ConfigureAwait(true);

            if (!this.ValidateForm())
            {
                return;
            }

            //Formerly OnClientClick = "return(scrudClientValidation());": the custom validator and the loading indicator.
            if (!await this.InvokeScriptNotVetoedAsync("scrudClientValidation").ConfigureAwait(true))
            {
                return;
            }

            await this.BeginPostBackAsync(postedValues).ConfigureAwait(true);

            if (this.SaveButtonClick.HasDelegate)
            {
                await this.SaveButtonClick.InvokeAsync(EventArgs.Empty).ConfigureAwait(true);
                await this.EndPostBackAsync().ConfigureAwait(true);
                return;
            }

            await this.Save(false).ConfigureAwait(true);
            await this.EndPostBackAsync().ConfigureAwait(true);
        }

        private async Task UseButton_Click()
        {
            //Formerly OnClientClick = "scrudDispalyLoading();".
            await this.InvokeScriptVoidAsync("eval", UseButtonOnClientClick).ConfigureAwait(true);

            Dictionary<string, string> postedValues = await this.ReadPostedValuesAsync().ConfigureAwait(true);

            if (!this.ValidateForm())
            {
                return;
            }

            await this.BeginPostBackAsync(postedValues).ConfigureAwait(true);

            if (this.UseButtonClick.HasDelegate)
            {
                await this.UseButtonClick.InvokeAsync(EventArgs.Empty).ConfigureAwait(true);
                await this.EndPostBackAsync().ConfigureAwait(true);
                return;
            }

            await this.Save(true).ConfigureAwait(true);
            await this.EndPostBackAsync().ConfigureAwait(true);
        }

        /// <summary>
        ///     True for a local return URL: an app-relative ("~/") or root-relative path (not "//" or "/\"), a relative
        ///     path, or an absolute URL on the host of the application.
        /// </summary>
        private bool IsLocalReturnUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }

            if (url[0] == '/')
            {
                return url.Length == 1 || (url[1] != '/' && url[1] != '\\');
            }

            if (url.Length > 1 && url[0] == '~' && url[1] == '/')
            {
                return url.Length == 2 || (url[2] != '/' && url[2] != '\\');
            }

            if (url[0] == '\\')
            {
                return false;
            }

            Uri absolute;

            if (Uri.TryCreate(url, UriKind.Absolute, out absolute))
            {
                Uri baseUri = new Uri(this.Navigation.BaseUri);

                return (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps) &&
                       string.Equals(absolute.Authority, baseUri.Authority, StringComparison.OrdinalIgnoreCase);
            }

            return Uri.IsWellFormedUriString(url, UriKind.Relative) || !url.Contains(':');
        }

        private static string GetNavigableReturnUrl(string url)
        {
            //An app-relative URL is resolved against the base URI of the application.
            if (url.StartsWith("~/", StringComparison.Ordinal))
            {
                return url.Substring(2);
            }

            return url;
        }
    }
}
