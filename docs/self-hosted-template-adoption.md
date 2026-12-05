# Self-hosted template adoption

Recorded: 2026-12-05. Review: 2026-12-12. Owner: application maintainer.

This application adopts self-hosted-blazor specification 0.3. The template is copied or forked and its reusable source is vendored into the application; builds require no private runtime library feed. The implementation uses .NET 11 with SDK 11.0.100. The template's configured-listener health fix is revision f89fa1086634071debd7d04a4a6fe6f3a9c58c1e.

The application vendors SelfHosted.AppShell source at revision ca8c540bb77446f7d56d9efba5d4c9b5314cd667. Its vendor-manifest.json records 13 maintained files and their hashes. The Git attributes preserve bytes across checkout. The original product artwork and application authorization remain owned by this repository.

## Compatibility and evidence

The candidate starts from 25b56b8, with the reconciled application/deployment changes and the template adoption. Existing accounts, application data, encryption identity and enabled remote interfaces remain application-owned. Production replacement uses the existing deployment contract with an immutable image and retained rollback material. The deployment evidence below identifies the tested source inputs; release commits can also contain documentation, version and workflow updates.

222 Windows and Linux tests; original cookie, image/key hashes and 14 links preserved; 14 uncached thumbnails rendered by the native Linux library; upload/reload handoff and full-clone restart checked.

The retained runtime build archive has source-manifest SHA-256 064977671e1c14b1f4b7642e827ba5e251545479c38bff6eb1b951b6a96c87c1. Later source-control metadata and this record do not retroactively change that archive identity. The final service-adapter source identity is cb3382c2d52e54096c140403e7a680a6483ea53b79b5a42ca3c028e555b2d4c7 across 279 matching Windows/Linux inputs. Its deployed image is sha256:97dee9398f580fad07c30bc9a16b6b7fda80b18790a65a4b24a96ba4b5057aab. The full Linux suite, strict-host/custom-port clone, original cookie, assets, restart, native health and CA-trusted HTTPS passed. Fresh stopped-state backup and the previous image remain available.

The staged native-health executable also passed Windows acceptance at a fresh custom port with strict host filtering, and returned exit code 1 after the test application stopped.

## Exceptions and remaining work

SkiaSharp 4.151.1 and matching permissively licensed Linux native assets replace ImageSharp. Codec notices accompany publication. TIFF requires conversion to PNG/JPEG; existing stored bytes and caches are preserved. New encoder hashes can differ from older images. Native service adapters and configured-listener health are implemented; final image acceptance/deployment are complete.

For browser consumers, Light/Dark/System, local icon/manifest assets and relevant connection states were exercised during adoption. First-paint capture, complete keyboard traversal and real retry/resume acceptance remain open. No macOS or installed native service-manager support is claimed by this record.

Recommended next action: application maintainer to review the source handoff and deployment evidence. Application maintainer owns broader platform/accessibility acceptance and future template merges. Keep rollback backups and images until the deployment review is accepted.

## Appearance correction, 2026-12-05

This amendment supersedes the earlier appearance policy and deployed identities above. Specification 0.4 follows the computer light/dark preference by default and updates live. If no preference can be determined, the fallback is dark. The original theme button is restored and its existing manual choices remain available. The new selector is removed.

The vendored UI is pinned to a356b8285f6cddd22502f995c8399c743085aa03; the private template is ddce3fc9a34c1aff91020ce8866d8189822e0007. The final deployed image is sha256:cb5087be5f622e118e4467fa95a9b1a9d7133df45db5fc6b4e4cf5fab0eef3e5, with source-manifest SHA-256 67be1c2fa84c2bc52ad61d5493e561e892459f7622f861393a730a1f04b83688 across 279 matching Windows/Linux inputs. Exact manifests are retained in the fleet work directory.

The published image passed cloned-state health, cookie/access, exact local appearance asset and restart checks before replacement. Browser checks cover live light/dark preferences, no-preference dark fallback and the retained-control policy. Actual clicks on the two preserved buttons pass. The shared connection dialog passes all six states in both themes at a mobile viewport. Daybreak, Stashographer and Monkeysphere Web suites pass 67, 222 and 264 tests respectively.

No deployment work remains for this correction. Recommended next action: application maintainer to review release results; users should refresh existing tabs to load the updated shell. Previously documented platform limits remain.
