# Image codecs

Date: 2026-12-04
Status: Accepted

ImageSharp 2.1.13 produces five NuGet vulnerability warnings. The project requires
permissive dependencies, and the user selected replacement of the library.

Use SkiaSharp 4.151.1 with the matching Linux native package. Both packages declare
MIT licences. Keep their licence and bundled native notices in published output.
Windows uses the matching transitive Win32 native package.

Uploads, URL downloads and barcode photos share a bounded decoder. It checks declared
dimensions before allocating pixel storage and rejects incomplete decodes. Apply all
eight EXIF orientation values, then encode a fresh raster without source metadata.
JPEG input remains JPEG; PNG, GIF, BMP and WebP input becomes PNG. Animated input uses
its first frame. TIFF and other formats unsupported by the installed codec are rejected
with the existing invalid-image error; export those images as PNG or JPEG first.

Stored images and existing thumbnail caches remain unchanged. New sanitized bytes may
have different hashes from images encoded by the previous library. Deduplication remains
deterministic within the new encoder, but an upload matching an older stored image can
create a second record.

Acceptance covers metadata removal, every EXIF transform, transparency, common input
formats, crop geometry, thumbnail dimensions, malformed input, size limits and barcode
photos. Windows and Linux test results and deployment checks are tracked separately;
a successful build alone does not establish native codec compatibility.

Review when changing codec versions or the supported input formats. Owner: maintainer.
