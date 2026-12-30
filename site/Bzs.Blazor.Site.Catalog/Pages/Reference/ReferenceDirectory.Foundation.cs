using Bzs.Blazor.Site.Client.Examples;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Site.Client;

internal static partial class ReferenceDirectory
{
    private static ReferenceEntry[] Foundation() =>
    [
        Entry<ButtonExample>(typeof(BzsButton), "button", "Button", DemoCatalogDestinations.Foundation, "icon",
            new("按钮", "Button"),
            new("改为描边危险操作", "Use a destructive outline"),
            new("触发一次操作。需要跳转到另一页时使用链接。", "Run one command. Use a link to open a different page."),
            new("Variant 选择外观，Color 表示意图。Loading 会阻止重复提交，Click 在操作完成前不会重入。", "Variant sets the treatment and Color conveys intent. Loading blocks another submission. Click ignores re-entry until the handler completes."),
            new("Tab 移到按钮，按空格或回车执行。保留可读的动作名称，避免仅用颜色区分危险操作。", "Tab to the button and press Space or Enter. Use a clear verb so colour is never the only warning.")),
    ];
}
