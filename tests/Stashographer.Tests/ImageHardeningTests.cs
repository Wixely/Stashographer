using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;

using Stashographer.Data.Entities;
using Stashographer.Services.Images;
using Stashographer.Services.Inventory;

namespace Stashographer.Tests;

/// <summary>Sanitizing-ingest behavior: untrusted bytes/URLs never reach disk unprocessed.</summary>
public class ImageHardeningTests
{
    private sealed class StubHostEnv : IHostEnvironment
    {
        public string ApplicationName { get; set; } = "Tests";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public string EnvironmentName { get; set; } = "Test";
    }

    private sealed class RealHttpFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }

    private static ImageService Create(TestDb db, string root, ImageOptions? options = null)
    {
        options ??= new ImageOptions();
        options.RootPath = root;
        return new ImageService(db.Factory, options, new StubHostEnv(), new RealHttpFactory(),
            NullLogger<ImageService>.Instance);
    }

    private static string TempRoot() => Path.Combine(Path.GetTempPath(), $"stash_hard_{Guid.NewGuid():N}");

    [Theory]
    [InlineData(1, "RGBY")]
    [InlineData(2, "GRYB")]
    [InlineData(3, "YBGR")]
    [InlineData(4, "BYRG")]
    [InlineData(5, "RBGY")]
    [InlineData(6, "BRYG")]
    [InlineData(7, "YGBR")]
    [InlineData(8, "GYRB")]
    public async Task All_camera_orientations_preserve_the_visible_corner_order(ushort orientation, string corners)
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            using var input = TestImages.Create(80, 40);
            for (var y = 0; y < input.Height; y++)
                for (var x = 0; x < input.Width; x++)
                    input.SetPixel(x, y, y < 20 ? (x < 40 ? SKColors.Red : SKColors.Lime)
                        : (x < 40 ? SKColors.Blue : SKColors.Yellow));
            var jpeg = TestImages.WithExif(await EncodeAsync(input, "jpeg"), orientation);
            var service = Create(db, root);
            var stored = await service.SaveAsync(new MemoryStream(jpeg), "image/jpeg", "camera.jpg");
            using var output = SKBitmap.Decode(await service.ReadOriginalBytesAsync(stored.Id));
            Assert.Equal(orientation >= 5 ? 40 : 80, output.Width);
            Assert.Equal(orientation >= 5 ? 80 : 40, output.Height);
            var pixels = new[] { output.GetPixel(5, 5), output.GetPixel(output.Width - 6, 5),
                output.GetPixel(5, output.Height - 6), output.GetPixel(output.Width - 6, output.Height - 6) };
            var actual = new string(pixels.Select(p => p.Red > 150
                ? (p.Green > 150 ? 'Y' : 'R') : (p.Green > 150 ? 'G' : 'B')).ToArray());
            Assert.Equal(corners, actual);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Truncated_image_and_malformed_tiff_write_no_originals()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            using var input = TestImages.Create(80, 40, SKColors.Blue);
            var png = await EncodeAsync(input, "png");
            var service = Create(db, root);
            foreach (var bytes in new[] { png[..(png.Length / 2)], new byte[] { 0x49, 0x49, 0x2b, 0, 8, 0, 0, 0, 8, 0, 0, 0 } })
                await Assert.ThrowsAsync<InvalidDataException>(() => service.SaveAsync(new MemoryStream(bytes), "image/png", "invalid.png"));
            Assert.Empty(Directory.GetFiles(Path.Combine(root, "originals")));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Webp_transparency_survives_png_storage_and_thumbnail()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            using var input = TestImages.Create(80, 40);
            input.SetPixel(40, 20, SKColors.Red);
            using var stream = new MemoryStream();
            await TestImages.SaveAsync(input, stream, SKEncodedImageFormat.Webp);
            stream.Position = 0;
            var service = Create(db, root);
            var stored = await service.SaveAsync(stream, "image/webp", "transparent.webp");
            Assert.Equal("image/png", stored.ContentType);
            using var output = SKBitmap.Decode(await service.ReadOriginalBytesAsync(stored.Id));
            Assert.Equal(0, output.GetPixel(0, 0).Alpha);
            var thumbnail = await service.GetThumbnailAsync(stored.Id, 40);
            using var resized = SKBitmap.Decode(thumbnail!.Value.Bytes);
            Assert.Equal(0, resized.GetPixel(0, 0).Alpha);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    private static async Task<byte[]> EncodeAsync(SKBitmap img, string format)
    {
        using var ms = new MemoryStream();
        switch (format)
        {
            case "png": await img.SaveAsPngAsync(ms); break;
            case "jpeg": await img.SaveAsJpegAsync(ms); break;
            case "bmp": return TestImages.Bmp(img);
            case "gif": return Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7");
        }
        return ms.ToArray();
    }

    [Fact]
    public async Task Garbage_bytes_are_rejected()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            var svc = Create(db, root);
            var garbage = Encoding.UTF8.GetBytes("<html><script>alert('nope')</script></html>");
            await Assert.ThrowsAsync<InvalidDataException>(
                () => svc.SaveAsync(new MemoryStream(garbage), "image/png", "evil.png"));
            Assert.Empty(Directory.GetFiles(Path.Combine(root, "originals"))); // nothing written
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Everything_is_reencoded_to_standard_formats()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            var svc = Create(db, root);
            using var img = TestImages.Create(40, 30, new SKColor(10, 20, 30));

            // Non-JPEG sources (bmp/gif) standardize to PNG; JPEG stays JPEG.
            var fromBmp = await svc.SaveAsync(new MemoryStream(await EncodeAsync(img, "bmp")), null, "a.bmp");
            var fromGif = await svc.SaveAsync(new MemoryStream(await EncodeAsync(img, "gif")), null, "a.gif");
            var fromJpeg = await svc.SaveAsync(new MemoryStream(await EncodeAsync(img, "jpeg")), null, "a.jpg");

            Assert.Equal("image/png", fromBmp.ContentType);
            Assert.EndsWith(".png", fromBmp.StorageKey);
            Assert.Equal("image/png", fromGif.ContentType);
            Assert.Equal("image/jpeg", fromJpeg.ContentType);
            Assert.EndsWith(".jpg", fromJpeg.StorageKey);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Metadata_is_stripped_on_ingest()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            var svc = Create(db, root);
            using var img = TestImages.Create(20, 20);
            var input = TestImages.WithExif(await EncodeAsync(img, "jpeg"), artist: "secret metadata");
            var stored = await svc.SaveAsync(new MemoryStream(input), null, "meta.jpg");
            var storedBytes = await svc.ReadOriginalBytesAsync(stored.Id);
            using var reloaded = SKBitmap.Decode(storedBytes!);
            Assert.DoesNotContain("Exif", Encoding.ASCII.GetString(storedBytes!));
            Assert.DoesNotContain("secret metadata", Encoding.ASCII.GetString(storedBytes!));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Camera_orientation_is_applied_before_metadata_is_stripped()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            var svc = Create(db, root);
            using var img = TestImages.Create(40, 20);
            var input = TestImages.WithExif(await EncodeAsync(img, "jpeg"), orientation: 6);
            var stored = await svc.SaveAsync(new MemoryStream(input), null, "portrait.jpg");
            Assert.Equal(20, stored.Width);
            Assert.Equal(40, stored.Height);
            var storedBytes = await svc.ReadOriginalBytesAsync(stored.Id);
            using var reloaded = SKBitmap.Decode(storedBytes!);
            Assert.DoesNotContain("Exif", Encoding.ASCII.GetString(storedBytes!));
            Assert.DoesNotContain("secret metadata", Encoding.ASCII.GetString(storedBytes!));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Oversized_images_are_downscaled_to_the_cap()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            var svc = Create(db, root, new ImageOptions { MaxStoredDimension = 64 });
            using var img = TestImages.Create(128, 96);

            var stored = await svc.SaveAsync(new MemoryStream(await EncodeAsync(img, "png")), null, "big.png");

            Assert.Equal(64, stored.Width);  // long edge capped
            Assert.Equal(48, stored.Height); // aspect preserved
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Payloads_over_the_byte_cap_are_rejected()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            var svc = Create(db, root, new ImageOptions { MaxUploadBytes = 200 });
            using var img = TestImages.Create(64, 64);
            // Pseudo-random noise so the PNG can't compress under the cap.
            for (var y = 0; y < 64; y++)
                for (var x = 0; x < 64; x++)
                    img.SetPixel(x, y, new SKColor((byte)(x * 31 + y * 17), (byte)(x * 7 ^ y * 13), (byte)(x * 3 + y * 41)));
            var png = await EncodeAsync(img, "png");
            Assert.True(png.Length > 200);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => svc.SaveAsync(new MemoryStream(png), null, "big.png"));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Declared_dimension_bombs_are_rejected_before_decode()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            var svc = Create(db, root, new ImageOptions { MaxDecodedPixels = 1000 }); // 1000 px budget
            using var img = TestImages.Create(64, 64); // 4096 declared pixels
            var png = await EncodeAsync(img, "png");

            await Assert.ThrowsAsync<InvalidDataException>(
                () => svc.SaveAsync(new MemoryStream(png), null, "bomb.png"));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Non_http_urls_are_refused()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            var svc = Create(db, root);
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => svc.SaveFromUrlAsync("file:///C:/Windows/System32/config/SAM"));
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => svc.SaveFromUrlAsync("ftp://example.com/x.png"));
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => svc.SaveFromUrlAsync("not a url"));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Item_save_downloads_remote_thumbnail_and_localizes_it()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            var svc = Create(db, root);
            var inventory = new InventoryService(db.Factory, svc);

            using var img = TestImages.Create(30, 30, new SKColor(200, 100, 50));
            var png = await EncodeAsync(img, "png");
            var (port, serverTask) = ServeOnce(png, "image/png");

            var item = await inventory.SaveAsync(new Item
            {
                Name = "Remote-cover book",
                ItemKindId = 2,
                ThumbnailUrl = $"http://127.0.0.1:{port}/cover.png"
            });
            await serverTask;

            Assert.NotNull(item.ImageId);          // localized
            Assert.Null(item.ThumbnailUrl);        // no longer remote
            var persisted = await inventory.GetAsync(item.Id);
            Assert.Equal(item.ImageId, persisted!.ImageId);
            Assert.Null(persisted.ThumbnailUrl);
            Assert.NotNull(await svc.ReadOriginalBytesAsync(item.ImageId!.Value)); // on disk
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task Failed_download_keeps_the_remote_url_fallback()
    {
        await using var db = await TestDb.CreateAsync();
        var root = TempRoot();
        try
        {
            var svc = Create(db, root);
            var inventory = new InventoryService(db.Factory, svc);

            var item = await inventory.SaveAsync(new Item
            {
                Name = "Unreachable cover",
                ItemKindId = 2,
                ThumbnailUrl = "http://127.0.0.1:1/nothing-here.png" // refused instantly
            });

            Assert.Null(item.ImageId);
            Assert.Equal("http://127.0.0.1:1/nothing-here.png", item.ThumbnailUrl); // graceful
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    /// <summary>Minimal one-shot HTTP server (raw socket — no URL ACLs needed on Windows).</summary>
    private static (int Port, Task Server) ServeOnce(byte[] body, string contentType)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var task = Task.Run(async () =>
        {
            try
            {
                using var client = await listener.AcceptTcpClientAsync();
                var stream = client.GetStream();
                var request = new byte[4096];
                await stream.ReadAtLeastAsync(request, minimumBytes: 1); // drain enough to receive the request
                var header = Encoding.ASCII.GetBytes(
                    $"HTTP/1.1 200 OK\r\nContent-Type: {contentType}\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n");
                await stream.WriteAsync(header);
                await stream.WriteAsync(body);
                await stream.FlushAsync();
            }
            finally { listener.Stop(); }
        });
        return (port, task);
    }
}
