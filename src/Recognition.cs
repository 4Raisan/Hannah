using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;
using ZXing;
using ZXing.Common;

namespace Hannah;

internal sealed record Observation(string? Otp, string? Pin, bool HasQr, bool Announcement, string? RawText = null);

internal sealed class Recognition
{
    private readonly OcrEngine engine = OcrEngine.TryCreateFromUserProfileLanguages()
        ?? OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"))
        ?? throw new InvalidOperationException("Windows OCR has no installed language. Enable English OCR in Windows language settings.");
    private readonly BarcodeReaderGeneric qr = new()
    {
        Options = new DecodingOptions { PossibleFormats = [BarcodeFormat.QR_CODE], TryHarder = true }
    };

    internal async Task<Observation> ReadAsync(Bitmap frame, bool decodeQr = true)
    {
        var (result, bytes, width, height) = await RecognizeBitmapAsync(frame);
        string? otp = null, pin = null;
        bool hasQr = false;
        if (decodeQr)
        {
            var barcode = qr.Decode(new RGBLuminanceSource(bytes, width, height, RGBLuminanceSource.BitmapFormat.BGRA32));
            hasQr = Uri.TryCreate(barcode?.Text, UriKind.Absolute, out var uri) &&
                uri.Scheme == Uri.UriSchemeHttps && uri.Host.Equals("attendance.sltc.ac.lk", StringComparison.OrdinalIgnoreCase);
        }

        string rawText = result.Text ?? "";
        bool announcement = Regex.IsMatch(rawText, @"\bmark\s+(?:(?:your|the|our)\s+)?attendance\b", RegexOptions.IgnoreCase);

        return new(otp, pin, hasQr, announcement, rawText);
    }

    private async Task<(OcrResult Result, byte[] Bytes, int Width, int Height)> RecognizeBitmapAsync(Bitmap frame)
    {
        double scale = Math.Min(1, OcrEngine.MaxImageDimension / (double)Math.Max(frame.Width, frame.Height));
        using var resized = scale < 1 ? new Bitmap(frame, new Size((int)(frame.Width * scale), (int)(frame.Height * scale))) : null;
        var image = resized ?? frame;
        var bytes = new byte[image.Width * image.Height * 4];
        var data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < image.Height; y++)
                Marshal.Copy(data.Scan0 + y * data.Stride, bytes, y * image.Width * 4, image.Width * 4);
        }
        finally { image.UnlockBits(data); }

        using var writer = new DataWriter();
        writer.WriteBytes(bytes);
        using var bitmap = new SoftwareBitmap(BitmapPixelFormat.Bgra8, image.Width, image.Height, BitmapAlphaMode.Ignore);
        bitmap.CopyFromBuffer(writer.DetachBuffer());
        var result = await engine.RecognizeAsync(bitmap);
        return (result, bytes, image.Width, image.Height);
    }

}
