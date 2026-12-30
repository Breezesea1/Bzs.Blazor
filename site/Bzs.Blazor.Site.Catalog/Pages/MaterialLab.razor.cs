using System.Globalization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Bzs.Blazor.Site.Client.Components;

namespace Bzs.Blazor.Site.Client.Pages;

public sealed partial class MaterialLab
{
    private sealed record Project
    {
        public string? Name { get; set; } = "Orion";
        public string Section { get; set; } = "studio";
        public bool Notify { get; set; } = true;
    }

    private static readonly MaterialSettings Defaults = new() { Ribbon = true };
    private MaterialSettings _settings = Defaults;
    private string _json = MaterialExport.Json(Defaults);
    private string? _importError;
    private string? _importStatus;
    private bool _editingJson;
    private BzsTheme _theme = BzsThemes.Default;
    private Project _accepted = new();
    private readonly Project _draft = new();
    private EditContext _editContext = default!;
    private ValidationMessageStore _messages = default!;
    private IJSObjectReference? _module;
    private bool _disposed;
    private bool _open;
    private bool _policyError;
    private bool _sourceAvailable = true;
    private string? _nonce;
    private int _saves;
    private static readonly BzsOpticalSource Pattern = BzsOpticalSource.Image(OpticalPattern.Url);

    private static string Text(string zh, string en) =>
        DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? zh : en;

    private static string SectionName(string key) => key switch
    {
        "library" => Text("资料库", "Library"),
        "studio" => Text("工作室", "Studio"),
        _ => Text("实验区", "Sandbox"),
    };

    private static IReadOnlyList<BzsSelectOption<string>> Workspaces =>
    [
        new("studio", SectionName("studio")),
        new("library", SectionName("library")),
        new("sandbox", SectionName("sandbox")),
    ];

    private BzsOpticalSource? Scene => !_sourceAvailable || !_settings.Detailed
        ? null
        : _settings.Ribbon ? GlassRibbon.Source : Pattern;

    private string Background => !_settings.Detailed ? bool.FalseString : _settings.Ribbon ? bool.TrueString : "Pattern";

    private void ChooseBackground(string? value) => Apply(_settings with
    {
        Detailed = value != bool.FalseString,
        Ribbon = value == bool.TrueString,
    });

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        try
        {
            var module = await JS.InvokeAsync<IJSObjectReference>("import", "./_content/Bzs.Blazor.Site.Catalog/Pages/MaterialLab.razor.js");
            if (_disposed)
            {
                await module.DisposeAsync();
                return;
            }

            _module = module;
            _nonce = await module.InvokeAsync<string?>("readStyleNonce");
            if (string.IsNullOrWhiteSpace(_nonce))
            {
                _policyError = true;
            }
            else
            {
                Apply(_settings);
            }
        }
        catch (JSException)
        {
            _policyError = true;
        }

        if (!_disposed) StateHasChanged();
    }

    private void Apply(MaterialSettings settings)
    {
        var theme = settings.ToTheme();
        _settings = settings;
        _theme = theme;
        _importStatus = null;
        if (!_editingJson)
        {
            _json = MaterialExport.Json(settings);
        }
    }

    private void ResetSettings()
    {
        _editingJson = false;
        _importError = null;
        Apply(Defaults);
    }

    private void ExportJson()
    {
        _editingJson = false;
        _json = MaterialExport.Json(_settings);
        _importStatus = Text("已生成当前配置。", "Current profile exported.");
        _importError = null;
    }

    private void ImportJson()
    {
        try
        {
            var settings = MaterialExport.Import(_json);
            _editingJson = false;
            Apply(settings);
            _importStatus = Text("已应用主题，草稿保持不变。", "Theme applied. Your draft is intact.");
            _importError = null;
        }
        catch (FormatException)
        {
            _importStatus = null;
            _importError = Text(
                "请使用版本 1 的 JSON，检查颜色、数值范围和选项。已保留原主题。",
                "Use version 1 JSON with valid colours, ranges and choices. The previous theme is still active.");
        }
    }

    protected override void OnInitialized()
    {
        _editContext = new EditContext(_draft);
        _messages = new ValidationMessageStore(_editContext);
        _editContext.OnFieldChanged += (_, args) =>
        {
            if (args.FieldIdentifier.FieldName == nameof(Project.Name))
            {
                Validate();
            }
        };
    }

    private bool Validate()
    {
        _messages.Clear();
        var valid = !string.IsNullOrWhiteSpace(_draft.Name);
        if (!valid)
        {
            _messages.Add(_editContext.Field(nameof(Project.Name)), Text("请输入项目名称。", "Enter a project name."));
        }
        _editContext.NotifyValidationStateChanged();
        return valid;
    }

    private void Submit()
    {
        if (!Validate()) return;
        _accepted = _draft with { };
        _saves++;
        _open = false;
        _editContext.MarkAsUnmodified();
    }

    private void ShowDialog() => _open = true;
    private void DialogChanged(bool open)
    {
        if (!open) Cancel();
    }

    private void Cancel()
    {
        // Keep the inline form and its focused action mounted across a reset.
        _open = false;
        _draft.Name = _accepted.Name;
        _draft.Section = _accepted.Section;
        _draft.Notify = _accepted.Notify;
        _messages.Clear();
        _editContext.MarkAsUnmodified();
        _editContext.NotifyValidationStateChanged();
    }

    private void ToggleScene() => _sourceAvailable = !_sourceAvailable;

    private void HandleSceneKey(KeyboardEventArgs args)
    {
        if (args.AltKey && args.Key.Equals("l", StringComparison.OrdinalIgnoreCase) && !args.Repeat)
        {
            ToggleScene();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_module is not null)
        {
            try { await _module.DisposeAsync(); }
            catch (JSDisconnectedException) { }
        }
    }
}
