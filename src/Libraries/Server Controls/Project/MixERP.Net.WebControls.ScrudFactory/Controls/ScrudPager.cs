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

using MixERP.Net.i18n.Resources;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace MixERP.Net.WebControls.ScrudFactory.Controls
{
    /// <summary>A pager anchor (formerly an HtmlAnchor).</summary>
    internal sealed class ScrudPagerAnchor
    {
        /// <summary>The href attribute; null renders no href (an icon anchor of page 0).</summary>
        public string Href { get; set; }

        public string CssClass { get; set; }
        public string Title { get; set; }

        /// <summary>The class of the inner &lt;i&gt; icon; null when the anchor has no icon element.</summary>
        public string IconCssClass { get; set; }

        /// <summary>The text of the anchor (HtmlAnchor.InnerText, HTML-encoded on render); null when it holds the icon.</summary>
        public string InnerText { get; set; }
    }

    /// <summary>The pager (formerly the HtmlGenericControl div returned by GetPager).</summary>
    internal sealed class ScrudPagerModel
    {
        public ScrudPagerModel()
        {
            this.Anchors = new List<ScrudPagerAnchor>();
        }

        public string CssClass { get; set; }
        public IList<ScrudPagerAnchor> Anchors { get; private set; }
    }

    internal class ScrudPager
    {
        private int TotalPages;
        internal int TotalRecords { get; set; }
        internal int CurrentPage { get; set; }
        internal int PageSize { get; set; }
        internal string CssClass { get; set; }
        internal string ActiveCssClass { get; set; }
        internal string ItemCssClass { get; set; }
        internal string CurrentPageUrl { get; set; }
        internal string QueryString { get; set; }
        public int BlockCount { get; set; }

        internal ScrudPagerModel GetPager()
        {
            if (this.PageSize.Equals(0))
            {
                this.PageSize = this.BlockCount;
            }

            this.TotalPages = (int)Decimal.Ceiling(Decimal.Divide(this.TotalRecords, this.PageSize));

            int start = 1 + (int)Decimal.Ceiling(Decimal.Divide(this.CurrentPage, this.BlockCount) - 1) * this.BlockCount;
            int end = start + this.BlockCount - 1;

            if (end > this.TotalPages)
            {
                end = this.TotalPages;
            }

            ScrudPagerModel paginationMenu = new ScrudPagerModel();
            paginationMenu.CssClass = this.CssClass;

            paginationMenu.Anchors.Add(this.FirstItem());
            paginationMenu.Anchors.Add(this.PreviousItem());

            paginationMenu.Anchors.Add(this.GetAnchor(1));

            //The previous page block
            string title;

            if (start - this.BlockCount > 0)
            {
                ScrudPagerAnchor anchor = this.GetIconAnchor("icon item", "", start - 1);
                title = string.Format(Thread.CurrentThread.CurrentCulture, Titles.PageN, start - 1);
                anchor.Title = title;

                //HtmlAnchor.InnerText replaced the icon child control.
                anchor.IconCssClass = null;
                anchor.InnerText = "...";
                paginationMenu.Anchors.Add(anchor);
            }

            //Paged items
            for (int i = start; i <= end; i++)
            {
                //Do not create the first and last page
                //because we will create them explicitly
                //which will be followed/led 
                //by next/previous page blocks
                if (i.Equals(1) || i.Equals(this.TotalPages))
                {
                    continue;
                }

                paginationMenu.Anchors.Add(this.GetAnchor(i));
            }

            //The next page block
            if (start + this.BlockCount < this.TotalPages)
            {
                ScrudPagerAnchor anchor = this.GetIconAnchor("icon item", "", end + 1);
                title = string.Format(Thread.CurrentThread.CurrentCulture, Titles.PageN, end + 1);
                anchor.Title = title;

                //HtmlAnchor.InnerText replaced the icon child control.
                anchor.IconCssClass = null;
                anchor.InnerText = "...";
                paginationMenu.Anchors.Add(anchor);
            }

            paginationMenu.Anchors.Add(this.GetAnchor(this.TotalPages));

            paginationMenu.Anchors.Add(this.NextItem());
            paginationMenu.Anchors.Add(this.LastItem());

            return paginationMenu;
        }

        private ScrudPagerAnchor FirstItem()
        {
            int page = 0;

            if (this.CurrentPage > 1)
            {
                page = 1;
            }

            ScrudPagerAnchor anchor = this.GetIconAnchor("icon item", "chevron circle left icon", page);
            anchor.Title = Titles.FirstPage;
            return anchor;
        }

        private ScrudPagerAnchor PreviousItem()
        {
            int page = 0;

            if (this.CurrentPage > 1)
            {
                page = this.CurrentPage - 1;
            }

            ScrudPagerAnchor anchor = this.GetIconAnchor("icon item", "arrow circle left icon", page);
            anchor.Title = Titles.PreviousPage;
            return anchor;
        }

        private ScrudPagerAnchor NextItem()
        {
            int page = 0;

            if (this.CurrentPage < this.TotalPages)
            {
                page = this.CurrentPage + 1;
            }

            ScrudPagerAnchor anchor = this.GetIconAnchor("icon item", "arrow circle right icon", page);
            anchor.Title = Titles.NextPage;
            return anchor;
        }

        private ScrudPagerAnchor LastItem()
        {
            int page = 0;

            if (this.CurrentPage < this.TotalPages)
            {
                page = this.TotalPages;
            }

            ScrudPagerAnchor anchor = this.GetIconAnchor("icon item", "chevron circle right icon", page);
            anchor.Title = Titles.LastPage;
            return anchor;
        }

        private ScrudPagerAnchor GetAnchor(int pageNumber)
        {
            ScrudPagerAnchor anchor = new ScrudPagerAnchor();

            if (pageNumber.Equals(this.CurrentPage))
            {
                anchor.CssClass = "active item";
            }
            else
            {
                anchor.CssClass = "item";
            }

            anchor.InnerText = pageNumber.ToString(Thread.CurrentThread.CurrentCulture);

            if (this.QueryString == "modal=1&CallBackFunctionName=processCallBackActions&AssociatedControlId=PartyIdHidden")
            {
                anchor.Href = string.Format(CultureInfo.InvariantCulture, "{0}?page={1}&modal=1&CallBackFunctionName=processCallBackActions&AssociatedControlId=PartyIdHidden", this.CurrentPageUrl, pageNumber);
            }
            else if (this.QueryString == (string.Format(CultureInfo.InvariantCulture, "page={0}&modal=1&CallBackFunctionName=processCallBackActions&AssociatedControlId=PartyIdHidden", this.CurrentPage)))
            {
                anchor.Href = string.Format(CultureInfo.InvariantCulture, "{0}?page={1}&modal=1&CallBackFunctionName=processCallBackActions&AssociatedControlId=PartyIdHidden", this.CurrentPageUrl, pageNumber);
            }
            else
            {
                anchor.Href = string.Format(CultureInfo.InvariantCulture, "{0}?page={1}", this.CurrentPageUrl, pageNumber);
            }

            string title = string.Format(Thread.CurrentThread.CurrentCulture, Titles.PageN, pageNumber);
            anchor.Title = title;

            return anchor;
        }

        private ScrudPagerAnchor GetIconAnchor(string cssClass, string iconCssClass, int pageNumber)
        {
            ScrudPagerAnchor anchor = new ScrudPagerAnchor();
            anchor.CssClass = cssClass;
            anchor.IconCssClass = iconCssClass;

            if (this.QueryString == "modal=1&CallBackFunctionName=processCallBackActions&AssociatedControlId=PartyIdHidden")
            {
                anchor.Href = string.Format(CultureInfo.InvariantCulture, "{0}?page={1}&modal=1&CallBackFunctionName=processCallBackActions&AssociatedControlId=PartyIdHidden", this.CurrentPageUrl, pageNumber);
                return anchor;
            }

            if (this.QueryString == (string.Format(CultureInfo.InvariantCulture, "page={0}&modal=1&CallBackFunctionName=processCallBackActions&AssociatedControlId=PartyIdHidden", this.CurrentPage)))
            {
                anchor.Href = string.Format(CultureInfo.InvariantCulture, "{0}?page={1}&modal=1&CallBackFunctionName=processCallBackActions&AssociatedControlId=PartyIdHidden", this.CurrentPageUrl, pageNumber);
                return anchor;
            }

            if (pageNumber > 0)
            {
                anchor.Href = string.Format(CultureInfo.InvariantCulture, "{0}?page={1}", this.CurrentPageUrl, pageNumber);
            }

            return anchor;
        }
    }
}
