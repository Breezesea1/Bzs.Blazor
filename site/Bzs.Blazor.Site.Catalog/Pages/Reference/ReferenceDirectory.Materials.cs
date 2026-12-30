using Bzs.Blazor.Site.Client.Examples;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Site.Client;

internal static partial class ReferenceDirectory
{
    private static ReferenceEntry[] Materials() =>
    [
        Entry<ThemeProviderExample>(typeof(BzsThemeProvider), "theme-provider", "Theme", DemoCatalogDestinations.ThemeFoundation, "theme-scope",
            new("主题提供器", "Theme provider"),
            new("使用舒适密度", "Use comfortable density"),
            new("在应用根部统一主题。应用决定如何保存用户的偏好。", "Set an application theme at the root. The app decides how to persist preferences."),
            new("Density 控制间距和命中区域，Mode 选择配色。内置主题只需本地样式；运行时自定义主题须传入 CspNonce。", "Density controls spacing and target sizes. Mode selects the scheme. Built-in themes use local CSS. Supply CspNonce for a custom runtime theme."),
            new("用键盘操作预览按钮，检查不同密度下的焦点提示和文字可读性。", "Try the preview button with the keyboard. Check the focus indicator and text legibility at each density.")),
        Entry<ThemeScopeExample>(typeof(BzsThemeScope), "theme-scope", "Theme", DemoCatalogDestinations.ThemeFoundation, "theme-provider",
            new("主题作用域", "Theme scope"),
            new("局部使用纯色", "Use a solid inner scope"),
            new("仅调整局部区域，让其余选项随上级主题更新。", "Change a region while letting other choices follow the parent theme."),
            new("未设置的 Material 继承父级。内层仍可覆盖 Density，主题变化不重建控件。", "An unset Material inherits from the parent. The scope may override Density without rebuilding its controls."),
            new("修改文字后切换材质，确认输入仍在。使用 Tab 检查局部主题的焦点提示。", "Edit the text and switch materials to verify it persists. Tab through the scoped controls to check focus cues.")),
        Entry<SurfaceExample>(typeof(BzsSurface), "surface", "Surface", DemoCatalogDestinations.ThemeFoundation, "card",
            new("表面", "Surface"),
            new("使用内嵌层", "Use an inset level"),
            new("根据内容关系选择深度，让内嵌内容和独立卡片容易区分。", "Use depth to distinguish a recessed region from a separate card."),
            new("Level 选择表面层级。Material 和 Shape 可覆盖上下文的材质和圆角。", "Level selects depth. Material and Shape can override the surrounding finish and corners."),
            new("普通表面没有独立焦点，必要的状态使用文字说明。", "A passive surface has no focus stop. Describe essential state in text.")),
        Entry<CardExample>(typeof(BzsCard), "card", "Card", DemoCatalogDestinations.Layout, "panel",
            new("卡片", "Card"),
            new("显示操作区", "Show actions"),
            new("把可单独阅读的内容和其操作放在同一张卡片。", "Group a self-contained item with its actions."),
            new("用 Title 提供标题，将正文放入 ChildContent。Actions 将操作与正文分开。", "Use Title for the heading and ChildContent for the body. Actions keeps commands separate."),
            new("使用 Tab 到达卡片内的按钮。保留语义标题，让读屏用户可以快速找到卡片。", "Tab to the button inside the card. A semantic heading lets screen reader users find it.")),
        Entry<PanelExample>(typeof(BzsPanel), "panel", "Panel", DemoCatalogDestinations.Layout, "card",
            new("面板", "Panel"),
            new("显示标题补充信息", "Show header detail"),
            new("为页面中的一组相关内容提供标题和边界。", "Name and group related content within a page."),
            new("Title 命名区域，HeaderContent 在标题旁添加状态，ChildContent 提供正文。", "Title names the section. HeaderContent adds status beside it. ChildContent supplies the body."),
            new("通过标题导航识别区域。没有交互内容的面板无需 Tab 停靠点。", "Find the region with heading navigation. A panel without controls needs no Tab stop.")),
        Entry<AspectRatioExample>(typeof(BzsAspectRatio), "aspect-ratio", "AspectRatio", DemoCatalogDestinations.Layout, "carousel",
            new("宽高比", "Aspect ratio"),
            new("使用正方形", "Use a square"),
            new("在内容加载前为媒体保留空间。", "Reserve space for media before it loads."),
            new("Ratio 选择预设比例。ChildContent 可放置响应式图片或其他可缩放内容。", "Ratio selects a predefined proportion. ChildContent accepts responsive media or other scalable content."),
            new("容器不会接收焦点。为有意义的图片单独提供替代文本。", "The frame adds no focus stop. Supply alternative text for informative images.")),
        Entry<ScrollAreaExample>(typeof(BzsScrollArea), "scroll-area", "ScrollArea", DemoCatalogDestinations.Layout, "panel",
            new("滚动区域", "Scroll area"),
            new("显示长列表", "Show a longer list"),
            new("限制辅助内容的高度，同时保留到达末尾的途径。", "Constrain secondary content while keeping the last item reachable."),
            new("AccessibleName 标识滚动区域。用 --bzs-scroll-area-max-block-size 指定最大高度。", "AccessibleName identifies the scroll region. Set its maximum height with --bzs-scroll-area-max-block-size."),
            new("用 Tab 进入区域，再用方向键或翻页键滚动。继续按 Tab 可以离开。", "Tab into the region and scroll with arrows or Page Down. Tab again to leave.")),
    ];
}
