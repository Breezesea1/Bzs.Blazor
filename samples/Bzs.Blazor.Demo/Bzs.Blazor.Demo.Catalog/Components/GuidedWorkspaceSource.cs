using System.Globalization;
using static Bzs.Blazor.Demo.Client.Components.GuidedWorkspaceText;

namespace Bzs.Blazor.Demo.Client.Components;

internal static class GuidedWorkspaceSource
{
    internal static string Create(double paneSize, int keyboardStep, BzsSplitterOrientation orientation) => $$"""
        @using Bzs.Blazor

        <BzsSplitter @bind-FirstPaneSize="_paneSize" MinimumFirstPaneSize="30" MaximumFirstPaneSize="70"
                     KeyboardStep="{{keyboardStep}}" Orientation="BzsSplitterOrientation.{{orientation}}"
                     AccessibleName="{{T("调整交接和记录窗格", "Resize handoff and record panes")}}">
            <Toolbar>
                <div role="toolbar" aria-label="{{T("交接操作", "Handoff actions")}}">
                    <BzsSplitButton @bind-Open="_menuOpen" PrimaryClick="Continue" PrimaryDisabled="@(_step == "ready")"
                                    MenuAccessibleName="{{T("其他操作", "Other actions")}}">
                        <PrimaryContent>{{T("继续", "Continue")}}</PrimaryContent>
                        <ChildContent>
                            @if (_step == "prepare")
                            {
                                <BzsMenuItem Text="{{T("申请专项审核", "Request specialist review")}}" Activated="RequestSpecialistReview" />
                            }
                            else
                            {
                                <BzsMenuItem Text="{{T("返回准备步骤", "Return to preparation")}}" Activated="ReturnToPreparation" />
                            }
                        </ChildContent>
                    </BzsSplitButton>
                    <p role="status">@_status</p>
                </div>
            </Toolbar>
            <FirstPane>
                <BzsStepper Steps="@Steps" @bind-CurrentId="_step" CompletedIds="@Completed"
                            AccessibleName="{{T("交接进度", "Handoff progress")}}" />
                <BzsTextInput Label="{{T("交接备注", "Handoff note")}}" @bind-Value="_note" UpdateMode="BzsInputUpdateMode.Input" />
            </FirstPane>
            <SecondPane>
                <label>
                    {{T("设备记录", "Equipment record")}}
                    <select @bind="_recordId">
                        <option value="camera">{{T("相机套件", "Camera kit")}}</option>
                        <option value="recorder">{{T("现场录音机", "Field recorder")}}</option>
                    </select>
                </label>
                <BzsAccordion Items="@Sections" @bind-ExpandedIds="_expanded" AllowMultiple="true">
                    <SectionContent Context="section">
                        @if (section.Id == "details")
                        {
                            <BzsDescriptions>
                                <BzsDescriptionItem Label="{{T("资产编号", "Asset ID")}}" Value="@(IsRecorder ? "REC-17" : "CAM-24")" />
                                <BzsDescriptionItem Label="{{T("负责小组", "Owner")}}" Value="@(IsRecorder ? "{{T("音频组", "Audio team")}}" : "{{T("影像组", "Imaging team")}}")" />
                            </BzsDescriptions>
                            <BzsStatistic Label="{{T("备用电池", "Spare batteries")}}" Value="@(IsRecorder ? 4m : 2m)" />
                        }
                        else
                        {
                            <BzsTimeline Items="@(IsRecorder ? RecorderEvents : CameraEvents)" />
                        }
                    </SectionContent>
                </BzsAccordion>
            </SecondPane>
        </BzsSplitter>

        @code {
            private double _paneSize = {{paneSize.ToString("G", CultureInfo.InvariantCulture)}};
            private string _step = "prepare";
            private int _furthestStep;
            private bool _menuOpen;
            private string? _status;
            private string? _note;
            private string _recordId = "camera";
            private IReadOnlyCollection<string> _expanded = [];
            private bool IsRecorder => _recordId == "recorder";

            private IReadOnlyList<BzsStep> Steps =>
            [
                new("prepare", "{{T("准备", "Prepare")}}"),
                new("review", "{{T("审核", "Review")}}", Disabled: _furthestStep < 1),
                new("ready", "{{T("就绪", "Ready")}}", Disabled: _furthestStep < 2),
            ];

            private IReadOnlyCollection<string> Completed => _furthestStep switch
            {
                1 => ["prepare"],
                2 => ["prepare", "review"],
                _ => [],
            };

            private static readonly BzsAccordionSection[] Sections =
            [
                new("details", "{{T("记录详情", "Record details")}}"),
                new("history", "{{T("事件记录", "Event history")}}"),
            ];

            private static readonly BzsTimelineEntry[] RecorderEvents =
            [
                new(EventTime(11), "{{T("电池已打包", "Batteries packed")}}"),
                new(EventTime(9), "{{T("录音机已登记", "Recorder checked in")}}"),
                new(EventTime(10), "{{T("固件已更新", "Firmware updated")}}"),
            ];

            private static readonly BzsTimelineEntry[] CameraEvents =
            [
                new(EventTime(10), "{{T("镜头已清洁", "Lenses cleaned")}}"),
                new(EventTime(8), "{{T("相机已登记", "Camera checked in")}}"),
                new(EventTime(11), "{{T("相机套件已打包", "Camera kit packed")}}"),
            ];

            private static DateTimeOffset EventTime(int hour) => new(2026, 12, 18, hour, 0, 0, TimeSpan.Zero);

            private void Continue()
            {
                if (_step == "prepare")
                {
                    AdvanceToReview("{{T("已申请常规审核。", "Standard review requested.")}}");
                }
                else if (_step == "review")
                {
                    _step = "ready";
                    _furthestStep = 2;
                    _status = "{{T("交接已就绪。", "Handoff is ready.")}}";
                }
            }

            private void RequestSpecialistReview() => AdvanceToReview("{{T("已申请专项审核。", "Specialist review requested.")}}");

            private void ReturnToPreparation()
            {
                _step = "prepare";
                _status = "{{T("已返回准备步骤。", "Returned to preparation.")}}";
            }

            private void AdvanceToReview(string status)
            {
                _step = "review";
                _furthestStep = Math.Max(_furthestStep, 1);
                _status = status;
                _menuOpen = false;
            }
        }
        """;
}
