using System.Globalization;

namespace Bzs.Blazor.Demo.Client;

internal static class FoundationCopy
{
    private static bool Chinese => DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name);
    public static string Elevated => Chinese ? "卡片层" : "Elevated";
    public static string Modal => Chinese ? "模态层" : "Modal";
    public static string ExtraSmall => Chinese ? "特小" : "Extra small";
    public static string ExtraLarge => Chinese ? "特大" : "Extra large";
    public static string Density => Chinese
        ? "自动密度以主要指针为准。触控屏使用宽松间距，鼠标使用紧凑间距。手动选择优先。"
        : "Auto follows the primary pointer. Touch uses comfortable spacing and a mouse uses compact spacing. Your choice takes precedence.";
}
