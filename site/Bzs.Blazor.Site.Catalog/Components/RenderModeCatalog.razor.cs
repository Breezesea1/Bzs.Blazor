using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Bzs.Blazor.Site.Client.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Bzs.Blazor.Site.Client.Components;

public partial class RenderModeCatalog
{
    private static IReadOnlyList<BzsSelectOption<string>> WorkspaceOptions =>
    [
        new("production", T("生产", "Production")),
        new("lighting", T("灯光", "Lighting")),
        new("review", T("审核", "Review")),
    ];

    private readonly CatalogForm _form = new()
    {
        WorkItem = T("镜头审核", "Shot review"),
        Notes = T("请在下次审核前确认最终的摄像机备注。", "Confirm the final camera notes before the next review."),
        NotifyOwners = true,
        ReviewerCount = 3,
        ReviewDate = new DateOnly(2026, 8, 3),
        Workspace = "production",
    };

    private readonly EditContext _editContext;
    private BzsThemeMode _mode = BzsThemeMode.Light;
    private BzsDensity _density = BzsDensity.Compact;
    private bool _isRuntimeReady;
    private int _interactionCount;
    private string _activeTab = "summary";
    private bool _isControlledDialogOpen;
    private bool _isDrawerOpen;
    private string _formStatus = T("工作项已准备好审核。", "The work item is ready for review.");
    private string _controlledDialogStatus = T("受控对话框已关闭。", "Controlled dialog is closed.");
    private string _drawerStatus = T("抽屉已关闭。", "Drawer is closed.");
    private string _serviceDialogStatus = T("暂无服务对话框结果。", "No service dialog result yet.");

    public RenderModeCatalog()
    {
        _editContext = new EditContext(_form);
    }

    [Inject]
    private IBzsDialogService Dialogs { get; set; } = default!;

    [Inject]
    private IBzsToastService Toasts { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public string RuntimeName { get; set; } = string.Empty;

    [Parameter]
    [EditorRequired]
    public string RuntimeStatus { get; set; } = string.Empty;

    [Parameter]
    [EditorRequired]
    public string RuntimeTestId { get; set; } = string.Empty;

    [Parameter]
    public bool IsInteractive { get; set; }

    private static string T(string chinese, string english) =>
        DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? chinese : english;

    private string ActiveTabStatus => T(
        $"当前选项卡：{(_activeTab == "details" ? "详情" : "概览")}",
        $"Active tab: {_activeTab}");

    private static string DismissReasonLabel(BzsDialogDismissReason reason) => reason switch
    {
        BzsDialogDismissReason.CloseButton => "关闭按钮",
        BzsDialogDismissReason.Backdrop => "点击背景",
        BzsDialogDismissReason.Escape => "Escape 键",
        BzsDialogDismissReason.Navigation => "页面导航",
        _ => "程序关闭",
    };

    private static string ResultLabel(BzsDialogResultKind kind) => kind switch
    {
        BzsDialogResultKind.Cancelled => "已取消",
        BzsDialogResultKind.Dismissed => "已关闭",
        BzsDialogResultKind.Unavailable => "不可用",
        BzsDialogResultKind.HostDisposed => "浮层宿主已释放",
        _ => "已完成",
    };

    private bool CanInteract => IsInteractive && _isRuntimeReady;

    private string TitleId => $"{RuntimeTestId}-title";
    private string FoundationTitleId => $"{RuntimeTestId}-foundation-title";
    private string FormTitleId => $"{RuntimeTestId}-form-title";
    private string FeedbackTitleId => $"{RuntimeTestId}-feedback-title";
    private string TabsTitleId => $"{RuntimeTestId}-tabs-title";
    private string OverlaysTitleId => $"{RuntimeTestId}-overlays-title";
    private string FormName => $"{RuntimeTestId}-form";
    private string ThemeTestId => $"{RuntimeTestId}-theme";
    private string RuntimeStatusTestId => $"{RuntimeTestId}-runtime-status";
    private string ReadinessTestId => $"{RuntimeTestId}-runtime-readiness";
    private string CounterTestId => $"{RuntimeTestId}-counter";
    private string FormTestId => $"{RuntimeTestId}-form";
    private string WorkItemInputId => $"{RuntimeTestId}-work-item";
    private string NotesInputId => $"{RuntimeTestId}-notes";
    private string NotifyInputId => $"{RuntimeTestId}-notify-owners";
    private string ReviewerInputId => $"{RuntimeTestId}-reviewer-count";
    private string ReviewDateInputId => $"{RuntimeTestId}-review-date";
    private string WorkspaceInputId => $"{RuntimeTestId}-workspace";
    private string WorkItemTestId => $"{RuntimeTestId}-work-item";
    private string NotesTestId => $"{RuntimeTestId}-notes";
    private string NotifyTestId => $"{RuntimeTestId}-notify-owners";
    private string ReviewerTestId => $"{RuntimeTestId}-reviewer-count";
    private string ReviewDateTestId => $"{RuntimeTestId}-review-date";
    private string WorkspaceTestId => $"{RuntimeTestId}-workspace";
    private string SaveTestId => $"{RuntimeTestId}-save";
    private string FormStatusTestId => $"{RuntimeTestId}-form-status";
    private string TabsTestId => $"{RuntimeTestId}-tabs";
    private string TabsStatusTestId => $"{RuntimeTestId}-tabs-status";
    private string OpenDialogTestId => $"{RuntimeTestId}-open-controlled-dialog";
    private string OpenDrawerTestId => $"{RuntimeTestId}-open-drawer";
    private string OpenServiceDialogTestId => $"{RuntimeTestId}-open-service-dialog";
    private string ShowToastTestId => $"{RuntimeTestId}-show-toast";
    private string ControlledDialogStatusTestId => $"{RuntimeTestId}-controlled-dialog-status";
    private string DrawerStatusTestId => $"{RuntimeTestId}-drawer-status";
    private string ServiceDialogStatusTestId => $"{RuntimeTestId}-service-dialog-status";
    private string ControlledDialogTestId => $"{RuntimeTestId}-controlled-dialog";
    private string CompleteControlledDialogTestId => $"{RuntimeTestId}-complete-controlled-dialog";
    private string DrawerTestId => $"{RuntimeTestId}-drawer";
    private string CloseDrawerTestId => $"{RuntimeTestId}-close-drawer";
    private string OverlayHostTestId => $"{RuntimeTestId}-overlay-host";

    protected override void OnParametersSet()
    {
        ValidateRequiredParameter(RuntimeName, nameof(RuntimeName));
        ValidateRequiredParameter(RuntimeStatus, nameof(RuntimeStatus));
        ValidateRequiredParameter(RuntimeTestId, nameof(RuntimeTestId));
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender && IsInteractive)
        {
            _isRuntimeReady = true;
            StateHasChanged();
        }
    }

    private void Increment() => _interactionCount++;

    private Task SetModeAsync(BzsThemeMode mode)
    {
        _mode = mode;
        return Task.CompletedTask;
    }

    private Task SetDensityAsync(BzsDensity density)
    {
        _density = density;
        return Task.CompletedTask;
    }

    private void SaveForm()
    {
        _formStatus = CanInteract
            ? T($"已保存{_form.WorkItem}。", $"Saved {_form.WorkItem}.")
            : T("静态表单为只读。", "Static form markup remains read-only.");
    }

    private Task SetActiveTabAsync(string value)
    {
        _activeTab = value;
        return Task.CompletedTask;
    }

    private Task OpenControlledDialogAsync()
    {
        if (!CanInteract)
        {
            return Task.CompletedTask;
        }

        _isControlledDialogOpen = true;
        _controlledDialogStatus = T("受控对话框已打开。", "Controlled dialog is open.");
        return Task.CompletedTask;
    }

    private Task SetControlledDialogOpenAsync(bool open)
    {
        _isControlledDialogOpen = open;
        return Task.CompletedTask;
    }

    private Task CompleteControlledDialogAsync()
    {
        _isControlledDialogOpen = false;
        _controlledDialogStatus = T("受控对话框已完成。", "Controlled dialog completed.");
        return Task.CompletedTask;
    }

    private Task HandleControlledDialogDismissedAsync(BzsDialogDismissReason reason)
    {
        _controlledDialogStatus = T($"受控对话框已关闭（{DismissReasonLabel(reason)}）。", $"Controlled dialog dismissed by {reason}.");
        return Task.CompletedTask;
    }

    private Task OpenDrawerAsync()
    {
        if (!CanInteract)
        {
            return Task.CompletedTask;
        }

        _isDrawerOpen = true;
        _drawerStatus = T("抽屉已打开。", "Drawer is open.");
        return Task.CompletedTask;
    }

    private Task SetDrawerOpenAsync(bool open)
    {
        _isDrawerOpen = open;
        return Task.CompletedTask;
    }

    private Task CloseDrawerAsync()
    {
        _isDrawerOpen = false;
        _drawerStatus = T("抽屉已关闭。", "Drawer is closed.");
        return Task.CompletedTask;
    }

    private Task HandleDrawerDismissedAsync(BzsDialogDismissReason reason)
    {
        _drawerStatus = T($"抽屉已关闭（{DismissReasonLabel(reason)}）。", $"Drawer dismissed by {reason}.");
        return Task.CompletedTask;
    }

    private async Task OpenServiceDialogAsync()
    {
        if (!CanInteract)
        {
            return;
        }

        var result = await Dialogs.ShowAsync<OverlayResultDialog, bool>(
            parameters => parameters.Add(
                component => component.Prompt,
                T($"要完成{RuntimeName}目录工作流吗？", $"Complete the {RuntimeName} catalog workflow?")),
            new BzsDialogOptions
            {
                Title = T("目录服务对话框", "Catalog service dialog"),
                AccessibleName = T("目录服务对话框", "Catalog service dialog"),
                Modal = true,
                CloseOnEscape = true,
                CloseOnBackdropClick = true,
                ShowCloseButton = false,
                InitialFocusSelector = "#service-dialog-complete",
            });

        _serviceDialogStatus = result.IsCompleted
            ? result.Value == true ? T("已完成：是", "Completed: true") : T("已完成：否", "Completed: false")
            : T($"结果：{ResultLabel(result.Kind)}", $"Result: {result.Kind}");
    }

    private void ShowToast()
    {
        if (!CanInteract)
        {
            return;
        }

        Toasts.Show(new BzsToastOptions
        {
            Title = T("目录轻提示", "Catalog toast"),
            Message = T($"{RuntimeName}通过浮层宿主显示了这条通知。", $"{RuntimeName} rendered this notification through its overlay host."),
            Severity = BzsSeverity.Success,
            Duration = Timeout.InfiniteTimeSpan,
            AccessibleName = T("目录浮层轻提示", "Catalog overlay toast"),
        });
    }

    private static void ValidateRequiredParameter(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"RenderModeCatalog requires {parameterName}.");
        }
    }

    private static class ValidationText
    {
        public static string WorkItemRequired => T("请输入工作项。", "Enter a work item.");

        public static string ReviewerCountRange => T("审核人数须在 1 到 20 之间。", "Choose between 1 and 20 reviewers.");

        public static string WorkspaceRequired => T("请选择工作区。", "Choose a workspace.");
    }

    private sealed class CatalogForm
    {
        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.WorkItemRequired))]
        public string? WorkItem { get; set; }

        public string? Notes { get; set; }

        public bool NotifyOwners { get; set; }

        [Range(1, 20, ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.ReviewerCountRange))]
        public int ReviewerCount { get; set; }

        public DateOnly ReviewDate { get; set; }

        [Required(ErrorMessageResourceType = typeof(ValidationText), ErrorMessageResourceName = nameof(ValidationText.WorkspaceRequired))]
        public string Workspace { get; set; } = string.Empty;
    }
}
