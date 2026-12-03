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
using Microsoft.AspNetCore.Components;
using MixERP.Net.Entities;

// BL0007: several parameters keep the original backing fields (and Text proxies the live input value,
// like the original textBox.Text), so they are not auto properties.
#pragma warning disable BL0007

namespace MixERP.Net.WebControls.Common
{
    public partial class DateTextBox
    {
        private bool enableValidation;

        private FrequencyType mode;

        private int officeId;

        private string catalog;

        /// <summary>CSS class of the date input. Defaults to "date" (the original textBox.CssClass).</summary>
        [Parameter]
        public string CssClass { get; set; } = "date";

        /// <summary>Renders the input disabled (the original !textBox.Enabled).</summary>
        [Parameter]
        public bool Disabled { get; set; }

        /// <summary>Renders the validator spans and evaluates the minimum date compare validator.</summary>
        [Parameter]
        public bool EnableValidation
        {
            get { return this.enableValidation; }
            set { this.enableValidation = value; }
        }

        /// <summary>The DOM id (and name) of the input; also the prefix of the validator ids.</summary>
        [Parameter]
        public string ID { get; set; }

        [Parameter]
        public DateTime? MaxDate { get; set; }

        [Parameter]
        public DateTime? MinDate { get; set; }

        /// <summary>Selects which frequency date fills the input when <see cref="OfficeId" /> is set.</summary>
        [Parameter]
        public FrequencyType Mode
        {
            get { return this.mode; }
            set { this.mode = value; }
        }

        /// <summary>The office whose frequency dates are used to initialize the input.</summary>
        [Parameter]
        public int OfficeId
        {
            get { return this.officeId; }
            set { this.officeId = value; }
        }

        [Parameter]
        public string Catalog
        {
            get { return this.catalog; }
            set { this.catalog = value; }
        }

        [Parameter]
        public bool Required { get; set; }

        /// <summary>
        ///     The date text. Reading returns the current value of the input (including what the user typed);
        ///     use <c>@bind-Text</c> for two-way binding.
        /// </summary>
        [Parameter]
        public string Text
        {
            get { return this.currentText; }
            set
            {
                this.incomingText = value;
                this.hasIncomingText = true;
            }
        }

        [Parameter]
        public EventCallback<string> TextChanged { get; set; }

        [Parameter]
        public string ValidatorCssClass { get; set; }

        /// <summary>Width of the input as a CSS length, e.g. "300px" (was the WebForms Unit type).</summary>
        [Parameter]
        public string Width { get; set; }

        /// <summary>
        ///     Accepts extra markup attributes (e.g. AssociatedControlId). Like the original Render override,
        ///     they are not emitted.
        /// </summary>
        [Parameter(CaptureUnmatchedValues = true)]
        public Dictionary<string, object> AdditionalAttributes { get; set; }
    }
}
