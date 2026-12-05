# Third-party notices

Stashographer is MIT-licensed and depends only on permissive (non-copyleft) components.

| Component | License | Use |
|-----------|---------|-----|
| DnaX.Uploads 10.0.0-alpha.7 | MIT | Browser-owned, circuit-independent chunked uploads with resume and recovery; package vendored from the Wixely/DnaX `v10.0.0-alpha.7` release (SHA-256 `268E99ACFF4B033C7D0B1D37CFD6C7529953717EAEE35488B3FFFC9B54658308`) |
| MudBlazor | MIT | UI component library, theming (light/dark) |
| Dapper | Apache-2.0 | Micro-ORM for data access |
| Microsoft.Data.Sqlite | MIT | SQLite ADO.NET provider |
| SQLitePCLRaw.lib.e_sqlite3 | Public domain (SQLite) / Apache-2.0 wrapper | Native SQLite engine, pinned to latest |
| QRCoder | MIT | Server-side QR code generation for container labels |
| ZXing.Net | Apache-2.0 | Local server-side barcode decoding from fallback camera photos |
| SkiaSharp / SkiaSharp.NativeAssets.Linux.NoDependencies 4.151.1 | MIT; bundled codec notices retained | Image decoding, EXIF orientation, sanitization, crops, thumbnails and barcode photos |
| Microsoft.Extensions.AI / .OpenAI | MIT | Optional AI enrichment over the OpenAI protocol |
| ModelContextProtocol.AspNetCore | Apache-2.0 | Stateless Streamable HTTP MCP server and tools |
| ASP.NET Core / Blazor (Microsoft.*) | MIT | Web framework |

Live browser barcode scanning uses the native [`BarcodeDetector`](https://developer.mozilla.org/docs/Web/API/BarcodeDetector)
Web API where available. When it is unavailable, ZXing.Net decodes a still camera image on
the Stashographer server; the image is neither persisted nor sent to an external service.

External data sources (no bundled code, used at runtime over HTTP):

- Open Food Facts — grocery barcode metadata (open data).
- Open Library — book metadata by ISBN (open data).

SkiaSharp package provenance: release `4.151.1`, upstream commit
`279f93f4ffa7f9fe4e9c0bc298bedc3c9e439764`. The package licence and bundled
native notices are retained under `src/Stashographer/ThirdParty/SkiaSharp` and copied
to published output. Native Windows assets are supplied by the matching transitive package.
