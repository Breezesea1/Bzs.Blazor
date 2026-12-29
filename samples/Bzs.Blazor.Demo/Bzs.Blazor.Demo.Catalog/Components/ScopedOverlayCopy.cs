using System.Globalization;

namespace Bzs.Blazor.Demo.Client.Components;

internal static class ScopedOverlayCopy
{
    internal static string Heading => Get("主题作用域内的锚定浮层", "Scoped anchored overlays");
    internal static string Description => Get(
        "选项列表和日历跟随触发控件所在区域的配色、密度和材质。",
        "Option lists and calendars follow the colour, density and material of their trigger’s theme scope.");
    internal static string PageTheme => Get("浅色参照", "Light reference");
    internal static string LocalTheme => Get("局部主题", "Local theme");
    internal static string LightAppearance => Get("浅色 · 宽松 · 玻璃", "Light · Comfortable · Glass");
    internal static string DarkAppearance => Get("深色 · 紧凑 · 实色", "Dark · Compact · Solid");
    internal static string PageWorkspace => Get("参照工作区", "Page workspace");
    internal static string LocalWorkspace => Get("局部工作区", "Local workspace");
    internal static string FindWorkspace => Get("查找工作区", "Find a workspace");
    internal static string ReviewDate => Get("评审日期", "Review date");
    internal static string Studio => Get("工作室", "Studio");
    internal static string Library => Get("资料库", "Library");
    internal static string Workshop => Get("工坊", "Workshop");
    internal static string SwitchAppearance(int seconds) => Get($"{seconds} 秒后切换外观", $"Switch appearance in {seconds} seconds");
    internal static string SwitchPending => Get("即将切换局部主题", "The local theme will switch shortly");
    internal static string SwitchHint => Get(
        "启动切换后，打开局部选项列表或日历，观察浮层随主题变化。",
        "Start the switch, then open the local option list or calendar to watch it change in place.");

    private static string Get(string chinese, string english) =>
        DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? chinese : english;
}
