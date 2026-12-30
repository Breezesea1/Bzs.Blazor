using static Bzs.Blazor.Site.Client.Components.AppointmentForm;

namespace Bzs.Blazor.Site.Client.Components;

internal static class AppointmentSource
{
    internal static string Code => $$"""
        @using System
        @using System.Globalization
        @using Microsoft.AspNetCore.Components.Forms
        @using Bzs.Blazor

        <EditForm Model="draft" FormName="appointment-example" OnValidSubmit="Accept" OnInvalidSubmit="Reject" novalidate>
            <BzsDateTimeInput Label="{{T("预约日期和时间", "Appointment date and time")}}" Required @bind-Value="draft.When" />
            <BzsDateRangeInput Label="{{T("后续联系日期范围", "Follow-up date range")}}" Required @bind-Value="draft.FollowUp" />
            <BzsColorPicker Label="{{T("日历颜色", "Calendar colour")}}" Swatches="@swatches" Required @bind-Value="draft.Colour" />
            <BzsRating Label="{{T("优先级", "Priority")}}" @bind-Value="draft.Priority" />
            <BzsMaskedInput Label="{{T("示例预约编号", "Demo booking code")}}" Mask="AA-00" Required @bind-Value="draft.Code"
                            Description="{{T("使用虚构的编号，例如 ME-42。", "Use a fictional code, such as ME-42.")}}" autocomplete="off" />
            <BzsButton Type="BzsButtonType.Submit">{{T("确认预约", "Confirm appointment")}}</BzsButton>
            <p role="status">@status</p>
        </EditForm>

        @if (accepted is { } result)
        {
            <section aria-labelledby="example-appointment-result">
                <h2 id="example-appointment-result">{{T("已接受的预约", "Accepted appointment")}}</h2>
                <dl>
                    <dt>{{T("预约日期和时间", "Appointment date and time")}}</dt>
                    <dd>@result.When.ToString("g", CultureInfo.CurrentCulture)</dd>
                    <dt>{{T("后续联系日期范围", "Follow-up date range")}}</dt>
                    <dd>@result.Window.Start.ToString("d", CultureInfo.CurrentCulture) – @result.Window.End.ToString("d", CultureInfo.CurrentCulture)</dd>
                    <dt>{{T("日历颜色", "Calendar colour")}}</dt>
                    <dd>@result.Colour</dd>
                    <dt>{{T("优先级", "Priority")}}</dt>
                    <dd>@(result.Priority?.ToString(CultureInfo.CurrentCulture) ?? "{{T("未设置", "Not set")}}")</dd>
                    <dt>{{T("示例预约编号", "Demo booking code")}}</dt>
                    <dd>@result.Code.Insert(2, "-")</dd>
                </dl>
            </section>
        }

        @code {
            private static readonly BzsColorSwatch[] swatches =
            [
                new("{{T("海蓝色", "Ocean blue")}}", "{{BzsThemes.Light.Primary}}"),
                new("{{T("深青色", "Teal")}}", "#0F766E"),
                new("{{T("铜色", "Copper")}}", "#A45131"),
            ];
            private readonly Draft draft = new();
            private Accepted? accepted;
            private string? status;
            private int acceptedCount;

            private void Accept()
            {
                if (draft.When is not { } when || draft.FollowUp is not { } window
                    || draft.Colour is not { } colour || draft.Code is not { Length: 4 } code)
                {
                    return;
                }

                var result = new Accepted(when, window, colour, draft.Priority, code);
                if (result != accepted)
                {
                    accepted = result;
                    acceptedCount++;
                }

                status = $"{{T("预约已接受。已接受的提交次数：{acceptedCount}。", "Appointment accepted. Accepted submissions: {acceptedCount}.")}}";
            }

            private void Reject() => status = "{{T("请更正有误的字段，然后重新提交。", "Correct the highlighted fields and submit again.")}}";

            private sealed class Draft
            {
                public DateTime? When { get; set; } = new DateTime(2027, 2, 10, 14, 35, 0);
                public BzsDateRange? FollowUp { get; set; } = new BzsDateRange(new DateOnly(2027, 2, 12), new DateOnly(2027, 2, 20));
                public string? Colour { get; set; } = "{{BzsThemes.Light.Primary}}";
                public int? Priority { get; set; } = 3;
                public string? Code { get; set; }
            }

            private sealed record Accepted(DateTime When, BzsDateRange Window, string Colour, int? Priority, string Code);
        }
        """;
}
