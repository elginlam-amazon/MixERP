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
using MixERP.Net.Common.Helpers;
using MixERP.Net.i18n.Resources;
using MixERP.Net.WebControls.ScrudFactory.Helpers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace MixERP.Net.WebControls.ScrudFactory.Controls
{
    internal static class ScrudFileUpload
    {
        /// <summary>
        ///     The largest file accepted by <see cref="UploadFileAsync" />: 4 MB, the ASP.NET default
        ///     maxRequestLength (4096 KB) that bounded the original FileUpload postback.
        /// </summary>
        internal const long MaxAllowedFileSize = 4096L * 1024L;

        public static void AddFileUpload(IList<ScrudFormRow> rows, string resourceClassName, string columnName,
            bool isNullable, string errorCssClass)
        {
            string label = ScrudLocalizationHelper.GetResourceString(resourceClassName, columnName);
            ScrudFieldControl fileUpload = GetFileUpload(columnName + "_fileupload");
            fileUpload.ColumnName = columnName;
            ScrudValidator validator = GetImageValidator(fileUpload, errorCssClass);

            //Todo: One of the following:
            //1. Ask the script manager to do a synchronous postback on save button click event.
            //2. Implement a handler to upload image using AJAX.
            //Resolved by the Blazor migration: the file is selected through InputFile (IBrowserFile) and
            //streamed over the circuit by UploadFileAsync when the form is saved.

            if (!isNullable)
            {
                ScrudValidator required = ScrudFactoryHelper.GetRequiredFieldValidator(fileUpload, errorCssClass);
                ScrudFactoryHelper.AddRow(rows, label + Titles.RequiredFieldIndicator, fileUpload, required,
                    validator);
                return;
            }

            ScrudFactoryHelper.AddRow(rows, label, fileUpload, validator);
        }

        /// <summary>
        ///     Saves the file selected in the FileUpload field to the TempMediaPath directory under a GUID
        ///     name (+ the original extension) and returns that physical path. When no file was selected it
        ///     returns a bare GUID (no path), as the original did.
        /// </summary>
        public static async Task<string> UploadFileAsync(string catalog, ScrudFieldControl fileUpload)
        {
            if (fileUpload == null)
            {
                return string.Empty;
            }

            string tempMediaPath = DbConfig.GetScrudParameter(catalog, "TempMediaPath");
            string uploadDirectory = PageUtility.MapPath(tempMediaPath);

            if (!Directory.Exists(uploadDirectory))
            {
                Directory.CreateDirectory(uploadDirectory);
            }

            string id = Guid.NewGuid().ToString();

            IBrowserFile file = fileUpload.File;

            //FileUpload.HasFile: a file was posted and it is not empty.
            if (file != null && file.Size > 0)
            {
                id += Path.GetExtension(file.Name);
                id = Path.Combine(uploadDirectory, id);

                //FileUpload.SaveAs(id)
                await using (Stream source = file.OpenReadStream(MaxAllowedFileSize))
                {
                    await using (FileStream target = new FileStream(id, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await source.CopyToAsync(target).ConfigureAwait(false);
                    }
                }
            }

            return id;
        }

        private static ScrudFieldControl GetFileUpload(string id)
        {
            ScrudFieldControl fileUpload = new ScrudFieldControl(ScrudFieldKind.FileUpload)
            {
                Id = id
            };

            return fileUpload;
        }

        private static ScrudValidator GetImageValidator(ScrudFieldControl controlToValidate, string cssClass)
        {
            ScrudValidator validator = new ScrudValidator
            {
                Kind = ScrudValidatorKind.Regex,
                Id = controlToValidate.Id + "RegexValidator",
                ErrorMessage = @"<br/>" + Titles.InvalidImage,
                CssClass = cssClass,
                ControlToValidate = controlToValidate.Id,
                EnableClientScript = true,
                SetFocusOnError = true,
                Display = "Dynamic",
                ValidationExpression = @"(.*\.([gG][iI][fF]|[jJ][pP][gG]|[jJ][pP][eE][gG]|[bB][mM][pP])$)"
            };

            return validator;
        }
    }
}
