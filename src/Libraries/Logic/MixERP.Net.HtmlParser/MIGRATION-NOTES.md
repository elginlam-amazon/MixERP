# MixERP.Net.HtmlParser — migration notes

Migrated from .NET Framework 4.5.1 (legacy csproj) to SDK-style `net10.0-windows`
(`UseWindowsForms=true`, `EnableWindowsTargeting=true` so it builds on Linux).

## Public API change
- `IHtmlImageSerializer.ImageFormat` / `HtmlImageSerializer.ImageFormat` changed from
  `System.Drawing.Imaging.ImageFormat` to `SkiaSharp.SKEncodedImageFormat` (marked `[CLSCompliant(false)]`;
  the interface is `[CLSCompliant(false)]` as well). Reason: MixERP.Net.Common's `ImageHelper`
  (`GetImageFormat`, `GetFileExtension`, `GetEncoder`) now uses `SKEncodedImageFormat`.
  The consumer (`MixERP.Net.WebControls.TransactionChecklist/Helpers/EmailHelper.cs`,
  `ImageFormat = ImageHelper.GetImageFormat(extension)`) compiles unchanged.
- Images are still saved through GDI+ (`Image.Save(path, ImageCodecInfo, null)`) so the original encoding and
  `SetResolution(3200, 3200)` DPI metadata are kept. `ImageSerializer/GdiImageCodec.cs` maps the SkiaSharp format
  to the GDI+ codec exactly as the original Common `ImageHelper.GetEncoder(ImageFormat)` did (null when no codec).

## Virtual path mapping
- `System.Web.Hosting.HostingEnvironment.MapPath` → `MixERP.Net.Common.PageUtility.MapPath`, which resolves `~/`
  paths against the content root configured by the web host via `CommonConfiguration.Configure(config, contentRoot[, pathBase])`.
- If the host has not configured it, the path is treated as null (legacy behaviour outside a hosted app) and
  `MixERPException(Messages.CouldNotDetermineVirtualPathError)` is thrown. A null `TempDirectory` still throws
  `MixERPException(Messages.TempDirectoryNullError)` first.
- The `TempDirectory` used by the consumer (`~/Resource/Temp/Images/`) must exist under the content root.

## Runtime requirements
- Windows only: the host needs the Windows Desktop runtime (WinForms `WebBrowser`, GDI+, STA threads).
  The project builds on Linux, but rendering cannot run there. The assembly declares `[SupportedOSPlatform("windows")]`.

## Dependencies
- Local `lib/HtmlRenderer/*.dll` (HtmlRenderer, HtmlRenderer.WinForms and the unused HtmlRenderer.PdfSharp, plus .pdb
  files and LICENSE) replaced by NuGet `HtmlRenderer.Core` 1.6.1 and `HtmlRenderer.WinForms` 1.6.1 (BSD-3-Clause,
  licence shipped with the package). The `lib/HtmlRenderer` folder was deleted; nothing else referenced it.
- Legacy framework `<Reference>` items (System.Web, System.Drawing, System.Windows.Forms, ...) removed;
  `UseWindowsForms` supplies System.Drawing and System.Windows.Forms.

## Parity enumeration
- Routes/endpoints: N/A (class library).
- Background/startup jobs: none. The STA render threads in `HtmlRendererImageSerializer` and
  `WebBrowserImageSerializer` are started and `Join()`ed synchronously per `Serialize()` call; kept as is.
  Cache invalidation: none.
- Auth rules: N/A.
- Localization: `Messages.TempDirectoryNullError` and `Messages.CouldNotDetermineVirtualPathError` are still used
  with `MixERPException`.
- `ParserType` keeps both `IEWebBrowser` and `HtmlRenderer`.

## Pre-existing behaviour kept verbatim (not fixed)
- `WebBrowserImageSerializer.DocumentCompleted` deletes `browser.Tag` (the image base path), not the `.html` temp file.
- It draws the bitmap onto itself before `DrawToBitmap`.
- The `Application.DoEvents()` pump loop and the commented-out Width/Height lines remain.

## Downstream
- Building the consumer (TransactionChecklist) is out of scope here; it is migrated in its own level and must target
  `net10.0-windows` + `EnableWindowsTargeting` to reference this project.
