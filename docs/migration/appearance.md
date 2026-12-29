# 从 0.7.0 迁移外观 / Migrate appearance from 0.7.0

保留 `Bzs.Blazor` 命名空间、`AddBzsBlazor()` 注册和本地样式链接。先迁移应用保存的外观选项，再更新 Razor 参数、主题构造函数和 CSS 覆盖。颜色模式、材质、密度、控件尺寸和表面层级分别设置。

Keep the `Bzs.Blazor` namespace, `AddBzsBlazor()` registration and local stylesheets. Translate stored preferences, then update Razor parameters, theme constructors and CSS overrides. Choose the colour scheme, material, density, control size and surface depth independently.

## 控件与保存值 / Controls and saved values

| 0.7.0 | 迁移 | Replacement |
| --- | --- | --- |
| `BzsButton.Size` (`BzsButtonSize`), `BzsAvatar.Size` (`BzsAvatarSize`), `BzsSkeleton.Size` (`BzsSkeletonSize`) | `Size` 改用 `BzsSize`。这三个旧枚举的 `0/1/2` 分别映射为 `Small/Medium/Large`。`ExtraSmall` 和 `ExtraLarge` 是新选项。 | Use `BzsSize` for `Size`. In all three old enums, `0/1/2` map to `Small/Medium/Large`. `ExtraSmall` and `ExtraLarge` are new choices. |
| `BzsButtonVariant.Danger` (`4`) | 拆为 `Color="BzsColor.Error"` 和单独选择的 `Variant`。浅色填充并带凸起效果用 `BzsButtonVariant.Secondary`，描边操作用 `BzsButtonVariant.Outline`。 | Set `Color="BzsColor.Error"` and choose a separate `Variant`. Use `BzsButtonVariant.Secondary` for a tinted raised action or `BzsButtonVariant.Outline` for an outlined action. |
| `BzsButtonVariant.Primary/Secondary/Outline/Ghost` (`0/1/2/3`) | 仍按原名设置 `Variant`。省略 `Color` 时，`Secondary` 默认中性色，其余默认为主色。 | Keep the treatment by name. When `Color` is omitted, `Secondary` defaults to neutral and the others to primary. |
| `BzsBadge.Severity`, `BzsMessage.Severity` (`BzsMessageSeverity`) | 保留属性，改用 `BzsSeverity`。旧值 `0/1/2/3` 分别映射为 `Information/Success/Warning/Error`。 | Keep the property and use `BzsSeverity`. Map old values `0/1/2/3` to `Information/Success/Warning/Error`. |
| `BzsToastOptions.Severity`, `BzsToastSnapshot.Severity` 和 `BzsToastSnapshot` 构造函数的 `severity` (`BzsToastSeverity`) | 改用 `BzsSeverity`，沿用同一映射 `0/1/2/3` → `Information/Success/Warning/Error`。更新创建通知和读取快照的代码。 | Use `BzsSeverity` with the same `0/1/2/3` → `Information/Success/Warning/Error` mapping. Update code that creates toasts or reads snapshots. |
| `BzsDataGrid.Density` (`BzsDataGridDensity`) | `0/1` 映射到 `BzsDensity.Compact/Comfortable`。省略表格密度会继承当前作用域。旧界面若要求紧凑，显式指定 `Compact`。 | Map `0/1` to `BzsDensity.Compact/Comfortable`. Omit grid density to inherit the current scope. Specify `Compact` for a grid that must stay compact. |
| `BzsThemeProvider.Density` | 原有 `Compact` 和 `Comfortable` 仍可用。新默认 `BzsDensity.Auto` 在主指针为粗略指针时采用 `Comfortable`，其余情况为 `Compact`。 | `Compact` and `Comfortable` remain available. The new default `BzsDensity.Auto` resolves to `Comfortable` for a coarse primary pointer and `Compact` otherwise. |
| `BzsSurfaceLevel.Base/Raised/Inset` (`0/1/2`) | 映射为 `Flat/Raised/Inset`。独立卡片或工具栏可选择 `Elevated`。 | Map to `Flat/Raised/Inset`. Choose `Elevated` for a card or toolbar above the content plane. |
| `BzsSurfaceLevel.Overlay` (`3`) | 根据用途迁移。菜单、弹出框等锚定浮层用 `Floating`，对话框和抽屉用 `Modal`。新版 `3` 代表 `Elevated`。 | Map by surface role. Use `Floating` for anchored menus and popups, and `Modal` for dialogs and drawers. In the new enum, `3` means `Elevated`. |

根据旧版本字段和名称解码整数，转换后按名称保存到新版应用配置。未知值应报告并保留原记录，在可用时采用上次有效值或库默认值。若旧配置只有 `Overlay` 而无法判断用途，让当前控件按角色使用默认层级。旧的 `Light`、`Dark` 和 `System` 继续作为 `BzsThemeMode`，可搭配 `BzsMaterial.Solid` 或玻璃材质。

Decode integers according to the old field and name. Store the new values by name in the versioned application settings. Report unknown values and retain the original record, then use the last valid value or the library default. If a saved `Overlay` has no identifiable role, use the current control's default depth. Keep `Light`, `Dark` and `System` as `BzsThemeMode` choices and pair them with either glass or `BzsMaterial.Solid`.

```razor
<BzsThemeScope Density="BzsDensity.Compact" Material="BzsMaterial.Solid">
    <BzsAvatar Initials="AS" Name="Alicia Santos" Size="BzsSize.Large" />
    <BzsButton Variant="BzsButtonVariant.Outline" Color="BzsColor.Error"
               Size="BzsSize.Small" Shape="BzsShape.Pill">Remove</BzsButton>
    <BzsMessage Severity="BzsSeverity.Warning">Check the selected records first.</BzsMessage>
</BzsThemeScope>
```

`Size` 表示当前密度下的相对尺寸。在默认文字比例下，普通中号单行控件在 `Compact` 和 `Comfortable` 中的高度分别为 36 和 44 CSS px。保留图标按钮的可访问名称。需要可见的等待指示和禁用行为时，用 `BzsButton.Loading`，按钮在加载时保留标签所占空间。

`Size` is relative to the current density. At the default text scale, a medium single-line control is 36 CSS px in `Compact` and 44 in `Comfortable`. Give icon-only actions an accessible name. Use `BzsButton.Loading` for a visible waiting indicator and disabled action while preserving the label's space.

## 自定义主题与覆盖 / Custom themes and overrides

旧默认主题的独立 Neumorphic Surface 样式已由共享层级和材质取代。从 `BzsThemes.Default` 开始，用 `with` 仅复制应用明确设定的属性，保留新版角色的默认值。以下主题记录的构造和 `Deconstruct` 签名均有变动。

The old standalone neumorphic treatment gives way to shared surface roles and materials. Start from `BzsThemes.Default` and use `with` to copy only deliberate application overrides, keeping the new defaults for the other roles. The constructor and `Deconstruct` signatures of all four records below changed.

| 0.7.0 | 迁移 | Replacement |
| --- | --- | --- |
| `BzsThemeShape(ControlRadius, ContainerRadius, OverlayRadius, BorderWidth)` | 将 `OverlayRadius` 拆为 `FloatingRadius` 和 `ModalRadius`，补充 `SmallRadius`。保留 `ControlRadius`、`ContainerRadius`、`BorderWidth`；可用控件 `Shape` 覆盖单处圆角。 | Split `OverlayRadius` into `FloatingRadius` and `ModalRadius` and supply `SmallRadius`. Keep `ControlRadius`, `ContainerRadius` and `BorderWidth`. Use `Shape` where a component supports a local geometry override. |
| `BzsThemeDepth(RaisedShadow, InsetShadow, OverlayShadow, FocusShadow)` | 旧 `OverlayShadow` 按用途迁移到 `FloatingShadow` 或 `ModalShadow`，为卡片和工具栏单独设定 `ElevatedShadow`。分别检查浅色和深色阴影，保留 `RaisedShadow`、`InsetShadow`、`FocusShadow`。 | Translate `OverlayShadow` by role to `FloatingShadow` or `ModalShadow`, with a separate `ElevatedShadow` for cards and toolbars. Check shadows in both schemes and retain `RaisedShadow`, `InsetShadow` and `FocusShadow`. |
| `BzsThemeColors` 的 19 项构造和解构，包括末项 `Scrim` | 原有字段仍可用，包括 `BorderSubtle` 和 `Scrim`。增加 `SuccessColors`、`WarningColors`、`ErrorColors`、`InfoColors`，每项使用 `BzsStatusColors(Text, Fill, Edge, Hover)`。分别为两种配色检查成对的前景、背景和状态边缘。 | Keep the existing fields, including `BorderSubtle` and `Scrim`. Add `SuccessColors`, `WarningColors`, `ErrorColors` and `InfoColors`, each a `BzsStatusColors(Text, Fill, Edge, Hover)`. Check foreground and fill pairs and state boundaries in both schemes. |
| `BzsThemeTypography` 的 7 项构造和解构 | 在 `FontWeightMedium` 和 `FontWeightBold` 之间加入 `FontWeightSemibold`。原有字族、字号和行高字段仍可用。 | Insert `FontWeightSemibold` between `FontWeightMedium` and `FontWeightBold`. Keep the existing font family, size and line-height fields. |

查找应用自己的 `--bzs-radius-overlay` 和 `--bzs-shadow-overlay` 覆盖，按浮层用途改为 `--bzs-radius-floating`、`--bzs-radius-modal` 和 `--bzs-shadow-floating`、`--bzs-shadow-modal`。卡片和工具栏使用自己的 `--bzs-shadow-elevated`。`--bzs-surface-overlay` 仍是表面颜色变量。 [ADR 0045](../adr/0045-resolve-geometry-and-depth-by-surface-role.md)

Review your `--bzs-radius-overlay` and `--bzs-shadow-overlay` overrides. Set `--bzs-radius-floating` and `--bzs-shadow-floating` for floating surfaces, or `--bzs-radius-modal` and `--bzs-shadow-modal` for modal surfaces. Cards and toolbars have their own `--bzs-shadow-elevated`. The `--bzs-surface-overlay` colour variable remains. [Geometry and depth ADR](../adr/0045-resolve-geometry-and-depth-by-surface-role.md)

局部覆盖用 `BzsThemeScope`，省略的设置继续跟随外层。完整的嵌套 `BzsThemeProvider` 会建立独立根。锚定浮层跟随触发控件的作用域。服务对话框和通知默认使用 `BzsOverlayHost` 的作用域，可为单次操作提供覆盖。基础控件直接使用库默认外观，也能在没有主题 Provider 的表单里工作。 [ADR 0044](../adr/0044-compose-appearance-across-theme-scopes.md) · [浮层作用域](overlays.md)

Use `BzsThemeScope` for partial overrides. Omitted choices keep following the parent, while a nested full `BzsThemeProvider` establishes a separate root. An anchored overlay follows its trigger's scope. Service dialogs and toasts default to the `BzsOverlayHost` scope and accept per-operation overrides. Basic controls retain useful defaults in a form without a theme provider. [ADR 0044](../adr/0044-compose-appearance-across-theme-scopes.md) · [Overlay scopes](overlays.md)

内置样式使用本地文件，可在 `style-src 'self'` 下使用。运行时生成自定义主题 CSS 需要与当前响应策略匹配的 `CspNonce`。也可用 `BzsTheme.ToStyleSheet(className)` 提前导出 CSS，将文件加载在核心样式之后，并为 `BzsThemeProvider` 设置同名 `Class`。玻璃关闭后仍可独立设定浅色和深色，浏览器的减少动态效果及透明度偏好依然生效。 [视觉系统规范](../specs/2026-12-27-bzs-blazor-visual-system.md)

Built-in stylesheets load locally under `style-src 'self'`. For runtime custom theme CSS, set `CspNonce` to match the current response's policy. You can also export CSS with `BzsTheme.ToStyleSheet(className)`, load it after the core stylesheet, and apply the matching `Class` to `BzsThemeProvider`. Light and dark choices apply with solid material too, and the browser's reduced motion and transparency preferences still apply. [Visual system](../specs/2026-12-27-bzs-blazor-visual-system.md)

[返回升级指南 / Back to the upgrade guide](upgrade.md)
