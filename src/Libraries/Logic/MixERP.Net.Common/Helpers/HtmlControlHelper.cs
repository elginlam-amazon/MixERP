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
using System.IO;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MixERP.Net.Common.Helpers
{
    /// <summary>
    ///     Builders for the Semantic UI markup fragments used across MixERP. Each method returns a
    ///     <see cref="TagBuilder" /> (replaces the WebForms HtmlGenericControl); Blazor consumers render it with
    ///     <c>(MarkupString)tag.ToMarkupString()</c>, Razor consumers can write it directly.
    /// </summary>
    [CLSCompliant(false)]
    public static class HtmlControlHelper
    {
        public static TagBuilder GetDivider()
        {
            return CreateElement("div", "ui divider");
        }

        public static TagBuilder GetModalHeader(string text = "", string icon = "")
        {
            TagBuilder header = CreateElement("div", "header");


            if (!string.IsNullOrWhiteSpace(icon))
            {
                TagBuilder headerIcon = GetIcon(icon);
                header.InnerHtml.AppendHtml(headerIcon);
            }

            // The legacy Literal control was rendered in PassThrough mode (no encoding).
            header.InnerHtml.AppendHtml(text ?? string.Empty);

            return header;
        }

        public static TagBuilder GetField()
        {
            return CreateElement("div", "field");
        }

        public static TagBuilder GetField(string cssClass)
        {
            return CreateElement("div", cssClass);
        }

        public static TagBuilder GetFields()
        {
            return CreateElement("div", "fields");
        }

        public static TagBuilder GetFields(string cssClass)
        {
            return CreateElement("div", cssClass);
        }

        public static TagBuilder GetForm()
        {
            return CreateElement("div", "ui form");
        }

        public static TagBuilder GetFormSegment()
        {
            return CreateElement("div", "ui form segment");
        }

        public static TagBuilder GetFormSegment(string cssClass)
        {
            return CreateElement("div", cssClass);
        }

        public static TagBuilder GetIcon(string cssClass)
        {
            return CreateElement("i", cssClass);
        }

        public static TagBuilder GetInlineFields()
        {
            return CreateElement("div", "inline fields");
        }

        public static TagBuilder GetLabel(string text)
        {
            TagBuilder label = new TagBuilder("label");
            label.InnerHtml.SetContent(text ?? string.Empty);
            return label;
        }

        public static TagBuilder GetLabel(string text, string targetControlId)
        {
            TagBuilder label = new TagBuilder("label");
            label.Attributes["for"] = targetControlId;
            label.InnerHtml.SetContent(text ?? string.Empty);
            return label;
        }

        public static TagBuilder GetPageHeader(string text)
        {
            TagBuilder header = new TagBuilder("div");

            TagBuilder h1 = CreateElement("h1", "ui purple header");
            h1.InnerHtml.SetContent(text ?? string.Empty);
            header.InnerHtml.AppendHtml(h1);

            header.InnerHtml.AppendHtml(GetDivider());

            return header;
        }

        public static string GetLabelHtml(string text)
        {
            return String.Format(CultureInfo.InvariantCulture, "<label>{0}</label>", text);
        }

        public static string GetLabelHtml(string text, string targetControlId)
        {
            return String.Format(CultureInfo.InvariantCulture, "<label for='{1}'>{0}</label>", text, targetControlId);
        }

        public static TagBuilder GetLeftIconInput()
        {
            return CreateElement("div", "ui left icon input");
        }

        public static TagBuilder GetModal()
        {
            return CreateElement("div", "ui modal");
        }

        public static TagBuilder GetModal(string cssClass, string id = "")
        {
            TagBuilder field = CreateElement("div", cssClass);

            if (!string.IsNullOrWhiteSpace(id))
            {
                field.Attributes["id"] = id;
            }

            return field;
        }

        public static TagBuilder GetSegment()
        {
            return CreateElement("div", "ui segment");
        }

        public static TagBuilder GetSegment(string cssClass)
        {
            return CreateElement("div", cssClass);
        }

        public static void AddListItem(TagBuilder container, string key, object value)
        {
            if (container == null)
            {
                return;
            }

            TagBuilder li = new TagBuilder("li");
            li.InnerHtml.SetContent(key + " : " + value);
            container.InnerHtml.AppendHtml(li);
        }

        public static TagBuilder GetToggleCheckBox()
        {
            return CreateElement("div", "ui toggle checkbox");
        }

        /// <summary>
        ///     Renders the element to an HTML string (attribute values and text content are HTML-encoded).
        /// </summary>
        public static string ToMarkupString(this TagBuilder tag)
        {
            if (tag == null)
            {
                return string.Empty;
            }

            using (StringWriter writer = new StringWriter(CultureInfo.InvariantCulture))
            {
                tag.WriteTo(writer, HtmlEncoder.Default);
                return writer.ToString();
            }
        }

        private static TagBuilder CreateElement(string tagName, string cssClass)
        {
            TagBuilder element = new TagBuilder(tagName);

            if (cssClass != null)
            {
                // Set verbatim (AddCssClass would reorder the class list).
                element.Attributes["class"] = cssClass;
            }

            return element;
        }
    }
}
