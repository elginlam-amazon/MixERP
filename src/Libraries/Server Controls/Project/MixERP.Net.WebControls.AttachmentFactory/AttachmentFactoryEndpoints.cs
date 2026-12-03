using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MixERP.Net.WebControls.AttachmentFactory.Handlers;

namespace MixERP.Net.WebControls.AttachmentFactory
{
    /// <summary>
    ///     HTTP endpoints contributed by the attachment control. The host calls
    ///     <c>app.MapAttachmentFactoryEndpoints().RequireAuthorization()</c>. The routes are the original Web.config
    ///     handler paths, which are stored in the config.attachment_factory table (UploadHandlerUrl,
    ///     UndoUploadServiceUrl) and therefore must not change.
    /// </summary>
    [CLSCompliant(false)]
    public static class AttachmentFactoryEndpoints
    {
        public const string UploadHandlerPath = "/FileUploadHanlder.ashx";
        public const string UndoUploadPath = "/FileUploadHanlder.asmx/UndoUpload";

        public static RouteGroupBuilder MapAttachmentFactoryEndpoints(this IEndpointRouteBuilder endpoints)
        {
            if (endpoints == null)
            {
                throw new ArgumentNullException(nameof(endpoints));
            }

            RouteGroupBuilder group = endpoints.MapGroup(string.Empty);

            // Web.config registered the handler with verb="*". The jQuery XHR2 client posts multipart form data
            // without an antiforgery token, so antiforgery validation is disabled for this endpoint (as WebForms
            // handlers never validated one).
            group.Map(UploadHandlerPath, (RequestDelegate)(context => new FileUploadHanlder().ProcessRequestAsync(context)))
                .DisableAntiforgery();

            // ASMX [WebMethod] UndoUpload: jQuery $.post sends form-urlencoded "uploadedFilesJson"; the response is the
            // ASMX XML envelope that AttachmentFactory.js reads with $(data).find("boolean").text().
            group.MapPost(UndoUploadPath, (RequestDelegate)UndoUploadAsync)
                .DisableAntiforgery();

            return group;
        }

        private static async Task UndoUploadAsync(HttpContext context)
        {
            string uploadedFilesJson = string.Empty;

            if (context.Request.HasFormContentType)
            {
                IFormCollection form = await context.Request.ReadFormAsync(context.RequestAborted).ConfigureAwait(false);
                uploadedFilesJson = form["uploadedFilesJson"].ToString();
            }
            else if (context.Request.Query.ContainsKey("uploadedFilesJson"))
            {
                uploadedFilesJson = context.Request.Query["uploadedFilesJson"].ToString();
            }

            bool result = new UploadService(context).UndoUpload(uploadedFilesJson);

            string xml = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<boolean xmlns=\"http://tempuri.org/\">" +
                         (result ? "true" : "false") + "</boolean>";

            context.Response.ContentType = "text/xml; charset=utf-8";
            await context.Response.WriteAsync(xml, context.RequestAborted).ConfigureAwait(false);
        }
    }
}
