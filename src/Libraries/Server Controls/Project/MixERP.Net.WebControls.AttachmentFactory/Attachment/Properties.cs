using Microsoft.AspNetCore.Components;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    public sealed partial class Attachment
    {
        [Parameter]
        public bool ShowSaveButton { get; set; }

        [Parameter]
        public int Count { get; set; }

        [Parameter]
        public string Catalog { get; set; }
    }
}
