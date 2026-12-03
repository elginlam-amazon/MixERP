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

namespace MixERP.Net.WebControls.ScrudFactory
{
    public partial class ScrudForm
    {
        //Render state of the former descriptionLabel / titleLabel Label controls and the ruler.
        private bool descriptionLabelCreated;
        private string descriptionLabelCssClass;
        private string descriptionLabelText;
        private string pageTitle;
        private bool rulerCreated;
        private bool titleLabelCreated;
        private string titleDivCssClass;
        private string titleLabelText;

        /// <summary>
        ///     Adds the ruler: <c>&lt;div class="ui divider"&gt;&lt;/div&gt;</c> (formerly an "hr").
        ///     It is rendered by ScrudForm.razor.
        /// </summary>
        private void AddRuler()
        {
            this.rulerCreated = true;
        }

        /// <summary>
        ///     Adds the description label: <c>&lt;span style="display:block;"&gt;</c>. The class and the text are
        ///     applied by <see cref="LoadDescription" />.
        /// </summary>
        private void AddDescription()
        {
            this.descriptionLabelCreated = true;
            this.descriptionLabelCssClass = null;
            this.descriptionLabelText = null;
        }

        /// <summary>
        ///     Adds the title: <c>&lt;div class="{TitleLabelCssClass}"&gt;&lt;span id="TitleLabel"&gt;&lt;/span&gt;&lt;/div&gt;</c>.
        /// </summary>
        private void AddTitle()
        {
            this.titleLabelCreated = true;
            this.titleDivCssClass = this.GetTitleLabelCssClass();
        }

        private void LoadDescription()
        {
            if (!string.IsNullOrWhiteSpace(this.Description))
            {
                this.descriptionLabelCssClass = this.GetDescriptionCssClass();
                this.descriptionLabelText = this.Description;
            }
        }

        private void LoadTitle()
        {
            this.titleLabelText = this.Text;

            //Formerly Page.Title = Text; rendered through <PageTitle> in ScrudForm.razor.
            this.pageTitle = this.Text;
        }
    }
}
