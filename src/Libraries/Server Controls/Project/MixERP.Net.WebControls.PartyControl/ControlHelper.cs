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
using System.ComponentModel;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MixERP.Net.WebControls.PartyControl
{
    /// <summary>
    ///     Markup builders used by <see cref="PartyControl" />. Each method returns a <see cref="TagBuilder" />
    ///     (replaces the WebForms HtmlControls) that renders the same element, id, attributes and content.
    /// </summary>
    [CLSCompliant(false)]
    public static class ControlHelper
    {
        public static TagBuilder GetAnchor(string cssClass, [Localizable(true)] string text, string tabName, string icon)
        {
            TagBuilder a = new TagBuilder("a");

            if (!string.IsNullOrWhiteSpace(icon))
            {
                // HtmlAnchor.InnerHtml is not encoded.
                a.InnerHtml.AppendHtml("<i class='" + icon + "'></i>");
            }

            if (!string.IsNullOrWhiteSpace(text))
            {
                a.InnerHtml.AppendHtml(text);
            }

            if (!string.IsNullOrWhiteSpace(tabName))
            {
                a.Attributes["data-tab"] = tabName;
            }

            a.Attributes["class"] = cssClass;
            return a;
        }

        public static TagBuilder GetButton(string id, string cssClass, [Localizable(true)] string text)
        {
            TagBuilder button = new TagBuilder("button");
            button.Attributes["type"] = "button";

            if (!string.IsNullOrWhiteSpace(id))
            {
                button.Attributes["id"] = id;
            }

            if (!string.IsNullOrWhiteSpace(cssClass))
            {
                button.Attributes["class"] = cssClass;
            }

            // HtmlButton.InnerText is HTML-encoded.
            button.InnerHtml.Append(text ?? string.Empty);

            return button;
        }

        public static TagBuilder GetGenericControl(string tagName, string cssClass)
        {
            // HtmlGenericControl defaults to a <span> element.
            TagBuilder genericControl = new TagBuilder(string.IsNullOrWhiteSpace(tagName) ? "span" : tagName);

            if (!string.IsNullOrWhiteSpace(cssClass))
            {
                genericControl.Attributes["class"] = cssClass;
            }

            return genericControl;
        }

        public static TagBuilder GetInputText(string id, string cssClass)
        {
            TagBuilder input = new TagBuilder("input");
            input.TagRenderMode = TagRenderMode.SelfClosing;

            if (!string.IsNullOrWhiteSpace(id))
            {
                input.Attributes["name"] = id;
            }

            input.Attributes["type"] = "text";

            if (!string.IsNullOrWhiteSpace(id))
            {
                input.Attributes["id"] = id;
            }

            if (!string.IsNullOrWhiteSpace(cssClass))
            {
                input.Attributes["class"] = cssClass;
            }

            return input;
        }

        public static string GetLabelText(string targetControlId, [Localizable(true)] string text)
        {
            if (string.IsNullOrWhiteSpace(targetControlId))
            {
                return string.Empty;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            return string.Format(CultureInfo.InvariantCulture, @"<label for='{0}'>{1}</label>", targetControlId, text);
        }

        public static TagBuilder GetNewRow([Localizable(true)] string text, string id, string tagName)
        {
            TagBuilder row = new TagBuilder("tr");

            TagBuilder labelCell = new TagBuilder("td");
            labelCell.Attributes["style"] = "width:300px;";
            labelCell.InnerHtml.AppendHtml(@"<strong>" + text + @"</strong>");
            row.InnerHtml.AppendHtml(labelCell);

            TagBuilder valueCell = new TagBuilder("td");
            TagBuilder element = new TagBuilder(string.IsNullOrWhiteSpace(tagName) ? "span" : tagName);

            if (!string.IsNullOrWhiteSpace(id))
            {
                element.Attributes["id"] = id;
            }

            valueCell.InnerHtml.AppendHtml(element);
            row.InnerHtml.AppendHtml(valueCell);

            return row;
        }

        public static TagBuilder GetSelect(string id, string cssClass)
        {
            TagBuilder select = new TagBuilder("select");

            if (!string.IsNullOrWhiteSpace(id))
            {
                select.Attributes["name"] = id;
                select.Attributes["id"] = id;
            }

            if (!string.IsNullOrWhiteSpace(cssClass))
            {
                select.Attributes["class"] = cssClass;
            }

            return select;
        }
    }
}
