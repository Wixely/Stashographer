using System.Text;
using SkiaSharp;

namespace Stashographer.Tests;

internal static class TestImages
{
    public static SKBitmap Create(int width, int height, SKColor color = default)
    {
        var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        bitmap.Erase(color);
        return bitmap;
    }

    public static Task SaveAsPngAsync(this SKBitmap image, Stream stream) => SaveAsync(image, stream, SKEncodedImageFormat.Png);
    public static Task SaveAsJpegAsync(this SKBitmap image, Stream stream) => SaveAsync(image, stream, SKEncodedImageFormat.Jpeg);
    public static async Task SaveAsync(SKBitmap bitmap, Stream stream, SKEncodedImageFormat format)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 95);
        await stream.WriteAsync(data.ToArray());
    }

    public static byte[] WithExif(byte[] jpeg, ushort orientation = 1, string artist = "fixture artist")
    {
        var text = Encoding.ASCII.GetBytes(artist + "\0");
        using var payload = new MemoryStream();
        using (var writer = new BinaryWriter(payload, Encoding.ASCII, leaveOpen: true))
        {
            writer.Write(Encoding.ASCII.GetBytes("Exif\0\0II"));
            writer.Write((ushort)42);
            writer.Write(8);
            writer.Write((ushort)2);
            writer.Write((ushort)0x112); writer.Write((ushort)3); writer.Write(1); writer.Write(orientation); writer.Write((ushort)0);
            writer.Write((ushort)0x13b); writer.Write((ushort)2); writer.Write(text.Length); writer.Write(38);
            writer.Write(0);
            writer.Write(text);
        }
        var exif = payload.ToArray();
        using var result = new MemoryStream();
        result.Write(jpeg.AsSpan(0, 2));
        result.WriteByte(0xff); result.WriteByte(0xe1);
        result.WriteByte((byte)((exif.Length + 2) >> 8)); result.WriteByte((byte)(exif.Length + 2));
        result.Write(exif); result.Write(jpeg.AsSpan(2));
        return result.ToArray();
    }

    public static byte[] Bmp(SKBitmap bitmap)
    {
        var stride = (bitmap.Width * 3 + 3) & ~3;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0x4d42); writer.Write(54 + stride * bitmap.Height); writer.Write(0); writer.Write(54);
        writer.Write(40); writer.Write(bitmap.Width); writer.Write(bitmap.Height); writer.Write((ushort)1); writer.Write((ushort)24);
        writer.Write(0); writer.Write(stride * bitmap.Height); writer.Write(0); writer.Write(0); writer.Write(0); writer.Write(0);
        for (var y = bitmap.Height - 1; y >= 0; y--)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                writer.Write(pixel.Blue); writer.Write(pixel.Green); writer.Write(pixel.Red);
            }
            writer.Write(new byte[stride - bitmap.Width * 3]);
        }
        return stream.ToArray();
    }
}
