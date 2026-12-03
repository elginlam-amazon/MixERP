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

using MixERP.Net.ApplicationState.Cache;
using MixERP.Net.Common;
using MixERP.Net.Common.Helpers;
using MixERP.Net.i18n.Resources;
using System.Collections.Generic;

namespace MixERP.Net.Core.Modules.Inventory.Setup
{
    /// <summary>
    /// The Scrud settings and page variables of the former PartiesPopup.ascx.cs code-behind. Parties.ascx declared
    /// Inherits="...Setup.PartiesPopup" (it had no code-behind of its own), so both Setup/Parties.razor and
    /// Setup/PartiesPopup.razor render the same Scrud and register the same "PartiesPopup_Vars" script from here.
    /// </summary>
    internal static class PartyScrudDefinition
    {
        internal const string KeyColumn = "party_id";
        internal const string TableSchema = "core";
        internal const string Table = "parties";
        internal const string ViewSchema = "core";
        internal const string View = "party_scrud_view";

        //Party code will be automatically generated on the database.
        internal const string Exclude = "party_code, account_id";

        internal const string ScriptVarsKey = "PartiesPopup_Vars";
        internal const string ScriptUrl = "/_content/MixERP.Net.Core.Modules.Inventory/scripts/setup/Parties.js";

        internal static string GetDescription()
        {
            return Labels.PartyDescription;
        }

        internal static string GetText()
        {
            return Titles.Parties;
        }

        /// <summary>
        /// Was PartiesPopup.RegisterJavascript(): PageUtility.RegisterJavascript("PartiesPopup_Vars", script, this.Page, true).
        /// The layout's scripts outlet emits it when prerendered; interactive pages call Registry.FlushAsync(JS).
        /// </summary>
        internal static void RegisterJavascript(ClientPageRegistry registry)
        {
            string partyNameParameter = ConfigurationHelper.GetParameter("PartyName");
            string script = JSUtility.GetVar("partyNameParameter", partyNameParameter);
            PageUtility.RegisterJavascript(ScriptVarsKey, script, registry, true);
        }

        internal static string GetDisplayFields()
        {
            List<string> displayFields = new List<string>();
            ScrudHelper.AddDisplayField(displayFields, "core.party_types.party_type_id",
                DbConfig.GetDbParameter(AppUsers.GetCurrentUserDB(), "PartyTypeDisplayField"));
            ScrudHelper.AddDisplayField(displayFields, "core.frequencies.frequency_id",
                DbConfig.GetDbParameter(AppUsers.GetCurrentUserDB(), "FrequencyDisplayField"));
            ScrudHelper.AddDisplayField(displayFields, "core.currencies.currency_code",
                DbConfig.GetDbParameter(AppUsers.GetCurrentUserDB(), "CurrencyDisplayField"));
            ScrudHelper.AddDisplayField(displayFields, "core.countries.country_id",
                DbConfig.GetDbParameter(AppUsers.GetCurrentUserDB(), "CountryDisplayField"));
            ScrudHelper.AddDisplayField(displayFields, "core.states.state_id",
                DbConfig.GetDbParameter(AppUsers.GetCurrentUserDB(), "StateDisplayField"));
            ScrudHelper.AddDisplayField(displayFields, "core.entities.entity_id",
                DbConfig.GetDbParameter(AppUsers.GetCurrentUserDB(), "EntityDisplayField"));
            ScrudHelper.AddDisplayField(displayFields, "core.industries.industry_id",
                DbConfig.GetDbParameter(AppUsers.GetCurrentUserDB(), "IndustryDisplayField"));
            return string.Join(",", displayFields);
        }

        internal static string GetDisplayViews()
        {
            List<string> displayViews = new List<string>();
            ScrudHelper.AddDisplayView(displayViews, "core.party_types.party_type_id", "core.party_type_scrud_view");
            ScrudHelper.AddDisplayView(displayViews, "core.frequencies.frequency_id", "core.frequency_selector_view");
            ScrudHelper.AddDisplayView(displayViews, "core.currencies.currency_code", "core.currency_scrud_view");
            ScrudHelper.AddDisplayView(displayViews, "core.countries.country_id", "core.country_scrud_view");
            ScrudHelper.AddDisplayView(displayViews, "core.states.state_id", "core.state_scrud_view");
            ScrudHelper.AddDisplayView(displayViews, "core.entities.entity_id", "core.entity_scrud_view");
            ScrudHelper.AddDisplayView(displayViews, "core.industries.industry_id", "core.industry_scrud_view");

            return string.Join(",", displayViews);
        }
    }
}
