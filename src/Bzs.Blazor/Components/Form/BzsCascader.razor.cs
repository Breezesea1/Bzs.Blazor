using System.Diagnostics.CodeAnalysis;
using Bzs.Blazor.Localization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Bzs.Blazor;

/// <summary>Edits an ordered path through choices that depend on the selected prefixes.</summary>
public sealed partial class BzsCascader
{
    private readonly BzsCurrentProviderCall<IReadOnlyList<BzsSelectOption<string>>> _calls = new();
    private BzsSelectOption<string>[] _roots = [];
    private ElementReference[] _selects = [];
    private Func<IReadOnlyList<string>, CancellationToken, ValueTask<IReadOnlyList<BzsSelectOption<string>>>>? _provider;
    private string[] _accepted = [];
    private string[] _intent = [];
    private View _view = new([], []);
    private View _acceptedView = new([], []);
    private View? _proposal;
    private int _depth;
    private long _version;
    private bool _queued;
    private bool _busy;
    private bool _failed;
    private bool _validate;
    private bool _submitted;
    private bool _acceptedResolved;
    private bool _userIntent;
    private bool _committing;
    private bool _disposed;

    [Inject] private IStringLocalizer<CollectionResources> Text { get; set; } = default!;

    /// <summary>Gets or sets the labels for every level of the path, starting at the root.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<string> LevelLabels { get; set; } = [];

    /// <summary>Gets or sets the root choices, whose nonempty values must be unique.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsSelectOption<string>> RootOptions { get; set; } = [];

    /// <summary>Gets or sets the function that loads the next level for a nonempty selected prefix.</summary>
    [Parameter] public Func<IReadOnlyList<string>, CancellationToken, ValueTask<IReadOnlyList<BzsSelectOption<string>>>>? OptionsProvider { get; set; }

    private string LevelId(int level) => level == 0 ? InputId : $"{InputId}-level-{level}";
    private string SelectionAt(int level) => level < _view.Path.Length ? _view.Path[level] : string.Empty;

    private string PlaceholderAt(int level, int count) => count > 0 ? Placeholder ?? Text["CascaderChoose"].Value
        : level < _view.Levels.Length ? Text["CascaderEmpty"].Value
        : _busy && level == _view.Path.Length ? Text["CascaderLoading"].Value
        : Text["CascaderChooseParent"].Value;

    private IReadOnlyDictionary<string, object> LevelAttributes(int level, bool empty)
    {
        var attributes = level == 0
            ? new Dictionary<string, object>(BuildInputAttributes("bzs-input bzs-cascader__select", supportsReadOnly: false), StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            {
                ["id"] = LevelId(level),
                ["class"] = $"bzs-input bzs-cascader__select {CssClass}",
                ["data-bzs-size"] = BzsAppearanceNames.Name(Size),
            };
        if (level > 0)
        {
            BzsAppearanceNames.Set(attributes, "shape", Shape);
            BzsAppearanceNames.Set(attributes, "material", Material);
            BzsAppearanceNames.Set(attributes, "density", Density);
            if (!string.IsNullOrWhiteSpace(Description)) attributes["aria-describedby"] = DescriptionId;
            if (Required) attributes["aria-required"] = "true";
            if (FieldError is not null)
            {
                attributes["aria-invalid"] = "true";
                attributes["aria-describedby"] = string.IsNullOrWhiteSpace(Description) ? ErrorId : $"{DescriptionId} {ErrorId}";
            }
        }
        attributes.Remove("name");
        attributes.Remove("required");
        attributes.Remove("placeholder");
        if (Disabled || ReadOnly || empty) attributes["disabled"] = "disabled";
        else attributes["data-bzs-light"] = "field";
        return attributes;
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        if (EditContext is { } context) context.OnValidationRequested += ValidateOnSubmit;
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (LevelLabels.Count == 0 || LevelLabels.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException("BzsCascader requires a label for each level.");
        }
        if (LevelLabels.Count > 1 && OptionsProvider is null)
        {
            throw new InvalidOperationException("BzsCascader requires OptionsProvider when there is more than one level.");
        }

        var value = Value ?? [];
        var sourceChanged = _depth != LevelLabels.Count || _provider != OptionsProvider || !_roots.SequenceEqual(RootOptions);
        if (!sourceChanged && _proposal is { } proposal && proposal.Path.SequenceEqual(value))
        {
            _accepted = proposal.Path;
            _acceptedView = proposal;
            _acceptedResolved = true;
            _proposal = null;
            if (!_busy) _view = proposal;
        }
        else if (sourceChanged || !_accepted.SequenceEqual(value) || (_userIntent && (Disabled || ReadOnly)))
        {
            StartAcceptedResolution(value, sourceChanged);
        }
        ValidateAccepted();
    }

    private void StartAcceptedResolution(IReadOnlyList<string> value, bool sourceChanged)
    {
        _version++;
        _calls.Cancel();
        if (sourceChanged)
        {
            _roots = SnapshotOptions(RootOptions);
            _provider = OptionsProvider;
            _depth = LevelLabels.Count;
            Array.Resize(ref _selects, _depth);
        }
        _accepted = value.ToArray();
        _intent = _accepted;
        var rootPath = _accepted.Length > 0 && CanChoose(_roots, _accepted[0]) ? _accepted[..1] : [];
        _view = _acceptedView = new([_roots], rootPath);
        _proposal = null;
        _userIntent = false;
        _failed = false;
        _queued = _busy = rootPath.Length > 0 && _depth > 1;
        _acceptedResolved = !_queued;
    }

    /// <inheritdoc />
    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_queued || _disposed) return Task.CompletedTask;
        _queued = false;
        return ResolveAsync(_intent, propose: false);
    }

    private Task ChangeAsync(int level, string? value)
    {
        if (_disposed || Disabled || ReadOnly || _committing || level >= _view.Levels.Length || level > _view.Path.Length
            || value == SelectionAt(level)
            || (!string.IsNullOrEmpty(value) && !CanChoose(_view.Levels[level], value)))
        {
            return Task.CompletedTask;
        }

        string[] desired;
        if (string.IsNullOrEmpty(value))
        {
            desired = _view.Path[..level];
        }
        else
        {
            var suffix = _accepted.AsSpan(Math.Min(_accepted.Length, level + 1));
            desired = new string[level + 1 + suffix.Length];
            _view.Path.AsSpan(0, level).CopyTo(desired);
            desired[level] = value;
            suffix.CopyTo(desired.AsSpan(level + 1));
        }
        _validate = true;
        _queued = false;
        return ResolveAsync(desired, propose: true);
    }

    private async Task RetryAsync()
    {
        if (!_failed || _disposed || Disabled || (_userIntent && ReadOnly)) return;
        var version = _version;
        // The retry button leaves the tab sequence while loading. Keep focus at the active parent.
        try
        {
            await _selects[_view.Path.Length - 1].FocusAsync(preventScroll: true);
        }
        catch (Exception exception) when (BzsJsModule.IsTransientFailure(exception))
        {
            return;
        }
        if (!_disposed && version == _version) await ResolveAsync(_intent, _userIntent);
    }

    private async Task ResolveAsync(string[] desired, bool propose)
    {
        var version = ++_version;
        _calls.Cancel();
        var previous = _view;
        var accepted = _acceptedView;
        var levelOptions = new List<IReadOnlyList<BzsSelectOption<string>>> { _roots };
        var path = new List<string>();
        var provider = _provider;
        _intent = desired;
        _userIntent = propose;
        _proposal = null;
        _failed = false;
        _busy = true;

        for (var level = 0; level < _depth; level++)
        {
            if (level == desired.Length || !CanChoose(levelOptions[level], desired[level]))
            {
                break;
            }
            path.Add(desired[level]);
            if (level + 1 == _depth) break;

            var prefix = path.ToArray();
            var next = OptionsFor(previous, prefix) ?? OptionsFor(accepted, prefix);
            if (next is null)
            {
                Show(new(levelOptions.ToArray(), prefix));
                var outcome = await _calls.RunAsync(async token =>
                    SnapshotOptions(await provider!(Array.AsReadOnly(prefix), token)));
                if (_disposed || version != _version || outcome is BzsCurrentProviderCallOutcome<IReadOnlyList<BzsSelectOption<string>>>.Superseded)
                {
                    return;
                }
                if (outcome is BzsCurrentProviderCallOutcome<IReadOnlyList<BzsSelectOption<string>>>.Failed failure)
                {
                    Logger.LogWarning(failure.Error, "A cascading choice lookup failed at level {Level}.", level + 2);
                    _failed = true;
                    _busy = false;
                    Show(_view);
                    return;
                }
                next = ((BzsCurrentProviderCallOutcome<IReadOnlyList<BzsSelectOption<string>>>.Succeeded)outcome).Value;
            }
            levelOptions.Add(next);
        }

        var result = new View(levelOptions.ToArray(), path.ToArray());
        if (!propose || _accepted.SequenceEqual(result.Path))
        {
            _acceptedView = result;
            _acceptedResolved = true;
        }
        else
        {
            _proposal = result;
            _committing = true;
            try
            {
                await ProposeValueAsync(Array.AsReadOnly(result.Path));
            }
            finally
            {
                _committing = false;
            }
        }

        if (_disposed || version != _version) return;
        if (!_acceptedResolved)
        {
            await ResolveAsync(_accepted, propose: false);
            return;
        }
        _userIntent = false;
        _busy = false;
        Show(_acceptedView);
    }

    private void Show(View view)
    {
        _view = view;
        ValidateAccepted();
        StateHasChanged();
    }

    private void ValidateOnSubmit(object? sender, ValidationRequestedEventArgs args)
    {
        _validate = true;
        _submitted = _busy;
        ValidateAccepted();
    }

    private void ValidateAccepted()
    {
        string? message = null;
        if (!Disabled)
        {
            if (_busy) message = _submitted ? Text["CascaderPending"].Value : null;
            else if (_failed) message = _validate ? Text["CascaderFailed"].Value : null;
            else if (!_acceptedView.Path.SequenceEqual(_accepted)) message = Text["CascaderInvalid"];
            else if (_validate && Required && _accepted.Length < LevelLabels.Count) message = Text["CascaderRequired"];
        }
        SetEntryErrors(message is null ? [] : [message]);
    }

    private static IReadOnlyList<BzsSelectOption<string>>? OptionsFor(View view, string[] prefix) =>
        view.Levels.Length > prefix.Length && view.Path.AsSpan().StartsWith(prefix)
            ? view.Levels[prefix.Length] : null;

    private static bool CanChoose(IReadOnlyList<BzsSelectOption<string>> options, string value) =>
        options.Any(option => !option.Disabled && option.Value == value);

    private static BzsSelectOption<string>[] SnapshotOptions(IReadOnlyList<BzsSelectOption<string>> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var copy = options.ToArray();
        var values = new HashSet<string>(StringComparer.Ordinal);
        foreach (var option in copy)
        {
            if (option is null || string.IsNullOrWhiteSpace(option.Value) || !values.Add(option.Value))
            {
                throw new InvalidOperationException("Cascader options require unique, nonempty values at each level.");
            }
        }
        return copy;
    }

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out IReadOnlyList<string> result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        result = [];
        validationErrorMessage = Text["CascaderInvalid"];
        return false;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _disposed = true;
            _calls.Dispose();
            if (EditContext is { } context) context.OnValidationRequested -= ValidateOnSubmit;
        }
        base.Dispose(disposing);
    }

    private sealed record View(IReadOnlyList<BzsSelectOption<string>>[] Levels, string[] Path);
}
