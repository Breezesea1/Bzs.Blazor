using System.Linq.Expressions;
using System.Globalization;
using AngleSharp.Html.Parser;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Bzs.Blazor.Tests;

public sealed class AutocompleteTests
{
    [Fact]
    public async Task ProviderAdapterDebouncesBeforeInvokingProvider()
    {
        var delayStarted = new TaskCompletionSource<(TimeSpan Delay, CancellationToken Token)>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseDelay = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new DelegateProvider<string>((query, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string>>>([new(query, query)]));
        using var adapter = new BzsAutocompleteProviderAdapter<string>(
            provider,
            async (delay, token) =>
            {
                delayStarted.TrySetResult((delay, token));
                await releaseDelay.Task.WaitAsync(token);
            });

        var request = adapter.QueryAsync("al", TimeSpan.FromMilliseconds(275));
        var observedDelay = await delayStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(TimeSpan.FromMilliseconds(275), observedDelay.Delay);
        Assert.Equal(0, provider.CallCount);

        releaseDelay.SetResult();
        var outcome = await request;

        var succeeded = Assert.IsType<
            BzsCurrentProviderCallOutcome<IReadOnlyList<BzsAutocompleteOption<string>>>.Succeeded>(outcome);
        Assert.Equal(1, provider.CallCount);
        Assert.Equal("al", Assert.Single(succeeded.Value).Value);
    }

    [Fact]
    public async Task ProviderAdapterBypassesDebounceForRetry()
    {
        var provider = new DelegateProvider<string>((query, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string>>>([new(query, query)]));
        using var adapter = new BzsAutocompleteProviderAdapter<string>(
            provider,
            (_, _) => throw new InvalidOperationException("Retry must not wait."));

        var outcome = await adapter.QueryAsync(
            "al",
            TimeSpan.FromMilliseconds(275),
            bypassDebounce: true);

        var succeeded = Assert.IsType<
            BzsCurrentProviderCallOutcome<IReadOnlyList<BzsAutocompleteOption<string>>>.Succeeded>(outcome);
        Assert.Equal("al", Assert.Single(succeeded.Value).Value);
        Assert.Equal(1, provider.CallCount);
    }

    [Fact]
    public async Task ProviderAdapterRejectsANullSuggestionCollectionWithTheFeatureError()
    {
        var provider = new DelegateProvider<string>((_, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string>>>(null!));
        using var adapter = new BzsAutocompleteProviderAdapter<string>(provider);

        var outcome = await adapter.QueryAsync("al", TimeSpan.Zero);

        var failed = Assert.IsType<
            BzsCurrentProviderCallOutcome<IReadOnlyList<BzsAutocompleteOption<string>>>.Failed>(outcome);
        Assert.Equal("The autocomplete provider returned a null suggestion collection.", failed.Error.Message);
    }

    [Fact]
    public void ProviderFailureIsObservableAndRetryPreservesTheQuery()
    {
        using var context = CreateContext();
        Exception? observedFailure = null;
        var provider = new SequenceProvider<string?>(
            (_, _) => ValueTask.FromException<IReadOnlyList<BzsAutocompleteOption<string?>>>(
                new InvalidOperationException("Provider unavailable.")),
            (_, _) => ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>(
                [new("alpha", "Alpha")]));
        var model = new AutocompleteModel();
        var editContext = new EditContext(model);
        var cut = RenderAutocomplete(
            context,
            editContext,
            model,
            provider,
            builder => builder.AddAttribute(
                10,
                nameof(BzsAutocomplete<string?>.ProviderFailed),
                EventCallback.Factory.Create<Exception>(model, error => observedFailure = error)));

        cut.Find("[role='combobox']").Input("al");

        Assert.Contains("Suggestions could not be loaded", cut.Find("[role='alert']").TextContent, StringComparison.Ordinal);
        Assert.Equal("al", cut.Find("[role='combobox']").GetAttribute("value"));
        Assert.Equal("Provider unavailable.", observedFailure?.Message);

        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Retry").Click();

        Assert.Equal("al", cut.Find("[role='combobox']").GetAttribute("value"));
        Assert.Equal("Alpha", Assert.Single(cut.FindAll("[role='option']")).TextContent.Trim());
        Assert.Equal(2, provider.CallCount);
    }

    [Fact]
    public void DeclinedSuggestionNeverChangesTheAcceptedValueOrNativeFormPost()
    {
        using var context = CreateContext();
        var provider = new DelegateProvider<string?>((_, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>([new("beta", "Beta")]));
        var model = new AutocompleteModel { Choice = "existing" };
        var proposed = new List<string?>();
        var cut = context.Render<BzsAutocomplete<string?>>(parameters => parameters
            .Add(p => p.Value, model.Choice)
            .Add(p => p.ValueExpression, () => model.Choice)
            .Add(p => p.Provider, provider)
            .Add(p => p.DebounceDelay, TimeSpan.Zero)
            .Add(p => p.ValueChanged, (string? candidate) => proposed.Add(candidate)));

        var input = cut.Find("[role=combobox]");
        input.Input("b");
        Assert.Equal("existing", cut.Find("input[type=hidden]").GetAttribute("value"));
        input.KeyDown("Enter");
        Assert.Equal([null, "beta"], proposed);
        Assert.Equal("existing", input.GetAttribute("value"));
        Assert.Equal("existing", cut.Find("input[type=hidden]").GetAttribute("value"));
    }

    [Fact]
    public void StrictModeClearsTheOldSelectionAndRejectsUnmatchedText()
    {
        using var context = CreateContext();
        var provider = new DelegateProvider<string?>((_, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>([]));
        var model = new AutocompleteModel { Choice = "existing" };
        var editContext = new EditContext(model);
        var cut = RenderAutocomplete(context, editContext, model, provider);

        cut.Find("[role='combobox']").Input("custom");
        cut.Find("[role='combobox']").KeyDown("Enter");

        Assert.Null(model.Choice);
        Assert.Contains("must match a suggestion", cut.Find("[role='alert']").TextContent, StringComparison.Ordinal);
        Assert.Equal("custom", cut.Find("[role='combobox']").GetAttribute("value"));
    }

    [Fact]
    public void AcceptedControlledClearDoesNotEraseTheUsersActiveQuery()
    {
        using var context = CreateContext();
        var provider = new DelegateProvider<string?>((_, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>([]));
        var model = new AutocompleteModel { Choice = "existing" };
        var expression = (Expression<Func<string?>>)(() => model.Choice);
        IRenderedComponent<BzsAutocomplete<string?>>? cut = null;
        cut = context.Render<BzsAutocomplete<string?>>(parameters => parameters
            .Add(component => component.Value, model.Choice)
            .Add(component => component.ValueExpression, expression)
            .Add(component => component.Provider, provider)
            .Add(component => component.DebounceDelay, TimeSpan.Zero)
            .Add(component => component.ValueChanged, value =>
            {
                model.Choice = value;
                cut!.Render(updated => updated.Add(component => component.Value, value));
            }));

        cut.Find("[role='combobox']").Input("custom");

        Assert.Null(model.Choice);
        Assert.Equal("custom", cut.Find("[role='combobox']").GetAttribute("value"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("existing")]
    public void ParentRerenderAfterTheInputCallbackPreservesThePendingSearch(string initial)
    {
        using var context = CreateContext();
        var provider = new DelegateProvider<string?>((_, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>([new("alicia", "Alicia Santos")]));
        var model = new AutocompleteModel { Choice = initial };
        var cut = context.Render<BzsAutocomplete<string?>>(parameters => parameters
            .Add(p => p.Value, model.Choice)
            .Add(p => p.ValueExpression, () => model.Choice)
            .Add(p => p.Provider, provider)
            .Add(p => p.DebounceDelay, TimeSpan.Zero)
            .Add(p => p.ValueChanged, value => model.Choice = value));

        cut.Find("[role=combobox]").Input("Alicia");
        Assert.Null(model.Choice);
        cut.Render(parameters => parameters.Add(p => p.Value, model.Choice));
        Assert.Equal("Alicia", cut.Find("[role=combobox]").GetAttribute("value"));
        Assert.Equal("Alicia Santos", cut.Find("[role=option]").TextContent.Trim());
        cut.Find("[role=combobox]").KeyDown("Enter");
        cut.Render(parameters => parameters.Add(p => p.Value, model.Choice));
        Assert.Equal("alicia", model.Choice);
        Assert.Equal("Alicia Santos", cut.Find("[role=combobox]").GetAttribute("value"));
        Assert.Equal("alicia", cut.Find("input[type=hidden]").GetAttribute("value"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DelayedClearDecisionAfterAnUnchangedParentRenderPreservesTheReplacementSearch(bool accept)
    {
        using var context = CreateContext();
        var allowClear = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var clearRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var searches = new List<string>();
        var provider = new DelegateProvider<string?>((query, _) =>
        {
            searches.Add(query);
            return ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>([new("alicia", "Alicia Santos")]);
        });
        var model = new AutocompleteModel { Choice = "existing" };
        IRenderedComponent<BzsAutocomplete<string?>>? cut = null;
        cut = context.Render<BzsAutocomplete<string?>>(parameters => parameters
            .Add(p => p.Value, model.Choice)
            .Add(p => p.ValueExpression, () => model.Choice)
            .Add(p => p.Provider, provider)
            .Add(p => p.DebounceDelay, TimeSpan.Zero)
            .Add(p => p.ValueChanged, async value =>
            {
                clearRequested.SetResult();
                await allowClear.Task;
                if (accept)
                {
                    model.Choice = value;
                }
                cut!.Render(updated => updated.Add(p => p.Value, model.Choice));
            }));

        var input = cut.Find("[role='combobox']").TriggerEventAsync("oninput", new ChangeEventArgs { Value = "Alicia" });
        await clearRequested.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cut.Render(updated => updated.Add(p => p.Value, model.Choice));
        var postedValueWhilePending = cut.Find("input[type=hidden]").GetAttribute("value");
        var queryWhilePending = cut.Find("[role='combobox']").GetAttribute("value");

        allowClear.SetResult();
        await input;

        Assert.Equal("existing", postedValueWhilePending);
        Assert.Equal("Alicia", queryWhilePending);
        Assert.Equal(accept ? null : "existing", model.Choice);
        Assert.Equal(accept ? "" : "existing", cut.Find("input[type=hidden]").GetAttribute("value"));
        Assert.Equal("Alicia", cut.Find("[role='combobox']").GetAttribute("value"));
        Assert.Equal(["Alicia"], searches);
        Assert.Equal("Alicia Santos", cut.Find("[role='option']").TextContent.Trim());
    }

    [Fact]
    public void KeyboardSelectionSkipsDisabledOptionsAndClearResetsTheValue()
    {
        using var context = CreateContext();
        var options = new BzsAutocompleteOption<string?>[]
        {
            new("disabled", "Disabled", disabled: true),
            new("alpha", "Alpha"),
            new("beta", "Beta"),
        };
        var provider = new DelegateProvider<string?>((_, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>(options));
        var model = new AutocompleteModel();
        var editContext = new EditContext(model);
        var changedFields = new List<FieldIdentifier>();
        editContext.OnFieldChanged += (_, args) => changedFields.Add(args.FieldIdentifier);
        var cut = RenderAutocomplete(context, editContext, model, provider);

        var input = cut.Find("[role='combobox']");
        input.Input("a");
        input = cut.Find("[role='combobox']");

        Assert.Equal("list", input.GetAttribute("aria-autocomplete"));
        Assert.Equal("listbox", input.GetAttribute("aria-haspopup"));
        Assert.Equal("true", input.GetAttribute("aria-expanded"));
        Assert.Equal(cut.Find("[role='listbox']").Id, input.GetAttribute("aria-controls"));
        Assert.EndsWith("-option-1", input.GetAttribute("aria-activedescendant"), StringComparison.Ordinal);

        input.KeyDown("ArrowDown");
        input = cut.Find("[role='combobox']");
        Assert.EndsWith("-option-2", input.GetAttribute("aria-activedescendant"), StringComparison.Ordinal);
        input.KeyDown("Enter");

        Assert.Equal("beta", model.Choice);
        cut.Render();
        Assert.Equal("Beta", cut.Find("[role='combobox']").GetAttribute("value"));
        Assert.Equal("false", cut.Find("[role='combobox']").GetAttribute("aria-expanded"));

        cut.Find("button[aria-label='Clear']").Click();

        Assert.Null(model.Choice);
        cut.Render();
        Assert.Equal(string.Empty, cut.Find("[role='combobox']").GetAttribute("value"));
        Assert.Equal(2, changedFields.Count(field => field.Equals(new FieldIdentifier(model, nameof(model.Choice)))));
    }

    [Fact]
    public void ResultTemplateRendersProviderSuggestions()
    {
        using var context = CreateContext();
        var provider = new DelegateProvider<string?>((_, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>(
                [new("alpha", "Alpha") { Description = "First project" }]));
        var model = new AutocompleteModel();
        var editContext = new EditContext(model);
        var cut = RenderAutocomplete(
            context,
            editContext,
            model,
            provider,
            builder => builder.AddAttribute(
                10,
                nameof(BzsAutocomplete<string?>.ResultTemplate),
                (RenderFragment<BzsAutocompleteOption<string?>>)(option => content =>
                    content.AddContent(0, $"{option.Label}: {option.Description}"))));

        cut.Find("[role='combobox']").Input("al");

        Assert.Equal("Alpha: First project", Assert.Single(cut.FindAll("[role='option']")).TextContent.Trim());
    }

    [Fact]
    public void QueriesShorterThanTheMinimumDoNotInvokeTheProvider()
    {
        using var context = CreateContext();
        var provider = new DelegateProvider<string?>((_, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>([new("alpha", "Alpha")]));
        var model = new AutocompleteModel();
        var editContext = new EditContext(model);
        var cut = RenderAutocomplete(
            context,
            editContext,
            model,
            provider,
            builder => builder.AddAttribute(10, nameof(BzsAutocomplete<string?>.MinimumQueryLength), 2));

        cut.Find("[role='combobox']").Input("a");

        Assert.Equal(0, provider.CallCount);
        Assert.Equal("false", cut.Find("[role='combobox']").GetAttribute("aria-expanded"));
    }

    [Fact]
    public async Task AStaleProviderResultCannotReplaceTheLatestSuggestions()
    {
        using var context = CreateContext();
        var firstCompletion = new TaskCompletionSource<IReadOnlyList<BzsAutocompleteOption<string?>>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var secondCompletion = new TaskCompletionSource<IReadOnlyList<BzsAutocompleteOption<string?>>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new DelegateProvider<string?>((query, _) =>
        {
            if (query == "a")
            {
                firstStarted.TrySetResult();
                return new ValueTask<IReadOnlyList<BzsAutocompleteOption<string?>>>(firstCompletion.Task);
            }

            secondStarted.TrySetResult();
            return new ValueTask<IReadOnlyList<BzsAutocompleteOption<string?>>>(secondCompletion.Task);
        });
        var model = new AutocompleteModel();
        var editContext = new EditContext(model);
        var cut = RenderAutocomplete(context, editContext, model, provider);

        var firstInput = cut.Find("[role='combobox']")
            .TriggerEventAsync("oninput", new ChangeEventArgs { Value = "a" });
        await firstStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var secondInput = cut.Find("[role='combobox']")
            .TriggerEventAsync("oninput", new ChangeEventArgs { Value = "al" });
        await secondStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        secondCompletion.SetResult([new("latest", "Latest")]);
        await secondInput;
        firstCompletion.SetResult([new("stale", "Stale")]);
        await firstInput;

        Assert.Equal("Latest", Assert.Single(cut.FindAll("[role='option']")).TextContent.Trim());
    }

    [Fact]
    public async Task NewQueryClearsOldSuggestionsAndStartsAtTheFirstEnabledDuplicateSuggestion()
    {
        using var context = CreateContext();
        var nextStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var nextCompletion = new TaskCompletionSource<IReadOnlyList<BzsAutocompleteOption<string?>>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var retainedSuggestion = new BzsAutocompleteOption<string?>("shared", "Previously active");
        var provider = new SequenceProvider<string?>(
            (_, _) => ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>(
            [
                new("alpha", "Alpha"),
                new("beta", "Beta"),
                retainedSuggestion,
            ]),
            (_, _) =>
            {
                nextStarted.TrySetResult();
                return new ValueTask<IReadOnlyList<BzsAutocompleteOption<string?>>>(nextCompletion.Task);
            });
        var model = new AutocompleteModel();
        var editContext = new EditContext(model);
        var cut = RenderAutocomplete(context, editContext, model, provider);

        cut.Find("[role='combobox']").Input("a");
        cut.Find("[role='combobox']").KeyDown("ArrowDown");
        cut.Find("[role='combobox']").KeyDown("ArrowDown");

        var nextInput = cut.Find("[role='combobox']")
            .TriggerEventAsync("oninput", new ChangeEventArgs { Value = "al" });
        await nextStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cut.WaitForAssertion(() =>
        {
            Assert.Empty(cut.FindAll("[role='option']"));
            Assert.Equal("Loading suggestions", cut.Find("[role='status']").TextContent.Trim());
        });

        nextCompletion.SetResult(
        [
            new("unavailable", "Unavailable", disabled: true),
            new("shared", "First enabled"),
            retainedSuggestion,
        ]);
        await nextInput;
        cut.WaitForAssertion(() =>
        {
            Assert.Equal(3, cut.FindAll("[role='option']").Count);
            Assert.EndsWith(
                "-option-1",
                cut.Find("[role='combobox']").GetAttribute("aria-activedescendant"),
                StringComparison.Ordinal);
        });
        await cut.Find("[role='combobox']").TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "Enter" });

        Assert.Equal("shared", model.Choice);
        cut.Render();
        Assert.Equal("First enabled", cut.Find("[role='combobox']").GetAttribute("value"));
    }

    [Fact]
    public async Task PendingProviderRequestRendersLoadingState()
    {
        using var context = CreateContext();
        var providerStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var providerCompletion = new TaskCompletionSource<IReadOnlyList<BzsAutocompleteOption<string?>>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new DelegateProvider<string?>((_, _) =>
        {
            providerStarted.TrySetResult();
            return new ValueTask<IReadOnlyList<BzsAutocompleteOption<string?>>>(providerCompletion.Task);
        });
        var model = new AutocompleteModel();
        var editContext = new EditContext(model);
        var cut = RenderAutocomplete(context, editContext, model, provider);

        var input = cut.Find("[role='combobox']");
        var inputEvent = input.TriggerEventAsync("oninput", new ChangeEventArgs { Value = "al" });
        await providerStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("true", cut.Find("[role='listbox']").GetAttribute("aria-busy"));
            Assert.Equal("Loading suggestions", cut.Find("[role='status']").TextContent.Trim());
        });

        providerCompletion.SetResult([new("alpha", "Alpha")]);
        await inputEvent;

        Assert.Equal("false", cut.Find("[role='listbox']").GetAttribute("aria-busy"));
        Assert.Equal("Alpha", Assert.Single(cut.FindAll("[role='option']")).TextContent.Trim());
    }

    [Fact]
    public async Task EnterDuringLoadingDoesNotCommitTheUnmatchedQuery()
    {
        using var context = CreateContext();
        var providerStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var providerCompletion = new TaskCompletionSource<IReadOnlyList<BzsAutocompleteOption<string?>>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new DelegateProvider<string?>((_, _) =>
        {
            providerStarted.TrySetResult();
            return new ValueTask<IReadOnlyList<BzsAutocompleteOption<string?>>>(providerCompletion.Task);
        });
        var model = new AutocompleteModel();
        var editContext = new EditContext(model);
        var cut = RenderAutocomplete(context, editContext, model, provider);

        var inputEvent = cut.Find("[role='combobox']")
            .TriggerEventAsync("oninput", new ChangeEventArgs { Value = "al" });
        await providerStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cut.WaitForAssertion(() => Assert.Equal("Loading suggestions", cut.Find("[role='status']").TextContent.Trim()));

        await cut.Find("[role='combobox']").TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "Enter" });

        Assert.Null(model.Choice);
        Assert.Empty(cut.FindAll("[role='alert']"));

        providerCompletion.SetResult([new("alpha", "Alpha")]);
        await inputEvent;

        Assert.Null(model.Choice);
        Assert.Empty(cut.FindAll("[role='alert']"));
        Assert.Equal("Alpha", Assert.Single(cut.FindAll("[role='option']")).TextContent.Trim());
    }

    [Fact]
    public async Task DisablingCancelsTheProviderAndClosesTheSuggestionPanel()
    {
        using var context = CreateContext();
        var requestStarted = new TaskCompletionSource<CancellationToken>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new DelegateProvider<string?>(async (_, cancellationToken) =>
        {
            requestStarted.TrySetResult(cancellationToken);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return [];
        });
        var model = new AutocompleteModel();
        var editContext = new EditContext(model);
        var cut = RenderAutocomplete(context, editContext, model, provider);

        var inputEvent = cut.Find("[role='combobox']")
            .TriggerEventAsync("oninput", new ChangeEventArgs { Value = "al" });
        var token = await requestStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        cut.FindComponent<BzsAutocomplete<string?>>()
            .Render(parameters => parameters.Add(component => component.Disabled, true));
        await inputEvent;

        Assert.True(token.IsCancellationRequested);
        Assert.Equal("false", cut.Find("[role='combobox']").GetAttribute("aria-expanded"));
        Assert.Empty(cut.FindAll("[role='listbox']"));
    }

    [Fact]
    public void LibraryOwnedAutocompleteTextUsesTheActiveUiCulture()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("zh-Hans");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
            using var context = CreateContext();
            var provider = new DelegateProvider<string?>((_, _) =>
                ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>([]));
            var model = new AutocompleteModel();
            var editContext = new EditContext(model);
            var cut = RenderAutocomplete(context, editContext, model, provider);

            cut.Find("[role='combobox']").Input("al");

            Assert.Equal("未找到建议", cut.Find("[role='status']").TextContent.Trim());
            Assert.Equal("清除", cut.Find("button.bzs-autocomplete__clear").GetAttribute("aria-label"));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public async Task DisposalCleansUpBothInteropModules()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var overlayModule = context.JSInterop.SetupModule(BzsAnchoredOverlaySession.ModulePath);
        overlayModule.SetupVoid(BzsAnchoredOverlaySession.InitializeMethod, _ => true).SetVoidResult();
        overlayModule.SetupVoid(BzsAnchoredOverlaySession.SetOpenMethod, _ => true).SetVoidResult();
        var overlayDispose = overlayModule.SetupVoid(BzsAnchoredOverlaySession.DisposeMethod, _ => true)
            .SetVoidResult();
        var keyboardModule = context.JSInterop.SetupModule(BzsAutocompleteInterop.ModulePath);
        keyboardModule.SetupVoid(BzsAutocompleteInterop.InitializeMethod, _ => true).SetVoidResult();
        var keyboardDispose = keyboardModule.SetupVoid(BzsAutocompleteInterop.DisposeMethod, _ => true)
            .SetVoidResult();
        var provider = new DelegateProvider<string?>((_, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>([]));
        var model = new AutocompleteModel();
        var editContext = new EditContext(model);
        var cut = RenderAutocomplete(context, editContext, model, provider);

        await cut.FindComponent<BzsAutocomplete<string?>>().Instance.DisposeAsync();

        overlayDispose.VerifyInvoke(BzsAnchoredOverlaySession.DisposeMethod, 1);
        keyboardDispose.VerifyInvoke(BzsAutocompleteInterop.DisposeMethod, 1);
    }

    [Fact]
    public async Task StaticRenderingDoesNotInvokeTheProvider()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var provider = new DelegateProvider<string?>((_, _) =>
            ValueTask.FromResult<IReadOnlyList<BzsAutocompleteOption<string?>>>([new("alpha", "Alpha")]));
        var model = new AutocompleteModel { Choice = "initial" };
        var expression = (Expression<Func<string?>>)(() => model.Choice);
        await using var renderer = new HtmlRenderer(
            context.Services,
            context.Services.GetRequiredService<ILoggerFactory>());
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            [nameof(BzsAutocomplete<string?>.Value)] = model.Choice,
            [nameof(BzsAutocomplete<string?>.ValueExpression)] = expression,
            [nameof(BzsAutocomplete<string?>.Provider)] = provider,
            [nameof(BzsAutocomplete<string?>.Label)] = "Project",
        });

        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<BzsAutocomplete<string?>>(parameters);
            return output.ToHtmlString();
        });
        var document = await new HtmlParser().ParseDocumentAsync(html);

        Assert.Equal(0, provider.CallCount);
        Assert.Equal("initial", document.QuerySelector("[role='combobox']")?.GetAttribute("value"));
        Assert.Null(document.QuerySelector("[role='combobox']")?.GetAttribute("name"));
        Assert.Equal("initial", document.QuerySelector("input[type='hidden']")?.GetAttribute("value"));
        Assert.Equal("false", document.QuerySelector("[role='combobox']")?.GetAttribute("aria-expanded"));
        Assert.Equal("Project", document.QuerySelector("label")?.TextContent.Trim());
    }

    private static BunitContext CreateContext()
    {
        var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var module = context.JSInterop.SetupModule(BzsAnchoredOverlaySession.ModulePath);
        module.SetupVoid(BzsAnchoredOverlaySession.InitializeMethod, _ => true).SetVoidResult();
        module.SetupVoid(BzsAnchoredOverlaySession.SetOpenMethod, _ => true).SetVoidResult();
        module.SetupVoid(BzsAnchoredOverlaySession.DisposeMethod, _ => true).SetVoidResult();
        var keyboardModule = context.JSInterop.SetupModule(BzsAutocompleteInterop.ModulePath);
        keyboardModule.SetupVoid(BzsAutocompleteInterop.InitializeMethod, _ => true).SetVoidResult();
        keyboardModule.SetupVoid(BzsAutocompleteInterop.DisposeMethod, _ => true).SetVoidResult();
        return context;
    }

    private static IRenderedComponent<EditForm> RenderAutocomplete(
        BunitContext context,
        EditContext editContext,
        AutocompleteModel model,
        IBzsAutocompleteProvider<string?> provider,
        Action<RenderTreeBuilder>? addAttributes = null)
    {
        var expression = (Expression<Func<string?>>)(() => model.Choice);
        return context.Render<EditForm>(parameters => parameters
            .Add(component => component.EditContext, editContext)
            .Add(component => component.ChildContent, (RenderFragment<EditContext>)(_ => builder =>
            {
                builder.OpenComponent<BzsAutocomplete<string?>>(0);
                builder.AddAttribute(1, nameof(BzsAutocomplete<string?>.Value), model.Choice);
                builder.AddAttribute(
                    2,
                    nameof(BzsAutocomplete<string?>.ValueChanged),
                    EventCallback.Factory.Create<string?>(model, value => model.Choice = value));
                builder.AddAttribute(3, nameof(BzsAutocomplete<string?>.ValueExpression), expression);
                builder.AddAttribute(4, nameof(BzsAutocomplete<string?>.Provider), provider);
                builder.AddAttribute(5, nameof(BzsAutocomplete<string?>.DebounceDelay), TimeSpan.Zero);
                addAttributes?.Invoke(builder);
                builder.CloseComponent();
            })));
    }

    private sealed class DelegateProvider<TValue>(
        Func<string, CancellationToken, ValueTask<IReadOnlyList<BzsAutocompleteOption<TValue>>>> callback)
        : IBzsAutocompleteProvider<TValue>
    {
        private int _callCount;

        internal int CallCount => Volatile.Read(ref _callCount);

        public ValueTask<IReadOnlyList<BzsAutocompleteOption<TValue>>> GetSuggestionsAsync(
            string query,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _callCount);
            return callback(query, cancellationToken);
        }
    }

    private sealed class SequenceProvider<TValue>(
        params Func<string, CancellationToken, ValueTask<IReadOnlyList<BzsAutocompleteOption<TValue>>>>[] callbacks)
        : IBzsAutocompleteProvider<TValue>
    {
        private int _callCount;

        internal int CallCount => Volatile.Read(ref _callCount);

        public ValueTask<IReadOnlyList<BzsAutocompleteOption<TValue>>> GetSuggestionsAsync(
            string query,
            CancellationToken cancellationToken)
        {
            var index = Interlocked.Increment(ref _callCount) - 1;
            return callbacks[index](query, cancellationToken);
        }
    }

    private sealed class AutocompleteModel
    {
        public string? Choice { get; set; }
    }
}
