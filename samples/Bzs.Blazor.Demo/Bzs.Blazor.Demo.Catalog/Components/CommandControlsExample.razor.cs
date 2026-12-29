using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Demo.Client.Components;

public partial class CommandControlsExample
{
    [Parameter] public bool IsInteractive { get; set; }

    private bool _open;
    private bool _comfortable;
    private bool _light;
    private bool _declineOpen;
    private bool _primaryDisabled;
    private bool _menuDisabled;
    private int _actions;
    private string _lastAction = T("尚未运行命令。", "No command run.");

    private string Status => $"{_lastAction} · {_actions}";

    private void SetOpen(bool open)
    {
        if (!open || !_declineOpen)
        {
            _open = open;
        }
    }

    private void Refresh() => Record(T("已刷新报告。", "Report refreshed."));

    private void Save() => Record(T("已保存草稿。", "Draft saved."));

    private void SaveCopy() => Record(T("已保存副本。", "Copy saved."));

    private void Export() => Record(T("预览已就绪。", "Preview ready."));

    private void Record(string action)
    {
        _lastAction = action;
        _actions++;
    }

    private static string T(string chinese, string english) =>
        DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? chinese : english;
}
