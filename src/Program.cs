using System.Buffers.Binary;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;

namespace Hannah;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new HannahWindow());
    }
}

internal sealed class HannahWindow : Form
{
    public HannahWindow()
    {
        Text = "Hannah";
        ClientSize = new Size(648, 480);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    }
}
