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

using Microsoft.AspNetCore.Components.Forms;
using MixERP.Net.Common;
using MixERP.Net.WebControls.ScrudFactory.Controls;
using MixERP.Net.WebControls.ScrudFactory.Data;
using MixERP.Net.WebControls.ScrudFactory.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        /// <summary>
        ///     This function iterates through all the dynamically added controls,
        ///     checks their values, and returns a list of column and values
        ///     mapped as KeyValuePair of column_name (key) and value.
        /// </summary>
        /// <param name="skipSerial">
        ///     Skip the PostgreSQL serial column.
        ///     There is no need to explicitly set the value for the serial column.
        ///     This value should be <strong>true</strong> if you are obtaining the form to insert the record.
        ///     Set this parameter to <b>false</b> if you want to update the form, based on the serial's columns value.
        /// </param>
        /// <returns>
        ///     Returns a list of column and values mapped as
        ///     KeyValuePair of column_name (key) and value.
        /// </returns>
        private async Task<Collection<KeyValuePair<string, object>>> GetFormCollection(bool skipSerial)
        {
            Collection<KeyValuePair<string, object>> list = new Collection<KeyValuePair<string, object>>();

            using (DataTable table = TableHelper.GetTable(this.Catalog, this.TableSchema, this.Table, this.Exclude))
            {
                if (table.Rows.Count > 0)
                {
                    foreach (DataRow row in table.Rows)
                    {
                        string columnName = Conversion.TryCastString(row["column_name"]);
                        string defaultValue = Conversion.TryCastString(row["column_default"]);
                        bool isSerial = defaultValue.StartsWith("nextval", StringComparison.OrdinalIgnoreCase);
                        string parentTableColumn = Conversion.TryCastString(row["references_field"]);
                        string dataType = Conversion.TryCastString(row["data_type"]);

                        if (skipSerial)
                        {
                            if (isSerial)
                            {
                                continue;
                            }
                        }

                        if (string.IsNullOrWhiteSpace(parentTableColumn))
                        {
                            if (ScrudTypes.TextBoxTypes.Contains(dataType))
                            {
                                //Formerly formContainer.FindControl(columnName + "_textbox") as TextBox.
                                ScrudFieldControl textBox = this.FindFormControl(columnName + "_textbox", ScrudFieldKind.TextBox);

                                if (textBox != null)
                                {
                                    list.Add(new KeyValuePair<string, object>(columnName,
                                        ScrudParser.ParseValue(textBox.Value, dataType)));
                                }
                            }

                            if (ScrudTypes.Bools.Contains(dataType))
                            {
                                //RadioButtonList.Text is its SelectedValue.
                                ScrudFieldControl radioButtonList = this.FindFormControl(columnName + "_radiobuttonlist", ScrudFieldKind.RadioButtonList);

                                if (radioButtonList != null)
                                {
                                    list.Add(new KeyValuePair<string, object>(columnName,
                                        ScrudParser.ParseValue(radioButtonList.Value, dataType)));
                                }
                            }

                            if (dataType.Equals("bytea"))
                            {
                                ScrudFieldControl fileUpload = this.FindFormControl(columnName + "_fileupload", ScrudFieldKind.FileUpload);

                                if (fileUpload != null)
                                {
                                    var file = await ScrudFileUpload.UploadFileAsync(this.Catalog, fileUpload).ConfigureAwait(true);
                                    list.Add(new KeyValuePair<string, object>(columnName, file));
                                    this.imageColumn = columnName;
                                }
                            }
                        }
                        else
                        {
                            //DropDownList
                            ScrudFieldControl dropDownList = this.FindFormControl(columnName + "_dropdownlist", ScrudFieldKind.DropDownList);

                            object value = null;

                            //DropDownList.Text is its SelectedValue.
                            if (dropDownList != null && !string.IsNullOrWhiteSpace(dropDownList.Value))
                            {
                                value = dropDownList.Items.SelectedValue;
                            }

                            list.Add(new KeyValuePair<string, object>(columnName, value));
                        }
                    }
                }
            }

            return list;
        }

        /// <summary>The FindControl replacement: the field with the static id when it is of the expected kind (the "as" cast).</summary>
        private ScrudFieldControl FindFormControl(string id, ScrudFieldKind kind)
        {
            ScrudFieldControl control = ScrudFormRow.FindControl(this.formContainer, id);

            if (control == null || control.Kind != kind)
            {
                return null;
            }

            return control;
        }

        private void LoadForm(IList<ScrudFormRow> container, DataTable values, bool editing = false)
        {
            //The <table role="scrud"> is rendered by Controls/ScrudFieldTable.razor from these rows.
            List<ScrudFormRow> htmlTable = new List<ScrudFormRow>();

            using (DataTable table = TableHelper.GetTable(this.Catalog, this.TableSchema, this.Table, this.Exclude))
            {
                if (table.Rows.Count > 0)
                {
                    foreach (DataRow row in table.Rows)
                    {
                        string columnName = Conversion.TryCastString(row["column_name"]);
                        string defaultValue = Conversion.TryCastString(row["column_default"]);
                        bool isSerial = defaultValue.StartsWith("nextval", StringComparison.OrdinalIgnoreCase);
                        bool isNullable = Conversion.TryCastBoolean(row["is_nullable"]);
                        string dataType = Conversion.TryCastString(row["data_type"]);
                        string domain = Conversion.TryCastString(row["domain_name"]);
                        int maxLength = Conversion.TryCastInteger(row["character_maximum_length"]);

                        string parentTableSchema = Conversion.TryCastString(row["references_schema"]);
                        string parentTable = Conversion.TryCastString(row["references_table"]);
                        string parentTableColumn = Conversion.TryCastString(row["references_field"]);

                        if (values.Rows.Count.Equals(1))
                        {
                            defaultValue = Conversion.TryCastString(values.Rows[0][columnName]);
                        }

                        bool disabled = false;

                        if (editing)
                        {
                            if (!string.IsNullOrWhiteSpace(this.ExcludeEdit))
                            {
                                if (
                                    this.ExcludeEdit.Split(',')
                                        .Any(
                                            column =>
                                                column.Trim()
                                                    .ToUpperInvariant()
                                                    .Equals(columnName.ToUpperInvariant())))
                                {
                                    disabled = true;
                                }
                            }
                        }

                        ScrudFactoryHelper.AddField(this.Catalog, htmlTable, this.GetResourceClassName(),
                            this.GetItemSelectorPath(), columnName, defaultValue, isSerial, isNullable, dataType,
                            domain, maxLength, parentTableSchema, parentTable, parentTableColumn, this.DisplayFields,
                            this.DisplayViews, this.UseDisplayViewsAsParents, this.SelectedValues,
                            this.GetErrorCssClass(), disabled, this.Registry);
                    }
                }
            }

            foreach (ScrudFormRow formRow in htmlTable)
            {
                container.Add(formRow);
            }
        }

        /// <summary>
        ///     The WebForms form-post equivalent (Design decision 6): reads the live DOM values of every form field and
        ///     of LastValueHidden through scrudReadValues(ids) and applies them to the field models with the
        ///     LoadPostData rules (ScrudFieldControl.ApplyPostedValue). jQuery plugins (datepicker, color picker, the item
        ///     selector popup, the form reset) change the inputs without Blazor events, so the DOM is the source of truth.
        /// </summary>
        /// <returns>The values read, by element id.</returns>
        private async Task<Dictionary<string, string>> ReadPostedValuesAsync()
        {
            List<string> ids = ScrudFormRow.GetFields(this.formContainer)
                .Where(field => !string.IsNullOrWhiteSpace(field.Id))
                .Select(field => field.Id)
                .ToList();

            ids.Add(LastValueHiddenId);

            //The array is wrapped so that it is passed as one argument (not expanded into params object[]).
            Dictionary<string, string> values = await this.InvokeScriptAsync<Dictionary<string, string>>("scrudReadValues", new object[] { ids.ToArray() }).ConfigureAwait(true);

            if (values == null)
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }

            foreach (ScrudFieldControl field in ScrudFormRow.GetFields(this.formContainer))
            {
                string posted;

                if (field.Id != null && values.TryGetValue(field.Id, out posted))
                {
                    field.ApplyPostedValue(posted);
                }
            }

            string lastValue;

            if (values.TryGetValue(LastValueHiddenId, out lastValue) && lastValue != null)
            {
                this.lastValueHiddenText = lastValue;
            }

            return values;
        }

        /// <summary>
        ///     Rebuilds the form like CreateChildControls did on every postback (InitializeScrudControl → LoadForm with
        ///     an empty table) and restores the posted values into the new field models (LoadPostData), including the
        ///     selected files. Fields that were disabled are skipped: the browser does not post them.
        /// </summary>
        private void RebuildFormFromPostedValues(Dictionary<string, string> postedValues)
        {
            //Captured before the release, which drops the file references of the previous fields.
            Dictionary<string, IBrowserFile> previousFiles = new Dictionary<string, IBrowserFile>(StringComparer.Ordinal);
            HashSet<string> previousDisabled = new HashSet<string>(StringComparer.Ordinal);

            foreach (ScrudFieldControl previousField in ScrudFormRow.GetFields(this.formContainer))
            {
                if (previousField.Id == null)
                {
                    continue;
                }

                if (previousField.File != null)
                {
                    previousFiles[previousField.Id] = previousField.File;
                }

                if (previousField.Disabled)
                {
                    previousDisabled.Add(previousField.Id);
                }
            }

            this.ReleaseFormContainer();
            this.formContainer = new List<ScrudFormRow>();
            this.InitializeScrudControl();

            if (postedValues == null)
            {
                return;
            }

            foreach (ScrudFieldControl field in ScrudFormRow.GetFields(this.formContainer))
            {
                if (field.Id == null || previousDisabled.Contains(field.Id))
                {
                    continue;
                }

                string posted;

                if (!postedValues.TryGetValue(field.Id, out posted))
                {
                    continue;
                }

                if (field.Kind == ScrudFieldKind.FileUpload)
                {
                    IBrowserFile file;

                    if (!string.IsNullOrEmpty(posted) && previousFiles.TryGetValue(field.Id, out file))
                    {
                        field.File = file;
                    }

                    continue;
                }

                field.ApplyPostedValue(posted);
            }
        }

        /// <summary>Clears the form rows and drops the IBrowserFile references (formContainer.Controls.Clear()).</summary>
        private void ReleaseFormContainer()
        {
            if (this.formContainer == null)
            {
                return;
            }

            foreach (ScrudFieldControl field in ScrudFormRow.GetFields(this.formContainer))
            {
                field.File = null;
            }

            this.formContainer.Clear();
        }
    }
}
