using System;
using System.Globalization;
using System.IO;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using MixERP.Net.Common;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    /// <summary>
    ///     File attachment uploader. Usage: <c>&lt;Attachment Catalog="@catalog" ShowSaveButton="true" /&gt;</c>.
    ///     The client-side behaviour lives in the embedded ajax-file-upload.js and AttachmentFactory.js, served by
    ///     <c>MapCommonEmbeddedScripts()</c> and registered through <see cref="ClientPageRegistry" />.
    /// </summary>
    [CLSCompliant(false)]
    public sealed partial class Attachment : ComponentBase, IDisposable
    {
        private const string ReinitializeScript = "if (typeof window.initializeAttachmentFactory === 'function') { window.initializeAttachmentFactory(); }";

        /// <summary>
        ///     Parameterless constructor used by the Blazor renderer.
        /// </summary>
        /// <remarks>
        ///     Marked as the activation constructor: the component also has a convenience (string catalog) constructor,
        ///     and the Blazor component activator (ActivatorUtilities) rejects ambiguous public constructors.
        /// </remarks>
        [ActivatorUtilitiesConstructor]
        public Attachment()
        {
        }

        public Attachment(string catalog)
        {
            this.Catalog = catalog;
        }

        [Inject]
        private ClientPageRegistry Registry { get; set; }

        [Inject]
        private IJSRuntime JS { get; set; }

        /// <summary>
        ///     Ports the non-markup part of CreateChildControls, in the original order:
        ///     RegisterJavascript, AddJavascript, CheckPermission. The markup (upload panel, buttons,
        ///     warning label, hidden fields) is built by <see cref="RenderContents" />.
        /// </summary>
        protected override void OnParametersSet()
        {
            this.RegisterJavascript();
            this.AddJavascript();
            this.CheckPermission();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender)
            {
                return;
            }

            // Interactive rendering: the markup now exists in the DOM, so execute the registered
            // scripts once (static rendering emits them through the layout's RenderScripts()).
            try
            {
                await this.Registry.FlushAsync(this.JS).ConfigureAwait(true);

                // The scripts are delivered once per circuit. When this component is mounted again (interactive
                // navigation to another page with an attachment panel) AttachmentFactory.js has already run and
                // bound the previous elements, so re-apply its (idempotent) bindings to the new markup. On the
                // first mount the function does not exist yet and the freshly injected script binds by itself.
                await this.JS.InvokeVoidAsync("eval", ReinitializeScript).ConfigureAwait(true);
            }
            catch (JSDisconnectedException)
            {
                // The circuit was closed before the scripts could run; there is no page to bind to.
            }
        }

        /// <summary>
        ///     Builds the former PlaceHolder content in the same order as the original CreateChildControls:
        ///     upload panel, buttons, warning label and hidden fields.
        /// </summary>
        private string RenderContents()
        {
            HtmlContentBuilder placeHolder = new HtmlContentBuilder();

            this.CreateUploadPanel(placeHolder);
            this.CreateButtons(placeHolder);
            this.CreateWarningLabel(placeHolder);
            CreateHiddenFields(placeHolder);

            using (StringWriter writer = new StringWriter(CultureInfo.InvariantCulture))
            {
                placeHolder.WriteTo(writer, HtmlEncoder.Default);
                return writer.ToString();
            }
        }
    }
}
