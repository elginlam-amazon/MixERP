using System.Collections.Generic;
using Microsoft.AspNetCore.Components;

namespace MixERP.Net.WebControls.Flag
{
    public partial class FlagControl
    {
        private List<Entities.Core.FlagType> flagTypes;
        private string selectedFlagTypeValue;

        [Parameter]
        public string Catalog { get; set; }

        [Parameter]
        public string AssociatedControlId { get; set; }

        [Parameter]
        public string CssClass { get; set; }

        [Parameter]
        public string ID { get; set; }

        [Parameter]
        public string OnClientClick { get; set; }
    }
}
