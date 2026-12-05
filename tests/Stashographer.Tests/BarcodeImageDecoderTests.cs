using SkiaSharp;

using Stashographer.Services.Inventory;
using Stashographer.Services.Lookup;

namespace Stashographer.Tests;

public class BarcodeImageDecoderTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    public async Task Decodes_jpeg_camera_photo_with_exif_orientation(ushort orientation)
    {
        const string payload = "9780262033848";
        using var bitmap = SKBitmap.Decode(ContainerService.GenerateQrPng(payload));
        using var encoded = new MemoryStream();
        await bitmap.SaveAsJpegAsync(encoded);
        var photo = TestImages.WithExif(encoded.ToArray(), orientation);
        Assert.Equal(payload, await new BarcodeImageDecoder().DecodeAsync(new MemoryStream(photo)));
    }

    [Fact]
    public async Task Rejects_declared_dimension_bomb_before_pixel_allocation()
    {
        using var bitmap = TestImages.Create(1, 1, SKColors.White);
        var bmp = TestImages.Bmp(bitmap);
        BitConverter.GetBytes(100_000).CopyTo(bmp, 18);
        BitConverter.GetBytes(100_000).CopyTo(bmp, 22);
        await Assert.ThrowsAsync<InvalidDataException>(() => new BarcodeImageDecoder().DecodeAsync(new MemoryStream(bmp)));
    }

    [Fact]
    public async Task Decodes_qr_code_from_camera_image_fallback()
    {
        const string payload = "9780262033848";
        var png = ContainerService.GenerateQrPng(payload);

        var decoded = await new BarcodeImageDecoder().DecodeAsync(new MemoryStream(png));

        Assert.Equal(payload, decoded);
    }

    [Fact]
    public async Task Returns_null_when_image_contains_no_barcode()
    {
        using var image = TestImages.Create(240, 160, SKColors.White);
        using var stream = new MemoryStream();
        await image.SaveAsPngAsync(stream);
        stream.Position = 0;

        var decoded = await new BarcodeImageDecoder().DecodeAsync(stream);

        Assert.Null(decoded);
    }
}
