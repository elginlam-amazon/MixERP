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
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using MixERP.Net.WebControls.StockTransactionViewFactory.Data;
using MixERP.Net.WebControls.StockTransactionViewFactory.Data.Models;
using MixERP.Net.WebControls.StockTransactionViewFactory.Helpers;

namespace MixERP.Net.WebControls.StockTransactionViewFactory
{
    public partial class StockTransactionView
    {
        /// <summary>The signed-in user of the circuit (when the host cascades authentication state).</summary>
        [CascadingParameter]
        private Task<AuthenticationState> AuthenticationStateTask { get; set; }

        private async Task MergeAsync(Collection<long> ids, string link)
        {
            MergeModel model = ModelFactory.GetMergeModel(this.Catalog, ids, this.Book, this.SubBook);

            if (model.View == null)
            {
                return;
            }

            if (model.View.Count.Equals(0))
            {
                return;
            }

            // Formerly: the model was written to Session["Product"] and the response was redirected to the link.
            // A circuit event has no HTTP request (no session, no response), so the model is handed to a one-time
            // endpoint that stores it in the session under "Product" and then redirects to the link.
            string userName = await this.GetUserNameAsync().ConfigureAwait(true);
            string token = MergeHandoffStore.Add(model, this.GetLocalRedirectUrl(link), userName);
            this.Navigation.NavigateTo(this.ResolveUrl(StockTransactionViewEndpoints.GetMergeUrl(token)), true);
        }

        /// <summary>
        ///     The hand-off token is redeemable only by the same authenticated user; null when the host has no
        ///     ASP.NET Core authentication state (the token alone then authorizes the hand-off).
        /// </summary>
        private async Task<string> GetUserNameAsync()
        {
            if (this.AuthenticationStateTask == null)
            {
                return null;
            }

            AuthenticationState state = await this.AuthenticationStateTask.ConfigureAwait(true);

            if (state == null || state.User == null || state.User.Identity == null || !state.User.Identity.IsAuthenticated)
            {
                return null;
            }

            return state.User.Identity.Name;
        }

        /// <summary>
        ///     Response.Redirect resolved "~/" and relative URLs against the current request. Returns the resolved
        ///     local path (with query and fragment).
        /// </summary>
        private string GetLocalRedirectUrl(string link)
        {
            Uri current = new Uri(this.Navigation.Uri);
            Uri target = new Uri(current, this.ResolveUrl(link));

            if (!string.Equals(target.GetLeftPart(UriPartial.Authority), current.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The merge URL \"" + link + "\" must be a URL of this application.");
            }

            return target.PathAndQuery + target.Fragment;
        }
    }
}
