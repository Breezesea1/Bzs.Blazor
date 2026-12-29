# 0.7.0 component migration inventory

Each row maps one of the [51 original components](../plans/2026-12-27-bzs-blazor-redesign.md#p0-migration-baseline) to a compiled example on the redesigned component page. The links open the source that runs in the Demo Catalog. The Icon page includes its own example. For a host under `/Bzs.Blazor/`, append the path to that base. Add `?culture=en-US` for English or `?culture=zh-Hans` for Simplified Chinese.

For integration checks, see the [two-host catalog inventory](catalog-inventory.md) and the [upgrade rehearsal](../../scripts/upgrade-consumer/README.md). The [upgrade guide](../migration/upgrade.md) covers stored preferences, rollback and independent grid state.

## Foundation

Theme defaults, scopes, focus, role-based depth, icon labels and pressed or busy states.

| Compiled example | Catalog path |
| --- | --- |
| [BzsThemeProvider](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/ThemeProviderExample.razor) | `/components/theme-provider` |
| [BzsSurface](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/SurfaceExample.razor) | `/components/surface` |
| [BzsIcon](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/IconReference.razor) | `/components/icon` |
| [BzsButton](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/ButtonExample.razor) | `/components/button` |

## Entry

Binding, validation, static form output, culture and file selection.

| Compiled example | Catalog path |
| --- | --- |
| [BzsField](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/FieldExample.razor) | `/components/field` |
| [BzsTextInput](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/TextInputExample.razor) | `/components/text-input` |
| [BzsTextArea](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/TextAreaExample.razor) | `/components/text-area` |
| [BzsPasswordInput](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/PasswordInputExample.razor) | `/components/password-input` |
| [BzsNumberInput](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/NumberInputExample.razor) | `/components/number-input` |
| [BzsDateInput](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/DateInputExample.razor) | `/components/date-input` |
| [BzsFileUpload](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/FileUploadExample.razor) | `/components/file-upload` |

## Choice

Controlled values, Option List keyboard handling, asynchronous suggestions and disabled states.

| Compiled example | Catalog path |
| --- | --- |
| [BzsAutocomplete](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/AutocompleteExample.razor) | `/components/autocomplete` |
| [BzsCheckbox](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/CheckboxExample.razor) | `/components/checkbox` |
| [BzsMultiSelect](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/MultiSelectExample.razor) | `/components/multi-select` |
| [BzsRadioGroup](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/RadioGroupExample.razor) | `/components/radio-group` |
| [BzsSelect](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/SelectExample.razor) | `/components/select` |
| [BzsToggle](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/ToggleExample.razor) | `/components/toggle` |

## Layout

Direction, reflow, density and responsive navigation.

| Compiled example | Catalog path |
| --- | --- |
| [BzsAppBar](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/AppBarExample.razor) | `/components/app-bar` |
| [BzsAppShell](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/AppShellExample.razor) | `/components/app-shell` |
| [BzsContainer](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/ContainerExample.razor) | `/components/container` |
| [BzsDivider](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/DividerExample.razor) | `/components/divider` |
| [BzsGrid](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/GridExample.razor) | `/components/grid` |
| [BzsGridItem](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/GridItemExample.razor) | `/components/grid-item` |
| [BzsMainContent](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/MainContentExample.razor) | `/components/main-content` |
| [BzsNavigationDrawer](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/NavigationDrawerExample.razor) | `/components/navigation-drawer` |
| [BzsSpacer](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/SpacerExample.razor) | `/components/spacer` |
| [BzsStack](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/StackExample.razor) | `/components/stack` |

## Navigation

Current destination, controlled navigation, tab focus and page changes.

| Compiled example | Catalog path |
| --- | --- |
| [BzsBreadcrumbs](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/BreadcrumbsExample.razor) | `/components/breadcrumbs` |
| [BzsNavItem](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/NavItemExample.razor) | `/components/nav-item` |
| [BzsNavMenu](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/NavMenuExample.razor) | `/components/nav-menu` |
| [BzsPagination](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/PaginationExample.razor) | `/components/pagination` |
| [BzsTabItem](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/TabItemExample.razor) | `/components/tab-item` |
| [BzsTabs](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/TabsExample.razor) | `/components/tabs` |

## Anchored surfaces

Trigger scope, placement, keyboard and dismissal order.

| Compiled example | Catalog path |
| --- | --- |
| [BzsContextMenu](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/ContextMenuExample.razor) | `/components/context-menu` |
| [BzsMenu](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/MenuExample.razor) | `/components/menu` |
| [BzsMenuItem](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/MenuItemExample.razor) | `/components/menu-item` |
| [BzsPopover](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/PopoverExample.razor) | `/components/popover` |
| [BzsTooltip](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/TooltipExample.razor) | `/components/tooltip` |

## Service and modal surfaces

Host scope, explicit overrides, focus return, typed outcomes and disposal.

| Compiled example | Catalog path |
| --- | --- |
| [BzsDialog](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/DialogExample.razor) | `/components/dialog` |
| [BzsDrawer](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/DrawerExample.razor) | `/components/drawer` |
| [BzsOverlayHost](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/OverlayHostExample.razor) | `/components/overlay-host` |
| [BzsToast](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/ToastExample.razor) | `/components/toast` |

## Status and feedback

Meaning, sizes, severity, loading stability and forced colours.

| Compiled example | Catalog path |
| --- | --- |
| [BzsAvatar](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/AvatarExample.razor) | `/components/avatar` |
| [BzsBadge](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/BadgeExample.razor) | `/components/badge` |
| [BzsChip](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/ChipExample.razor) | `/components/chip` |
| [BzsEmptyState](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/EmptyStateExample.razor) | `/components/empty-state` |
| [BzsMessage](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/MessageExample.razor) | `/components/message` |
| [BzsProgress](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/ProgressExample.razor) | `/components/progress` |
| [BzsSkeleton](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/SkeletonExample.razor) | `/components/skeleton` |

## DataGrid

Typed columns, client queries, provider refresh, accepted rows, selection, layout and templates.

| Compiled example | Catalog path |
| --- | --- |
| [BzsDataGrid](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/DataGridExample.razor) | `/components/data-grid` |
| [BzsDataGridColumn](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Pages/Reference/Examples/DataGridColumnExample.razor) | `/components/data-grid-column` |
