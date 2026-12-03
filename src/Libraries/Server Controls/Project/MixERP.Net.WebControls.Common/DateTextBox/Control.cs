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
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MixERP.Net.ApplicationState;
using MixERP.Net.Common;
using MixERP.Net.Common.jQueryHelper;
using MixERP.Net.Entities;
using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.Common.Helpers;

namespace MixERP.Net.WebControls.Common
{
    /// <summary>
    ///     Date input with a jQuery UI datepicker and required/minimum-date validation.
    ///     Usage: <c>&lt;DateTextBox ID="PostedDateTextBox" Mode="FrequencyType.Today" OfficeId="@officeId" Catalog="@catalog" @bind-Text="postedDate" /&gt;</c>.
    /// </summary>
    [CLSCompliant(false)]
    public sealed partial class DateTextBox : ComponentBase
    {
        public DateValidator compareValidator;
        public DateValidator maxDateCompareValidator;
        public DateValidator requiredValidator;

        /// <summary>Reference to the rendered date input (formerly the TextBox child control).</summary>
        public ElementReference textBox;

        private string currentText;
        private string incomingText;
        private string lastIncomingText;
        private bool hasIncomingText;
        private bool parametersSetOnce;
        private FrequencyType lastMode;
        private int lastOfficeId;
        private bool textInitializedFromDate;
        private bool validated;

        [Inject]
        private ClientPageRegistry Registry { get; set; }

        [Inject]
        private IJSRuntime JS { get; set; }

        /// <summary>True when every active validator accepts the current text.</summary>
        public bool IsValid
        {
            get
            {
                bool requiredOk = !this.Required || this.requiredValidator == null || this.requiredValidator.IsValid;
                bool compareOk = !this.EnableValidation || this.compareValidator == null || this.compareValidator.IsValid;
                return requiredOk && compareOk;
            }
        }

        private string EffectiveCssClass
        {
            get
            {
                if (!this.Disabled)
                {
                    return this.CssClass;
                }

                return string.IsNullOrWhiteSpace(this.CssClass) ? "aspNetDisabled" : "aspNetDisabled " + this.CssClass;
            }
        }

        private string EffectiveStyle
        {
            get { return string.IsNullOrWhiteSpace(this.Width) ? null : "width:" + this.Width + ";"; }
        }

        protected override void OnInitialized()
        {
            jQueryUI.AddjQueryUIDatePicker(this.Registry, this.ID, this.MinDate, this.MaxDate);
        }

        protected override void OnParametersSet()
        {
            bool textSuppliedByParent = false;

            if (this.hasIncomingText)
            {
                if (!this.parametersSetOnce || !string.Equals(this.incomingText, this.lastIncomingText, StringComparison.Ordinal))
                {
                    this.currentText = this.incomingText;
                    textSuppliedByParent = !string.IsNullOrEmpty(this.incomingText);
                }

                this.lastIncomingText = this.incomingText;
                this.hasIncomingText = false;
            }

            this.CreateValidators();

            // The original Mode/OfficeId setters called InitializeDate(); run it whenever either value is
            // (re)assigned to a new value, but never on a plain re-render, which would overwrite user input.
            bool dateParametersChanged = this.parametersSetOnce
                ? this.mode != this.lastMode || this.officeId != this.lastOfficeId
                : this.officeId != 0;

            this.lastMode = this.mode;
            this.lastOfficeId = this.officeId;
            this.parametersSetOnce = true;

            if (dateParametersChanged && !textSuppliedByParent)
            {
                this.InitializeDate();
            }

            if (this.validated)
            {
                this.EvaluateValidators();
            }
        }

        protected override async Task OnParametersSetAsync()
        {
            if (this.textInitializedFromDate)
            {
                this.textInitializedFromDate = false;
                await this.TextChanged.InvokeAsync(this.currentText).ConfigureAwait(true);
            }
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender)
            {
                return;
            }

            // Interactive rendering: the input now exists in the DOM, so execute the datepicker script once
            // (static rendering emits it through the layout's RenderScripts()).
            try
            {
                await this.Registry.FlushAsync(this.JS).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit was closed before the script could run; there is no page to bind to.
            }
        }

        /// <summary>
        ///     Runs the validators (server-side equivalent of Page.Validate()) and re-renders their messages.
        /// </summary>
        public bool Validate()
        {
            this.validated = true;
            this.EvaluateValidators();
            this.StateHasChanged();
            return this.IsValid;
        }

        /// <summary>
        ///     Validates and, like SetFocusOnError, moves the focus to the input when it is invalid.
        /// </summary>
        public async Task<bool> ValidateAsync()
        {
            bool valid = this.Validate();

            if (!valid)
            {
                await this.FocusOnErrorAsync().ConfigureAwait(true);
            }

            return valid;
        }

        private async Task OnTextChangedAsync(ChangeEventArgs e)
        {
            this.currentText = e == null || e.Value == null ? string.Empty : e.Value.ToString();

            this.validated = true;
            this.EvaluateValidators();

            await this.TextChanged.InvokeAsync(this.currentText).ConfigureAwait(true);
        }

        private async Task FocusOnErrorAsync()
        {
            bool setFocus = (this.Required && this.requiredValidator != null && !this.requiredValidator.IsValid && this.requiredValidator.SetFocusOnError) ||
                            (this.EnableValidation && this.compareValidator != null && !this.compareValidator.IsValid && this.compareValidator.SetFocusOnError);

            if (!setFocus || this.textBox.Context == null)
            {
                return;
            }

            try
            {
                await this.textBox.FocusAsync().ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit is gone; there is nothing to focus.
            }
        }

        private void EvaluateValidators()
        {
            if (this.Required && this.requiredValidator != null)
            {
                this.requiredValidator.Validate(this.currentText);
            }

            if (this.EnableValidation && this.compareValidator != null)
            {
                this.compareValidator.Validate(this.currentText);
            }
        }

        private void CreateValidators()
        {
            this.AddMinDateValidator();
            this.AddMaxDateValidator();

            this.requiredValidator = new DateValidator
            {
                Id = this.ID + "RequiredFieldValidator",
                ControlToValidate = this.ID,
                Operator = DateValidatorOperator.Required,
                ErrorMessage = CommonResource.RequiredField,
                CssClass = this.ValidatorCssClass,
                SetFocusOnError = true
            };
        }

        private static string ValidatorStyle(DateValidator validator)
        {
            return validator.IsValid ? "visibility:hidden;" : "visibility:visible;";
        }

        private void AddMaxDateValidator()
        {
            if (this.MaxDate == null)
            {
                this.maxDateCompareValidator = null;
                return;
            }

            this.maxDateCompareValidator = new DateValidator
            {
                Id = this.ID + "MaxDateCompareValidator",
                ControlToValidate = this.ID,
                Operator = DateValidatorOperator.LessThan,
                CssClass = this.ValidatorCssClass,
                SetFocusOnError = true,
                ValueToCompare = this.MaxDate.ToString(),
                ErrorMessage = string.Format(CultureInfo.CurrentCulture, CommonResource.DateMustBeLessThan, this.MinDate)
            };
        }

        private void AddMinDateValidator()
        {
            this.compareValidator = new DateValidator
            {
                Id = this.ID + "CompareValidator",
                ControlToValidate = this.ID,
                Operator = DateValidatorOperator.GreaterThan,
                CssClass = this.ValidatorCssClass,
                SetFocusOnError = true
            };

            if (this.MinDate != null)
            {
                this.compareValidator.ValueToCompare = this.MinDate.ToString();
                this.compareValidator.ErrorMessage = string.Format(CultureInfo.CurrentCulture, CommonResource.DateMustBeGreaterThan, this.MinDate);
            }
            else
            {
                this.compareValidator.ValueToCompare = "1/1/1900";
                this.compareValidator.ErrorMessage = CommonResource.InvalidDate;
            }
        }

        private void InitializeDate()
        {
            if (this.officeId.Equals(0))
            {
                return;
            }

            FrequencyDates model = DatePersister.GetFrequencyDates(this.Catalog, this.officeId);

            DateTime date = model.Today;

            switch (this.mode)
            {
                case FrequencyType.MonthStartDate:
                    date = model.MonthStartDate;
                    break;
                case FrequencyType.MonthEndDate:
                    date = model.MonthEndDate;
                    break;
                case FrequencyType.QuarterStartDate:
                    date = model.QuarterStartDate;
                    break;
                case FrequencyType.QuarterEndDate:
                    date = model.QuarterEndDate;
                    break;
                case FrequencyType.HalfStartDate:
                    date = model.FiscalHalfStartDate;
                    break;
                case FrequencyType.HalfEndDate:
                    date = model.FiscalHalfEndDate;
                    break;
                case FrequencyType.FiscalYearStartDate:
                    date = model.FiscalYearStartDate;
                    break;
                case FrequencyType.FiscalYearEndDate:
                    date = model.FiscalYearEndDate;
                    break;
            }

            this.currentText = date.ToShortDateString();
            this.textInitializedFromDate = true;
        }
    }
}
