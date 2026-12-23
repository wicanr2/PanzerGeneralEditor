using System;
using System.Text;
using Avalonia;

namespace PGEdit.Avalonia;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // 註冊 EQP 名稱使用的 CP950 / 437 / 850 / 1252，與介面語言無關。
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
