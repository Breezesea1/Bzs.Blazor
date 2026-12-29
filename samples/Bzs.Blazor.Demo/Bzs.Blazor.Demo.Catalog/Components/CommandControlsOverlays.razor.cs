using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Demo.Client.Components;

public partial class CommandControlsOverlays
{
    [Parameter] public bool IsInteractive { get; set; }

    private bool _edgeOpen;
    private bool _contextOpen;
    private bool _dialogOpen;
    private bool _nestedPopoverOpen;
    private bool _menuOpen;
    private string _status = T("尚未运行命令。", "No command run.");

    private void Preview() => _status = T("已预览报告。", "Report previewed.");

    private void MarkForReview() => _status = T("报告已标记为待审核。", "Report marked for review.");

    private void SetDialogOpen(bool open)
    {
        _dialogOpen = open;
        if (!open)
        {
            _nestedPopoverOpen = false;
            _menuOpen = false;
        }
    }

    private static string T(string chinese, string english) =>
        DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? chinese : english;
}
