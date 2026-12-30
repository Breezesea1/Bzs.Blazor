using System.Globalization;

namespace Bzs.Blazor.Demo.Client.Components;

public sealed partial class AppointmentForm
{
    private readonly Draft _draft = new();
    private AcceptedAppointment? _accepted;
    private int _acceptedCount;
    private string? _status;

    private static IReadOnlyList<BzsColorSwatch> Swatches =>
    [
        new(T("海蓝色", "Ocean blue"), BzsThemes.Light.Primary),
        new(T("深青色", "Teal"), "#0F766E"),
        new(T("铜色", "Copper"), "#A45131"),
    ];

    private void Accept()
    {
        if (!RendererInfo.IsInteractive || _draft.When is not { } when || _draft.FollowUp is not { } followUp
            || _draft.Colour is not { } colour || _draft.Code is not { Length: 4 } code)
        {
            return;
        }

        var candidate = new AcceptedAppointment(when, followUp, colour, _draft.Priority, code);
        if (candidate != _accepted)
        {
            _accepted = candidate;
            _acceptedCount++;
        }

        _status = T($"预约已接受。已接受的提交次数：{_acceptedCount}。", $"Appointment accepted. Accepted submissions: {_acceptedCount}.");
    }

    private void Reject() => _status = T("请更正有误的字段，然后重新提交。", "Correct the highlighted fields and submit again.");

    private static string PriorityText(int? rating) => rating is { } value
        ? T($"{value} 分（共 5 分）", $"{value} of 5")
        : T("未设置", "Not set");

    internal static string T(string zh, string en) => DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? zh : en;

    private sealed class Draft
    {
        public DateTime? When { get; set; } = new DateTime(2027, 2, 10, 14, 35, 0);
        public BzsDateRange? FollowUp { get; set; } = new BzsDateRange(new(2027, 2, 12), new(2027, 2, 20));
        public string? Colour { get; set; } = BzsThemes.Light.Primary;
        public int? Priority { get; set; } = 3;
        public string? Code { get; set; }
    }

    private sealed record AcceptedAppointment(DateTime When, BzsDateRange FollowUp, string Colour, int? Priority, string Code);
}
