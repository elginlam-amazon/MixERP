# MixERP.Net.WebControls.AttachmentFactory — migration notes

.NET Framework 4.5.1 WebForms server control + HTTP handlers → net10.0 Razor class library
(`Microsoft.NET.Sdk.Razor`), Blazor Server target family.

## Old → new API

| Before (WebForms) | After (Blazor / ASP.NET Core) |
|---|---|
| `public sealed partial class Attachment : CompositeControl` | Razor component `Attachment` (`Attachment.razor` + partial classes in `Attachment/*.cs`). Use as `<Attachment Catalog="@catalog" ShowSaveButton="true|false" Count="n" />`. |
| `new Attachment(catalog) { ShowSaveButton = .. }` | `<Attachment Catalog="@catalog" ShowSaveButton="false" />` (the `Attachment(string catalog)` constructor still exists for non-component callers; Blazor uses the parameterless one). |
| `ShowSaveButton`, `Count`, `Catalog` properties | `[Parameter]` properties with the same names and types. `Count` 0 still means 5 rows. |
| `CreateChildControls()` / `RecreateChildControls()` / `Render(HtmlTextWriter)` | `OnParametersSet` runs RegisterJavascript → AddJavascript → CheckPermission; `RenderContents()` builds upload panel → buttons → warning label → hidden field (original order). |
| `Dispose()` override | `@implements IDisposable`, same idempotent `disposed` guard. |
| `JSUtility.AddJSReference(this.Page, ...)` / `PageUtility.RegisterJavascript(..., this.Page, true)` | Same calls against the injected `ClientPageRegistry`; `ClientPageRegistry.FlushAsync(IJSRuntime)` in `OnAfterRenderAsync(firstRender)` for interactive rendering. |
| `[assembly: WebResource(...)]` + WebResource.axd | `<EmbeddedResource LogicalName=...>` (names unchanged), served at `GET /_mixerp/scripts/MixERP.Net.WebControls.AttachmentFactory/MixERP.Net.WebControls.AttachmentFactory.ajax-file-upload.js` and `.../MixERP.Net.WebControls.AttachmentFactory.AttachmentFactory.js` by `MapCommonEmbeddedScripts()`. |
| `FileUploadHanlder : IHttpHandler` (`FileUploadHanlder.ashx`) | `FileUploadHanlder.ProcessRequestAsync(HttpContext)`, mapped at `/FileUploadHanlder.ashx` (all verbs). |
| `Handlers.UploadService : WebService, IHttpHandlerFactory` (`FileUploadHanlder.asmx/UndoUpload`) | `Handlers.UploadService.UndoUpload(string)` mapped at `POST /FileUploadHanlder.asmx/UndoUpload`; returns the same ASMX XML body `<boolean xmlns="http://tempuri.org/">true</boolean>` (`text/xml`). |
| `UploadService.GetAttachmentCollection(json)` (JavaScriptSerializer) | Same static signature, Newtonsoft `JToken`. Null/empty JSON → empty collection. |

The endpoint URLs are unchanged because `config.attachment_factory` stores `~/FileUploadHanlder.ashx` and
`~/FileUploadHanlder.asmx/UndoUpload`.

## Removed attributes / plumbing

- `[ToolboxData]` — WebForms designer only.
- `[AspNetHostingPermission]`, `[PermissionSet]` — Code Access Security does not exist on .NET.
- `[WebService]`, `[WebServiceBinding]`, `[ScriptService]`, `[ScriptMethod]`, `GetHandler`/`ReleaseHandler`
  (reflection into `WebServiceHandlerFactory.CoreGetHandler`) — replaced by endpoint routing.
- `IHttpHandler.IsReusable` — irrelevant for endpoint delegates.
- `PerformSubstitution=true` — neither script contains `<%= WebResource() %>` tokens.

## Static-id contract

Selected by `AttachmentFactory.js` and the consumers' scripts; must not change:
FileUploads, CommentTextBox{i}, FileUpload{i} (`name="file"`), BrowseButton{i}, Progress{i}, FilePath{i},
UploadButton, UndoButton, SaveButton (only when `ShowSaveButton`), WarningLabel, UploadedFilesHidden.
CSS classes `browse`, `upload`, `comment`, `path` are unchanged.

## Script change

`AttachmentFactory.js` used `$(window).load(...)` to bind the browse buttons. That event never fires when the
script is injected after page load (Blazor interactive `FlushAsync`), and `.load()` is removed in jQuery 3. The
binding now runs immediately when `document.readyState === "complete"`, otherwise on `$(window).on("load")`.

`ClientPageRegistry` delivers each script once per circuit, so a second Attachment mount in the same session
(interactive navigation) would leave the new buttons unbound. The bindings (browse, file change, Upload, Undo) are
now namespaced `.attachment` handlers applied with `off().on()` and exposed as
`window.initializeAttachmentFactory()`. The component calls that function (if defined) after `FlushAsync` on every
first render. The first-load timing is the same as before: Upload/Undo bind at script execution, file inputs on
DOM ready, browse buttons on window load. Selectors, ids, globals (`uploadedFilesHidden`,
`uploadButtonCallback`, `resetAttachmentForm`) and messages are unchanged. `ajax-file-upload.js` is unchanged.

## Server-side robustness

- `GetAttachmentCollection` parses with `DateParseHandling.None`, so ISO-date-looking comments and file names
  stay as text (JavaScriptSerializer did not convert them).
- The upload handler normalizes `\` to `/` before `Path.GetFileName`, so client full paths
  (`C:\fakepath\a.pdf`) are stripped on Linux as they were on Windows.

## Attachments directory / path mapping

`AttachmentsDirectory` is a virtual path (`/Resource/Static/Attachments/`). The endpoints map it with
`Helpers.ConfigurationHelper.MapPath(HttpContext, path)` = content root + path (path base, `~` and leading `/`
stripped) — the same directory `FileSystemHelper.IsDirectoryWritable` probes. On Linux `PageUtility.MapPath`
would treat `/Resource/...` as a physical root path, so it is not used here. The directory must exist under the
content root and be writable by the app.

## Security hardening

`UndoUpload` deletes files named by the browser. It now only deletes files whose full path is inside the
attachments directory (path traversal such as `../../appsettings.json` is ignored). Legitimate requests are
unaffected: the upload handler only returns bare file names.

## Host contract (FrontEnd Program.cs)

- `builder.Services.AddScoped<ClientPageRegistry>()` (injected by the component).
- `app.MapCommonEmbeddedScripts()` and the i18n `Resources.js` endpoint (`MapI18nResources()`); the script uses
  `Resources.Messages.InvalidFile/UploadFilesDeleted`, `Resources.Questions.AreYouSure`, `Resources.Warnings.DuplicateFiles`.
- `app.MapAttachmentFactoryEndpoints().RequireAuthorization();` — the original handlers had no explicit
  authorization rule but depend on a signed-in session (`AppUsers.GetCurrentUserDB()`). Both endpoints call
  `.DisableAntiforgery()` because the legacy jQuery client sends no antiforgery token.
- Session/auth middleware needed by `AppUsers.GetCurrentUserDB()`; `HttpContextProvider.Configure(...)`.
- Upload size: Web.config allowed 1 GB (`maxAllowedContentLength`/`maxRequestLength`). Set Kestrel
  `MaxRequestBodySize = 1073741824` and `FormOptions.MultipartBodyLengthLimit = 1073741824`.
- jQuery, `$.notify`, `isNullOrWhiteSpace` globals; optional `uploadButtonCallback` hook.
- RCL wiring: the component has no `@page`, so no Router `AdditionalAssemblies` / `AddAdditionalAssemblies`
  entries are needed. The host must reference this RCL (transitively via Finance/BackOffice/StockTransactionFactory).

## Consumers (adapted in their own steps)

- `MixERP.Net.WebControls.StockTransactionFactory/Control/Form/Attachment.cs` — `new Attachment(catalog){ShowSaveButton=false}` → `<Attachment Catalog=... ShowSaveButton="false" />`.
- FrontEnd `Modules/Finance/Entry/JournalVoucher.ascx.cs` — `new Attachment(catalog)` → `<Attachment Catalog=... />`.
- FrontEnd `Modules/BackOffice/AttachmentManager.ascx.cs` — `ShowSaveButton = true` → `<Attachment Catalog=... ShowSaveButton="true" />`.
- FrontEnd `Web.config` handler registrations for `FileUploadHanlder.ashx` / `FileUploadHanlder.asmx` are replaced by `MapAttachmentFactoryEndpoints()`.

## Background jobs / startup tasks / cache invalidation

None in this project.
