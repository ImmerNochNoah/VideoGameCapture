# Third-party notices

{{PROJECT_NAME}} is {{LICENCE}} licensed and builds on the following open-source work, each under its
own licence. Add a row whenever you add a package, vendor a library, or bundle a font, icon or
image; remove it when the component goes. Mark components used only in tests or builds.

<!-- Delete the example rows that do not apply, then add your own. -->

| Component | Use | Licence |
| --- | --- | --- |
| [Windows App SDK](https://github.com/microsoft/WindowsAppSDK) | WinUI 3 (Windows) | MIT |
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) | UI (Linux) | MIT |
| [SkiaSharp](https://github.com/mono/SkiaSharp) / HarfBuzzSharp | Rendering and text shaping, through Avalonia (Linux) | MIT |
| [Velopack](https://github.com/velopack/velopack) | Installer, in-place upgrades{{ and self-update}} (Windows) | MIT |
| [Microsoft.Data.Sqlite](https://github.com/dotnet/efcore) / SQLitePCLRaw | Local database | MIT / Apache-2.0 |
| [xUnit](https://github.com/xunit/xunit) | Tests only, not shipped | Apache-2.0 |
| [Archivo](https://github.com/Omnibus-Type/Archivo) | Font | SIL Open Font License 1.1 (see `{{FONTS_PATH}}/Archivo-LICENSE.txt`) |
| [Geist and Geist Mono](https://github.com/vercel/geist-font) | Fonts | SIL Open Font License 1.1 (see `{{FONTS_PATH}}/Geist-LICENSE.txt`, `GeistMono-LICENSE.txt`) |
| {{[Library](https://github.com/owner/repo) version}} | {{What it does here; "vendored in `path`" if copied into the repo}} | {{SPDX licence; "(see `path/LICENSE.txt`)" when its licence file ships beside it}} |

Icons in the interface are from Segoe Fluent Icons, which ships with Windows and is not
redistributed here.

<!--
Rules for this file:
- Every package in a .csproj / package.json that ships with the app has a row.
- Vendored code (copied into the repo) keeps its own LICENSE file beside it, and the row says where.
- Fonts and images keep their licence files beside them.
- A new licence must be compatible with {{LICENCE}}. MIT, BSD, Apache-2.0 and OFL are fine for MIT
  projects; anything GPL, LGPL, "non-commercial" or with no licence needs the owner's decision first.
-->
