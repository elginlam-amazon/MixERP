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
using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Framework.Http;
using MixERP.Net.WebControls.TransactionChecklist;
using System;
using System.Threading.Tasks;

namespace MixERP.Net.FrontEnd.Controls
{
    /// <summary>
    ///     The transaction checklist bound to the signed-in user's catalog.
    ///     The catalog is assigned in the constructor (the component is activated inside a render, where the request
    ///     or circuit context is available); a parent may still pass <c>Catalog</c> explicitly.
    /// </summary>
    [CLSCompliant(false)]
    public sealed class Checklist : TransactionChecklistForm
    {
        private bool userContextPending;

        public Checklist()
        {
            if (HttpContextProvider.Current != null)
            {
                this.SetUserContext();
            }
            else
            {
                this.userContextPending = true;
            }
        }

        public override Task SetParametersAsync(ParameterView parameters)
        {
            if (this.userContextPending)
            {
                //No request context at construction time: assign the defaults now, before the supplied parameters.
                this.userContextPending = false;
                this.SetUserContext();
            }

            return base.SetParametersAsync(parameters);
        }

        private void SetUserContext()
        {
            this.Catalog = AppUsers.GetCurrentUserDB();
        }
    }
}
