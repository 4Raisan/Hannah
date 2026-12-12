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
        var otp = DigitBeside(result, "OTP", 4);
        var pin = DigitBeside(result, "Verification", 2);
        bool hasQr = false;
        if (decodeQr)
        {
            var barcode = qr.Decode(new RGBLuminanceSource(bytes, width, height, RGBLuminanceSource.BitmapFormat.BGRA32));
            hasQr = Uri.TryCreate(barcode?.Text, UriKind.Absolute, out var uri) &&
                uri.Scheme == Uri.UriSchemeHttps && uri.Host.Equals("attendance.sltc.ac.lk", StringComparison.OrdinalIgnoreCase);
        }

        string rawText = result.Text ?? "";
        bool announcement = Regex.IsMatch(rawText, @"\bmark\s+(?:(?:your|the|our)\s+)?attendance\b", RegexOptions.IgnoreCase);

        if ((otp == null || pin == null) && (hasQr || otp != null || pin != null))
        {
            using var retryCrop = CropLowerUpscaled(frame);
            if (retryCrop != null)
            {
                var (retryResult, _, _, _) = await RecognizeBitmapAsync(retryCrop);
                otp ??= DigitBeside(retryResult, "OTP", 4);
                pin ??= DigitBeside(retryResult, "Verification", 2);
                if (string.IsNullOrWhiteSpace(rawText)) rawText = retryResult.Text ?? "";
            }
        }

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

    private static Bitmap? CropLowerUpscaled(Bitmap frame)
    {
        if (frame.Width < 120 || frame.Height < 120) return null;
        int startY = (int)(frame.Height * 0.35);
        int cropH = frame.Height - startY;
        if (cropH < 60) return null;

        double maxFactor = OcrEngine.MaxImageDimension / (double)Math.Max(frame.Width, cropH);
        double scale = Math.Min(2.0, maxFactor);
        if (scale <= 1.05) return null;

        int destW = Math.Max(1, (int)Math.Round(frame.Width * scale));
        int destH = Math.Max(1, (int)Math.Round(cropH * scale));
        var upscaled = new Bitmap(destW, destH, PixelFormat.Format32bppArgb);
        try
        {
            using var g = Graphics.FromImage(upscaled);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(frame, new Rectangle(0, 0, destW, destH), new Rectangle(0, startY, frame.Width, cropH), GraphicsUnit.Pixel);
            return upscaled;
        }
        catch
        {
            upscaled.Dispose();
            return null;
        }
    }

    private static string? DigitBeside(OcrResult result, string label, int length) =>
        ExtractCode(result.Lines.Select(line => line.Text).ToArray(), label, length);

    internal static string? ExtractCode(IReadOnlyList<string> lines, string label, int length)
    {
        var pattern = new Regex(
            $@"\b{label}\s*Code[^0-9øØ\r\n]{{0,12}}?(?<raw>[0-9øØOoIl|](?:[ \t]?[0-9øØOoIl|]){{{length - 1}}})(?![0-9A-Za-zøØ])",
            RegexOptions.IgnoreCase);
        var lineMatches = MatchCodes(lines, pattern, length);
        if (lineMatches.Length > 0) return lineMatches.Length == 1 ? lineMatches[0] : null;
        if (lines.Count < 2) return null;

        var pairs = Enumerable.Range(0, lines.Count - 1)
            .Select(index => $"{lines[index]} {lines[index + 1]}")
            .ToArray();
        var pairMatches = MatchCodes(pairs, pattern, length);
        if (pairMatches.Length > 0) return pairMatches.Length == 1 ? pairMatches[0] : null;
        if (lines.Count < 3) return null;

        var triples = Enumerable.Range(0, lines.Count - 2)
            .Select(index => $"{lines[index]} {lines[index + 1]} {lines[index + 2]}")
            .ToArray();
        var tripleMatches = MatchCodes(triples, pattern, length);
        return tripleMatches.Length == 1 ? tripleMatches[0] : null;
    }

    private static string[] MatchCodes(IEnumerable<string> texts, Regex pattern, int length) =>
        texts.Select(text => pattern.Match(text))
            .Where(match => match.Success)
            .Select(match => NormalizeDigits(match.Groups["raw"].Value, length))
            .OfType<string>()
            .Distinct()
            .Take(2)
            .ToArray();

    private static string? NormalizeDigits(string raw, int length)
    {
        Span<char> buffer = stackalloc char[length];
        int count = 0;
        bool hasDigitOrSlashedZero = false;
        foreach (char c in raw)
        {
            if (c is ' ' or '\t') continue;
            if (count >= length) return null;
            if (char.IsAsciiDigit(c))
            {
                buffer[count++] = c;
                hasDigitOrSlashedZero = true;
            }
            else if (c is 'ø' or 'Ø')
            {
                buffer[count++] = '0';
                hasDigitOrSlashedZero = true;
            }
            else if (c is 'O' or 'o')
            {
                buffer[count++] = '0';
            }
            else if (c is 'I' or 'l' or '|')
            {
                buffer[count++] = '1';
            }
            else
            {
                return null;
            }
        }
        return count == length && hasDigitOrSlashedZero ? new string(buffer) : null;
    }
}
