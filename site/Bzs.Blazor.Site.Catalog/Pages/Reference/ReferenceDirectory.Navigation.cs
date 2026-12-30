using Bzs.Blazor.Site.Client.Examples;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Site.Client;

internal static partial class ReferenceDirectory
{
    private static ReferenceEntry[] Navigation() =>
    [
        Entry<BreadcrumbsExample>(typeof(BzsBreadcrumbs), "breadcrumbs", "Navigation", DemoCatalogDestinations.Layout, "nav-menu",
            new("面包屑", "Breadcrumbs"),
            new("包含项目层级", "Include a project level"),
            new("在层级较深的位置显示返回上级的路径。", "Show the path back to a parent location in a hierarchy."),
            new("Items 按从上级到当前页的顺序排列。上级项需要 Href，末项标记为当前页。", "Order Items from parent to current page. Give parent items an Href and mark the last item current."),
            new("使用 Tab 访问上级链接，按回车跳转。当前页由 aria-current 标识。", "Tab to a parent link and press Enter. The current page is identified by aria-current.")),
        Entry<NavMenuExample>(typeof(BzsNavMenu), "nav-menu", "Navigation", DemoCatalogDestinations.NavigationDrawer, "nav-item",
            new("导航菜单", "Navigation menu"),
            new("显示更多目标", "Show another destination"),
            new("为同一区域的一组链接命名，避免与主导航混淆。", "Name a group of related links to distinguish it from the site navigation."),
            new("AccessibleName 提供导航区域名称。在 ChildContent 中组合 BzsNavItem。", "AccessibleName names the navigation region. Supply BzsNavItem entries in ChildContent."),
            new("Tab 在链接之间移动，回车打开目标。当前页由辅助技术读出。", "Tab between links and press Enter to open one. Assistive technology announces the current page.")),
        Entry<NavItemExample>(typeof(BzsNavItem), "nav-item", "Navigation", DemoCatalogDestinations.NavigationDrawer, "nav-menu",
            new("导航项", "Navigation item"),
            new("停用第二项", "Disable the second link"),
            new("在导航菜单中放置单个链接或展开一组相关链接。", "Place a link or a disclosure group in a navigation menu."),
            new("链接使用 Href，展开组使用 ChildContent 和 OpenChanged。仅为需要明确指定的目标设置 Active。", "Use Href for a link. Use ChildContent and OpenChanged for a group. Set Active for an explicit current destination."),
            new("按空格展开分组，再用 Tab 访问子项。停用项不能获得焦点。", "Press Space to expand a group. Tab to nested links. Disabled items are skipped.")),
        Entry<PaginationExample>(typeof(BzsPagination), "pagination", "Pagination", DemoCatalogDestinations.Productivity, "data-grid",
            new("分页", "Pagination"),
            new("使用紧凑模式", "Use compact pagination"),
            new("在已知总页数时提供受控的翻页方式。", "Offer controlled navigation through a known number of pages."),
            new("Page 从 1 开始，PageCount 给出总数。通过 PageChanged 接受或拒绝翻页建议。", "Page starts at one. PageCount gives the total. Accept or decline navigation through PageChanged."),
            new("使用 Tab 到达可用页码，按空格或回车选择。焦点和当前页是两个独立提示。", "Tab to an available page and press Space or Enter. Focus and current page are distinct cues.")),
        Entry<TabsExample>(typeof(BzsTabs), "tabs", "Tabs", DemoCatalogDestinations.Tabs, "tab-item",
            new("选项卡", "Tabs"),
            new("使用手动激活", "Use manual activation"),
            new("在同一上下文中切换相关内容，保持选项卡标题简短。", "Switch between related views in one context. Keep tab titles short."),
            new("绑定 ActiveValue 管理当前面板，ActivationMode 决定移动焦点时是否立即切换。", "Bind ActiveValue to control the panel. ActivationMode determines whether moving focus selects a tab."),
            new("左右方向键移动焦点。手动模式还要按回车或空格确认。", "Use Left and Right to move focus. Confirm with Enter or Space in manual mode.")),
        Entry<TabItemExample>(typeof(BzsTabItem), "tab-item", "Tabs", DemoCatalogDestinations.Tabs, "tabs",
            new("选项卡项", "Tab item"),
            new("启用存档", "Enable the archive"),
            new("在 BzsTabs 内声明一个带名称和独立标识的内容面板。", "Declare a named panel with its own identity inside BzsTabs."),
            new("Value 是稳定标识，Title 是可读名称。Disabled 可以暂时停用项目。", "Value is a stable identifier. Title supplies the visible name. Disabled can make the item temporarily unavailable."),
            new("方向键跳过停用项。不要把面板中的操作放入标题。", "Arrow keys skip disabled items. Keep panel actions outside the title.")),
    ];
}
