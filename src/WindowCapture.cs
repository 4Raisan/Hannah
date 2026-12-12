using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Windows.Foundation.Metadata;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using WinRT;

namespace Hannah;

internal static class WindowCapture
{
    private const uint PwRenderFullContent = 0x0002;
    private const uint PwClientAndFullContent = 0x0003;
    private const uint D3D11BgraSupport = 0x20;
    private const uint D3D11SdkVersion = 7;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(nint handle, nint deviceContext, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint handle, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(nint handle, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool ClientToScreen(nint handle, ref Point point);

    [DllImport("combase.dll", CharSet = CharSet.Unicode)]
    private static extern int WindowsCreateString(string sourceString, int length, out nint hstring);

    [DllImport("combase.dll")]
    private static extern int WindowsDeleteString(nint hstring);

    [DllImport("combase.dll")]
    private static extern int RoGetActivationFactory(nint activatableClassId, in Guid iid, out nint factory);

    [DllImport("d3d11.dll")]
    private static extern int D3D11CreateDevice(
        nint adapter, int driverType, nint software, uint flags,
        nint featureLevels, uint featureLevelsCount, uint sdkVersion,
        out nint device, out int featureLevel, out nint immediateContext);

    [DllImport("d3d11.dll")]
    private static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgiDevice, out nint graphicsDevice);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CreateForWindowFn(nint self, nint hwnd, in Guid iid, out nint result);

    internal static (Bitmap Frame, string Method) CaptureWindow(nint hwnd)
    {
        if (!Desktop.IsWindow(hwnd) || !Desktop.IsWindowVisible(hwnd))
            throw new InvalidOperationException("The selected window is unavailable. Refresh capture sources and try again.");
        if (Desktop.IsIconic(hwnd))
            throw new InvalidOperationException("Restore the selected window (you can cover it with other windows, just don't minimize it).");

        if (TryCaptureWgc(hwnd, out string? wgcDiag) is { } wgc)
            return (wgc, "WGC");

        if (TryCapturePrintWindow(hwnd, out string? pwDiag) is { } printed)
            return (printed, "PrintWindow");

        SaveCaptureDiag(hwnd, wgcDiag, pwDiag);
        throw new InvalidOperationException(
            "Selected window blocked isolated capture (never falling back to desktop capture). Make sure the meeting window is open and visible on a display, or pick Display capture intentionally.");
    }

    private static Bitmap? TryCaptureWgc(nint hwnd, out string? diagnostic)
    {
        diagnostic = null;
        try
        {
            if (!GraphicsCaptureSession.IsSupported())
            {
                diagnostic = "WGC unsupported on this Windows session";
                return null;
            }
        }
        catch (Exception error)
        {
            diagnostic = $"IsSupported threw {error.GetType().Name}: {error.Message}";
            return null;
        }

        const string className = "Windows.Graphics.Capture.GraphicsCaptureItem";
        Guid interopGuid = new("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356");
        Guid itemGuid = new("79C3F95B-31F7-4EC2-A464-632EF5D30760");
        Guid dxgiGuid = new("54ec77fa-1377-44e6-8c32-88fd5f44c84c");

        nint hstr = 0, factory = 0, itemPtr = 0, d3dDev = 0, ctx = 0, dxgiDev = 0, winrtDevPtr = 0;
        try
        {
            int hr1 = WindowsCreateString(className, className.Length, out hstr);
            if (hr1 < 0) { diagnostic = $"WindowsCreateString 0x{hr1:X8}"; return null; }

            int hr2 = RoGetActivationFactory(hstr, in interopGuid, out factory);
            if (hr2 < 0 || factory == 0) { diagnostic = $"RoGetActivationFactory 0x{hr2:X8}"; return null; }

            nint vtbl = Marshal.ReadIntPtr(factory);
            var createForWindow = Marshal.GetDelegateForFunctionPointer<CreateForWindowFn>(Marshal.ReadIntPtr(vtbl, 3 * nint.Size));
            int hr3 = createForWindow(factory, hwnd, in itemGuid, out itemPtr);
            if (hr3 < 0 || itemPtr == 0) { diagnostic = $"CreateForWindow 0x{hr3:X8}"; return null; }

            var item = GraphicsCaptureItem.FromAbi(itemPtr);
            if (item == null || item.Size.Width < 200 || item.Size.Height < 150)
            {
                diagnostic = $"Invalid GraphicsCaptureItem size {item?.Size.Width ?? 0}x{item?.Size.Height ?? 0}";
                return null;
            }

            int hr = D3D11CreateDevice(0, 1, 0, D3D11BgraSupport, 0, 0, D3D11SdkVersion, out d3dDev, out _, out ctx);
            if (hr < 0 || d3dDev == 0)
                hr = D3D11CreateDevice(0, 5, 0, D3D11BgraSupport, 0, 0, D3D11SdkVersion, out d3dDev, out _, out ctx);
            if (hr < 0 || d3dDev == 0) { diagnostic = $"D3D11CreateDevice 0x{hr:X8}"; return null; }

            int qiHr = Marshal.QueryInterface(d3dDev, in dxgiGuid, out dxgiDev);
            if (qiHr < 0 || dxgiDev == 0) { diagnostic = $"QueryInterface DXGI 0x{qiHr:X8}"; return null; }

            int devHr = CreateDirect3D11DeviceFromDXGIDevice(dxgiDev, out winrtDevPtr);
            if (devHr < 0 || winrtDevPtr == 0) { diagnostic = $"CreateDirect3D11Device 0x{devHr:X8}"; return null; }

            using var device = MarshalInterface<IDirect3DDevice>.FromAbi(winrtDevPtr);
            if (device == null) { diagnostic = "IDirect3DDevice.FromAbi null"; return null; }

            using var pool = Direct3D11CaptureFramePool.CreateFreeThreaded(
                device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, item.Size);
            using var session = pool.CreateCaptureSession(item);
            if (ApiInformation.IsPropertyPresent("Windows.Graphics.Capture.GraphicsCaptureSession", "IsCursorCaptureEnabled"))
                session.IsCursorCaptureEnabled = false;
            TryDisableCaptureBorder(session);

            var tcs = new TaskCompletionSource<Bitmap>(TaskCreationOptions.RunContinuationsAsynchronously);
            int seenFrames = 0;
            pool.FrameArrived += async (sender, _) =>
            {
                if (tcs.Task.IsCompleted) return;
                try
                {
                    using var frame = sender.TryGetNextFrame();
                    if (frame == null) return;
                    using var surfaceBitmap = await SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface, BitmapAlphaMode.Ignore);
                    var bmp = ToBitmap(surfaceBitmap);
                    seenFrames++;
                    if (IsBlankFrame(bmp) && seenFrames < 3)
                    {
                        bmp.Dispose();
                        return;
                    }
                    if (!tcs.TrySetResult(bmp)) bmp.Dispose();
                }
                catch (Exception error)
                {
                    tcs.TrySetException(error);
                }
            };

            session.StartCapture();
            var bitmap = tcs.Task.WaitAsync(TimeSpan.FromMilliseconds(1500)).GetAwaiter().GetResult();
            if (IsBlankFrame(bitmap))
            {
                bitmap.Dispose();
                diagnostic = $"WGC returned {seenFrames} blank frame(s)";
                return null;
            }
            return bitmap;
        }
        catch (Exception error)
        {
            diagnostic = $"WGC {error.GetType().Name} (0x{error.HResult:X8}): {error.Message}";
            return null;
        }
        finally
        {
            if (winrtDevPtr != 0) Marshal.Release(winrtDevPtr);
            if (dxgiDev != 0) Marshal.Release(dxgiDev);
            if (ctx != 0) Marshal.Release(ctx);
            if (d3dDev != 0) Marshal.Release(d3dDev);
            if (itemPtr != 0) Marshal.Release(itemPtr);
            if (factory != 0) Marshal.Release(factory);
            if (hstr != 0) WindowsDeleteString(hstr);
        }
    }

    private static void TryDisableCaptureBorder(GraphicsCaptureSession session)
    {
        try
        {
            if (ApiInformation.IsPropertyPresent("Windows.Graphics.Capture.GraphicsCaptureSession", "IsBorderRequired"))
                typeof(GraphicsCaptureSession).GetProperty("IsBorderRequired")?.SetValue(session, false);
        }
        catch
        {
            // Older Windows builds without IsBorderRequired ignore silently.
        }
    }

    private static Bitmap? TryCapturePrintWindow(nint hwnd, out string? diagnostic)
    {
        diagnostic = null;
        if (!GetClientRect(hwnd, out var client) || client.Width < 200 || client.Height < 150)
        {
            diagnostic = "GetClientRect too small or unavailable";
            return null;
        }

        // First try client-area capture modes (0x0003 and 0x0001)
        foreach (uint flags in new[] { PwClientAndFullContent, 1u })
        {
            var bmp = CapturePrintWindowRaw(hwnd, client.Width, client.Height, flags);
            if (bmp != null) return bmp;
        }

        // Next try full-window PW_RENDERFULLCONTENT (0x0002) cropped to client rect (required for some hardware-accelerated windows like Zoom)
        if (GetWindowRect(hwnd, out var winRect) && winRect.Width >= client.Width && winRect.Height >= client.Height)
        {
            var clientOrigin = Point.Empty;
            if (ClientToScreen(hwnd, ref clientOrigin))
            {
                using var fullWin = CapturePrintWindowRaw(hwnd, winRect.Width, winRect.Height, PwRenderFullContent)
                    ?? CapturePrintWindowRaw(hwnd, winRect.Width, winRect.Height, 0u);
                if (fullWin != null)
                {
                    int offsetX = Math.Clamp(clientOrigin.X - winRect.Left, 0, Math.Max(0, fullWin.Width - client.Width));
                    int offsetY = Math.Clamp(clientOrigin.Y - winRect.Top, 0, Math.Max(0, fullWin.Height - client.Height));
                    int cropW = Math.Min(client.Width, fullWin.Width - offsetX);
                    int cropH = Math.Min(client.Height, fullWin.Height - offsetY);
                    if (cropW >= 200 && cropH >= 150)
                    {
                        var cropped = fullWin.Clone(new Rectangle(offsetX, offsetY, cropW, cropH), PixelFormat.Format32bppArgb);
                        if (!IsBlankFrame(cropped)) return cropped;
                        cropped.Dispose();
                    }
                }
            }
        }

        diagnostic = "All PrintWindow flag modes returned blank frames";
        return null;
    }

    private static Bitmap? CapturePrintWindowRaw(nint hwnd, int width, int height, uint flags)
    {
        var frame = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        try
        {
            using (var graphics = Graphics.FromImage(frame))
            {
                var dc = graphics.GetHdc();
                try
                {
                    if (!PrintWindow(hwnd, dc, flags))
                    {
                        frame.Dispose();
                        return null;
                    }
                }
                finally
                {
                    graphics.ReleaseHdc(dc);
                }
            }
            if (IsBlankFrame(frame))
            {
                frame.Dispose();
                return null;
            }
            return frame;
        }
        catch
        {
            frame.Dispose();
            return null;
        }
    }

    private static void SaveCaptureDiag(nint hwnd, string? wgcDiag, string? pwDiag)
    {
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hannah");
            Directory.CreateDirectory(folder);
            string line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz} HWND={hwnd} WGC=[{wgcDiag ?? "ok"}] PW=[{pwDiag ?? "ok"}]{Environment.NewLine}";
            File.AppendAllText(Path.Combine(folder, "capture-diag.log"), line);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    private static Bitmap ToBitmap(SoftwareBitmap source)
    {
        int width = source.PixelWidth;
        int height = source.PixelHeight;
        var buffer = new Windows.Storage.Streams.Buffer((uint)(width * height * 4));
        source.CopyToBuffer(buffer);
        var bytes = new byte[buffer.Length];
        using var reader = DataReader.FromBuffer(buffer);
        reader.ReadBytes(bytes);

        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        try
        {
            var data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int rowBytes = width * 4;
                for (int y = 0; y < height; y++)
                    Marshal.Copy(bytes, y * rowBytes, data.Scan0 + y * data.Stride, rowBytes);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    internal static bool IsBlankFrame(Bitmap frame)
    {
        if (frame.Width <= 0 || frame.Height <= 0) return true;
        var data = frame.LockBits(new Rectangle(0, 0, frame.Width, frame.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            const int grid = 20;
            byte firstB = 0, firstG = 0, firstR = 0;
            bool hasFirst = false;
            for (int gy = 0; gy < grid; gy++)
            {
                int y = (int)((long)gy * (frame.Height - 1) / Math.Max(1, grid - 1));
                nint row = data.Scan0 + y * data.Stride;
                for (int gx = 0; gx < grid; gx++)
                {
                    int x = (int)((long)gx * (frame.Width - 1) / Math.Max(1, grid - 1));
                    int offset = x * 4;
                    byte b = Marshal.ReadByte(row, offset);
                    byte g = Marshal.ReadByte(row, offset + 1);
                    byte r = Marshal.ReadByte(row, offset + 2);
                    if (!hasFirst)
                    {
                        firstB = b;
                        firstG = g;
                        firstR = r;
                        hasFirst = true;
                    }
                    else if (b != firstB || g != firstG || r != firstR)
                    {
                        return false;
                    }
                }
            }
            return true;
        }
        finally
        {
            frame.UnlockBits(data);
        }
    }
}
