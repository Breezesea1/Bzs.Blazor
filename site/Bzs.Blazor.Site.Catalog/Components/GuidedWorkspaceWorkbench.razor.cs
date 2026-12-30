using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Site.Client.Components;

using static GuidedWorkspaceText;

public sealed partial class GuidedWorkspaceWorkbench : IAsyncDisposable
{
    private const string LayoutModule = "./_content/Bzs.Blazor.Site.Catalog/Components/GuidedWorkspaceWorkbench.razor.js";
    private const string Prepare = "prepare";
    private const string Review = "review";
    private const string Ready = "ready";

    private string _currentStep = Prepare;
    private int _furthestStep;
    private bool _menuOpen;
    private string? _status;
    private string? _note;
    private double _paneSize = 50;
    private int _keyboardStep = 5;
    private PaneLayout _layout;
    private bool _wideLayout;
    private ElementReference _layoutRoot;
    private Task? _layoutInitialization;
    private IJSObjectReference? _layoutModule;
    private DotNetObjectReference<GuidedWorkspaceWorkbench>? _layoutCallback;
    private bool _disposed;
    private string _recordId = "camera";
    private IReadOnlyCollection<string> _expandedSections = [];

    private BzsSplitterOrientation Orientation => _layout switch
    {
        PaneLayout.Horizontal => BzsSplitterOrientation.Horizontal,
        PaneLayout.Vertical => BzsSplitterOrientation.Vertical,
        _ => _wideLayout ? BzsSplitterOrientation.Horizontal : BzsSplitterOrientation.Vertical,
    };

    private IReadOnlyList<BzsAccordionSection> InspectorSections =>
    [
        new("details", T("记录详情", "Record details")),
        new("history", T("事件记录", "Event history")),
    ];

    private EquipmentRecord SelectedRecord => _recordId == "recorder"
        ? new("REC-17", T("音频组", "Audio team"), 4,
        [
            new(EventTime(11), T("电池已打包", "Batteries packed")),
            new(EventTime(9), T("录音机已登记", "Recorder checked in")),
            new(EventTime(10), T("固件已更新", "Firmware updated")),
        ])
        : new("CAM-24", T("影像组", "Imaging team"), 2,
        [
            new(EventTime(10), T("镜头已清洁", "Lenses cleaned")),
            new(EventTime(8), T("相机已登记", "Camera checked in")),
            new(EventTime(11), T("相机套件已打包", "Camera kit packed")),
        ]);

    private bool CanContinue => RendererInfo.IsInteractive && _currentStep != Ready;

    private IReadOnlyList<BzsStep> Steps =>
    [
        new(Prepare, T("准备", "Prepare")),
        new(Review, T("审核", "Review"), Disabled: _furthestStep < 1),
        new(Ready, T("就绪", "Ready"), Disabled: _furthestStep < 2),
    ];

    private IReadOnlyCollection<string> CompletedIds => _furthestStep switch
    {
        1 => [Prepare],
        2 => [Prepare, Review],
        _ => [],
    };

    private static DateTimeOffset EventTime(int hour) => new(2026, 12, 18, hour, 0, 0, TimeSpan.Zero);

    private static string StepInstructions(string step) => step switch
    {
        Prepare => T("填写交接备注，然后选择常规审核或专项审核。", "Enter a handoff note, then request standard or specialist review."),
        Review => T("核对所选设备的详情和事件，然后继续完成交接。", "Check the selected equipment details and events, then continue to finish the handoff."),
        _ => T("交接已就绪。仍可返回查看之前的步骤。", "The handoff is ready. You can revisit earlier steps."),
    };

    private void Continue()
    {
        if (_currentStep == Prepare)
        {
            AdvanceToReview(T("已申请常规审核。", "Standard review requested."));
        }
        else if (_currentStep == Review)
        {
            _currentStep = Ready;
            _furthestStep = 2;
            _status = T("交接已就绪。", "Handoff is ready.");
        }
    }

    private void RequestSpecialistReview()
    {
        if (_currentStep == Prepare)
        {
            AdvanceToReview(T("已申请专项审核。", "Specialist review requested."));
        }
    }

    private void ReturnToPreparation()
    {
        _currentStep = Prepare;
        _status = T("已返回准备步骤。", "Returned to preparation.");
    }

    private void AdvanceToReview(string status)
    {
        _currentStep = Review;
        _furthestStep = Math.Max(_furthestStep, 1);
        _status = status;
        _menuOpen = false;
    }

    protected override Task OnAfterRenderAsync(bool firstRender) =>
        firstRender ? _layoutInitialization = InitializeLayoutAsync() : Task.CompletedTask;

    private async Task InitializeLayoutAsync()
    {
        try
        {
            _layoutModule = await JS.InvokeAsync<IJSObjectReference>("import", LayoutModule);
            if (_disposed)
            {
                return;
            }

            _layoutCallback = DotNetObjectReference.Create(this);
            var wide = await _layoutModule.InvokeAsync<bool>("observeLayout", _layoutRoot, _layoutCallback);
            await UpdateLayoutAsync(wide);
        }
        catch (Exception exception) when (DemoJsInteropExceptions.IsTransientInitializationFailure(exception))
        {
        }
    }

    [JSInvokable]
    public Task UpdateLayoutAsync(bool wide) => InvokeAsync(() =>
    {
        if (!_disposed && _wideLayout != wide)
        {
            _wideLayout = wide;
            StateHasChanged();
        }
    });

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        try
        {
            if (_layoutInitialization is not null)
            {
                await _layoutInitialization;
            }

            if (_layoutModule is not null)
            {
                try
                {
                    await _layoutModule.InvokeVoidAsync("unobserveLayout", _layoutRoot);
                }
                finally
                {
                    await _layoutModule.DisposeAsync();
                }
            }
        }
        catch (Exception exception) when (DemoJsInteropExceptions.IsTransientDisposalFailure(exception))
        {
        }
        finally
        {
            _layoutCallback?.Dispose();
        }
    }

    private enum PaneLayout
    {
        Automatic,
        Horizontal,
        Vertical,
    }

    private sealed record EquipmentRecord(string AssetId, string Owner, decimal SpareBatteries, IReadOnlyList<BzsTimelineEntry> Events);
}
