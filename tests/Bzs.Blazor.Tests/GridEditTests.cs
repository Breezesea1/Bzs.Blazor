using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class GridEditTests
{
    private sealed record Row(int Id, string Name, string Code);

    [Fact]
    public void CellValidationAndDeclineRetainDraftAndOnlyCallerUpdatesAcceptedItems()
    {
        using var context = CreateContext();
        var items = new[] { new Row(41, "Draft invoice", "A1"), new Row(42, "Other invoice", "A2") };
        var calls = new List<BzsDataGridEditChange<Row>>();
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, items).Add(g => g.ItemKey, row => row.Id)
            .Add(g => g.Editing, new BzsDataGridEditing<Row>
            {
                Validate = change => (string?)change.Values["name"] == ""
                    ? [new("name", "Enter a name.")] : [],
                SaveAsync = async (change, cancellationToken) =>
                {
                    await Task.Yield();
                    calls.Add(change);
                    return calls.Count == 1 ? new([new("name", "Name is already in use.")]) : new();
                },
            })
            .Add(g => g.ChildContent, Columns));

        grid.Find("button[aria-label='Edit Name, row 1']").Click();
        grid.Find("input[aria-label='Name']").Change("");
        Click(grid, "Save edit");
        Assert.Empty(calls);
        AssertFieldError(grid, "Name", "Enter a name.");

        grid.Find("input[aria-label='Name']").Change("Taken");
        Click(grid, "Save edit");
        grid.WaitForAssertion(() => AssertFieldError(grid, "Name", "Name is already in use."));
        Assert.Equal("Taken", grid.Find("input[aria-label='Name']").GetAttribute("value"));
        Assert.Equal("Draft invoice", items[0].Name);

        grid.Find("input[aria-label='Name']").Change("Approved invoice");
        Click(grid, "Save edit");
        grid.WaitForAssertion(() => Assert.Empty(grid.FindAll("input[aria-label='Name']")));
        Assert.Equal(2, calls.Count);
        Assert.All(calls, call => Assert.Equal(41, call.ItemKey));
        Assert.Equal("Approved invoice", Assert.Single(calls[1].Values).Value);
        Assert.Empty(grid.FindAll("input[aria-label='Name']"));
        Assert.Contains("Draft invoice", grid.Find("tbody").TextContent);

        grid.Render(p => p.Add(g => g.Items, new[] { items[0] with { Name = "Approved invoice" }, items[1] }));
        Assert.Contains("Approved invoice", grid.Find("tbody").TextContent);
        Assert.Contains("Other invoice", grid.Find("tbody").TextContent);
    }

    [Fact]
    public void RowValidationReportsBothFieldsAndRetriesTheCompleteChange()
    {
        using var context = CreateContext();
        var items = new[] { new Row(41, "Invoice", "A1"), new Row(42, "Credit", "C1") };
        var calls = new List<BzsDataGridEditChange<Row>>();
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, items).Add(g => g.ItemKey, row => row.Id)
            .Add(g => g.Editing, new BzsDataGridEditing<Row>
            {
                Mode = BzsDataGridEditMode.Row,
                Validate = change => ((string)change.Values["name"]!)[0] != ((string)change.Values["code"]!)[0]
                    ? [new("name", "Use the code prefix."), new("code", "Use the name prefix.")] : [],
                SaveAsync = async (change, cancellationToken) =>
                {
                    await Task.Yield();
                    calls.Add(change);
                    return calls.Count == 1 ? new([new(null, "Record is locked.")]) : new();
                },
            })
            .Add(g => g.ChildContent, Columns));

        grid.Find("button[aria-label='Edit row 1']").Click();
        grid.Find("input[aria-label='Name']").Change("Purchase");
        grid.Find("input[aria-label='Code']").Change("Q7");
        Click(grid, "Save edit");
        Assert.Empty(calls);
        AssertFieldError(grid, "Name", "Use the code prefix.");
        AssertFieldError(grid, "Code", "Use the name prefix.");

        grid.Find("input[aria-label='Code']").Change("P7");
        Click(grid, "Save edit");
        grid.WaitForAssertion(() => Assert.Contains("Record is locked.", grid.Find("[role=alert]").TextContent));
        Assert.Contains("Invoice", grid.Find("tbody").TextContent);
        Assert.Equal("Purchase", grid.Find("input[aria-label='Name']").GetAttribute("value"));
        Assert.Equal("P7", grid.Find("input[aria-label='Code']").GetAttribute("value"));
        Click(grid, "Save edit");
        grid.WaitForAssertion(() => Assert.Empty(grid.FindAll("input[aria-label='Name']")));
        Assert.Equal(2, calls.Count);
        Assert.All(calls, call =>
        {
            Assert.Equal(41, call.ItemKey);
            Assert.Equal("Purchase", call.Values["name"]);
            Assert.Equal("P7", call.Values["code"]);
        });
        Assert.Contains("Credit", grid.Find("tbody").TextContent);
        Assert.Contains("C1", grid.Find("tbody").TextContent);
    }

    [Fact]
    public void BatchReviewDiscardsOneRowAndRetriesOnlyOutstandingKeys()
    {
        using var context = CreateContext();
        var items = new[] { new Row(41, "Invoice", "I1"), new Row(42, "Credit", "C2"),
            new Row(43, "Delivery", "D3"), new Row(44, "Return", "R4") };
        var calls = new List<int[]>();
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, items).Add(g => g.ItemKey, row => row.Id)
            .Add(g => g.Editing, new BzsDataGridEditing<Row>
            {
                Mode = BzsDataGridEditMode.Batch,
                Validate = change => (string?)change.Values["name"] == "" ? [new("name", "Enter a name.")] : [],
                SaveBatchAsync = async (changes, token) =>
                {
                    await Task.Yield();
                    calls.Add(changes.Select(change => (int)change.ItemKey).ToArray());
                    return calls.Count == 1
                        ? [new(43, BzsDataGridBatchStatus.Failed, [new(null, "Temporarily unavailable.")]),
                            new(41, BzsDataGridBatchStatus.Accepted),
                            new(42, BzsDataGridBatchStatus.Conflict, [new("name", "Choose a different name.")])]
                        : changes.Select(change => new BzsDataGridBatchOutcome(change.ItemKey, BzsDataGridBatchStatus.Accepted)).ToArray();
                },
            })
            .Add(g => g.ChildContent, Columns));

        grid.Find("button[aria-label='Edit row 1']").Click();
        grid.Find("input[aria-label='Name']").Change("");
        Click(grid, "Stage edit");
        AssertFieldError(grid, "Name", "Enter a name.");
        grid.Find("input[aria-label='Name']").Change("Invoice revised");
        Click(grid, "Stage edit");
        for (var row = 2; row <= 4; row++)
        {
            grid.Find($"button[aria-label='Edit row {row}']").Click();
            grid.Find("input[aria-label='Name']").Change($"Draft {row}");
            Click(grid, "Stage edit");
        }

        Assert.Contains("Invoice revised", grid.Find("section[aria-label='Pending edits']").TextContent);
        Click(grid, "Discard edit for 44");
        Click(grid, "Save batch");
        grid.WaitForAssertion(() => Assert.Contains("Choose a different name.", grid.Find("section[aria-label='Pending edits']").TextContent));
        Assert.Equal(new[] { 41, 42, 43 }, Assert.Single(calls));
        var review = grid.Find("section[aria-label='Pending edits']");
        Assert.Contains("Accepted", review.TextContent);
        Assert.Contains("Conflict", review.TextContent);
        Assert.Contains("Failed", review.TextContent);
        Assert.Contains("Temporarily unavailable.", review.TextContent);
        Assert.DoesNotContain("Draft 4", review.TextContent);

        Click(grid, "Revise edit for 42");
        AssertFieldError(grid, "Name", "Choose a different name.");
        grid.Find("input[aria-label='Name']").Change("Credit revised");
        Click(grid, "Stage edit");
        Click(grid, "Save batch");
        grid.WaitForAssertion(() => Assert.DoesNotContain("Save batch", grid.Find("section[aria-label='Pending edits']").TextContent));
        Assert.Equal(new[] { 42, 43 }, calls[1]);
        Assert.Equal("Credit", items[1].Name);
        Assert.Equal("Delivery", items[2].Name);
    }

    [Fact]
    public void EquivalentComparerInstancePreservesActiveAndStagedEditsOnRerender()
    {
        using var context = CreateContext();
        var items = new[] { new Row(41, "Invoice", "I1"), new Row(42, "Credit", "C2") };
        IReadOnlyList<BzsDataGridEditChange<Row>>? submitted = null;
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, items).Add(g => g.ItemKey, row => row.Code)
            .Add(g => g.ItemKeyComparer, new TextKeyComparer(StringComparer.OrdinalIgnoreCase))
            .Add(g => g.Editing, new BzsDataGridEditing<Row>
            {
                Mode = BzsDataGridEditMode.Batch,
                SaveBatchAsync = (changes, _) =>
                {
                    submitted = changes;
                    return Task.FromResult<IReadOnlyList<BzsDataGridBatchOutcome>>(
                        [new("c2", BzsDataGridBatchStatus.Accepted), new("i1", BzsDataGridBatchStatus.Accepted)]);
                },
            })
            .Add(g => g.ChildContent, Columns));

        grid.Find("button[aria-label='Edit row 1']").Click();
        grid.Find("input[aria-label='Name']").Change("Invoice revised");
        Click(grid, "Stage edit");
        grid.Find("button[aria-label='Edit row 2']").Click();
        grid.Find("input[aria-label='Name']").Change("Credit revised");

        grid.Render(p => p.Add(g => g.ItemKeyComparer, new TextKeyComparer(StringComparer.OrdinalIgnoreCase)));

        Assert.Equal("Credit revised", grid.Find("input[aria-label='Name']").GetAttribute("value"));
        Assert.Contains("Invoice revised", grid.Find("section[aria-label='Pending edits']").TextContent);
        Click(grid, "Stage edit");
        Click(grid, "Save batch");
        Assert.Collection(Assert.IsAssignableFrom<IReadOnlyList<BzsDataGridEditChange<Row>>>(submitted),
            change =>
            {
                Assert.Equal("I1", change.ItemKey);
                Assert.Equal("Invoice revised", change.Values["name"]);
            },
            change =>
            {
                Assert.Equal("C2", change.ItemKey);
                Assert.Equal("Credit revised", change.Values["name"]);
            });
        Assert.DoesNotContain("Save batch", grid.Find("section[aria-label='Pending edits']").TextContent);
    }

    [Fact]
    public void ComparerThatMergesOffPageDraftKeysClearsTheAmbiguousBatch()
    {
        using var context = CreateContext();
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, new[] { new Row(41, "Invoice", "A1") })
            .Add(g => g.ItemKey, row => row.Code)
            .Add(g => g.ItemKeyComparer, new TextKeyComparer(StringComparer.Ordinal))
            .Add(g => g.Editing, new BzsDataGridEditing<Row>
            {
                Mode = BzsDataGridEditMode.Batch,
                SaveBatchAsync = (_, _) => throw new InvalidOperationException("Ambiguous drafts cannot be submitted."),
            })
            .Add(g => g.ChildContent, Columns));

        grid.Find("button[aria-label='Edit row 1']").Click();
        grid.Find("input[aria-label='Name']").Change("Invoice revised");
        Click(grid, "Stage edit");
        grid.Render(p => p.Add(g => g.Items, new[] { new Row(42, "Credit", "a1") }));
        grid.Find("button[aria-label='Edit row 1']").Click();
        grid.Find("input[aria-label='Name']").Change("Credit revised");
        Click(grid, "Stage edit");
        Assert.Contains("Invoice revised", grid.Find("section[aria-label='Pending edits']").TextContent);
        Assert.Contains("Credit revised", grid.Find("section[aria-label='Pending edits']").TextContent);

        grid.Render(p => p.Add(g => g.Items, new[] { new Row(43, "Return", "R3") })
            .Add(g => g.ItemKeyComparer, new TextKeyComparer(StringComparer.OrdinalIgnoreCase)));

        Assert.Contains("No pending edits", grid.Find("section[aria-label='Pending edits']").TextContent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NewKeyAfterComparerChangeCannotReuseOrAcceptAnotherRowsDraft(bool keyInReceipt)
    {
        using var context = CreateContext();
        var submissions = 0;
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, new[] { new Row(41, "Invoice", "A1") })
            .Add(g => g.ItemKey, row => row.Code)
            .Add(g => g.ItemKeyComparer, new TextKeyComparer(StringComparer.Ordinal))
            .Add(g => g.Editing, new BzsDataGridEditing<Row>
            {
                Mode = BzsDataGridEditMode.Batch,
                SaveBatchAsync = (_, _) =>
                {
                    submissions++;
                    return Task.FromResult<IReadOnlyList<BzsDataGridBatchOutcome>>(
                        [new("a1", BzsDataGridBatchStatus.Accepted)]);
                },
            })
            .Add(g => g.ChildContent, Columns));

        grid.Find("button[aria-label='Edit row 1']").Click();
        grid.Find("input[aria-label='Name']").Change("Invoice revised");
        Click(grid, "Stage edit");
        grid.Render(p => p.Add(g => g.ItemKeyComparer, new TextKeyComparer(StringComparer.OrdinalIgnoreCase)));
        Assert.Contains("Invoice revised", grid.Find("section[aria-label='Pending edits']").TextContent);

        if (keyInReceipt)
        {
            Click(grid, "Save batch");
            Assert.Equal(1, submissions);
            Assert.Contains("Invoice revised", grid.Find("section[aria-label='Pending edits']").TextContent);
            return;
        }

        grid.Render(p => p.Add(g => g.Items, new[] { new Row(42, "Credit", "a1") }));
        var review = grid.Find("section[aria-label='Pending edits']");
        Assert.DoesNotContain("Save batch", review.TextContent);
        Assert.Contains("No pending edits", review.TextContent);
        Assert.Equal(0, submissions);
        grid.Find("button[aria-label='Edit row 1']").Click();

        Assert.Equal("Credit", grid.Find("input[aria-label='Name']").GetAttribute("value"));
        Assert.Contains("No pending edits", grid.Find("section[aria-label='Pending edits']").TextContent);
    }

    [Fact]
    public async Task SupersededRangeCannotClearAnEditOnTheRefreshedPage()
    {
        using var context = CreateContext();
        var provider = new PendingRangeProvider();
        var staleRows = provider.Rows;
        var selections = new List<BzsGridSelection<Row>>();
        var failures = new List<Exception>();
        BzsDataGridEditChange<Row>? saved = null;
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Provider, provider)
            .Add(g => g.Query, new BzsGridQuery(1, 3))
            .Add(g => g.ItemKey, row => row.Code)
            .Add(g => g.RowAccessibleName, row => row.Name)
            .Add(g => g.ItemKeyComparer, new TextKeyComparer(StringComparer.Ordinal))
            .Add(g => g.Selection, new BzsGridSelection<Row>(BzsDataGridSelectionMode.Multiple, []))
            .Add(g => g.SelectionChanged, selections.Add)
            .Add(g => g.RangeSelection, true)
            .Add(g => g.RangeSelectionFailed, failures.Add)
            .Add(g => g.Editing, new BzsDataGridEditing<Row>
            {
                Mode = BzsDataGridEditMode.Batch,
                SaveBatchAsync = (changes, _) =>
                {
                    saved = Assert.Single(changes);
                    return Task.FromResult<IReadOnlyList<BzsDataGridBatchOutcome>>(
                        [new("A1", BzsDataGridBatchStatus.Accepted)]);
                },
            })
            .Add(g => g.ChildContent, Columns));
        const string checkboxes = "tbody input[type='checkbox']";
        grid.WaitForAssertion(() => Assert.Equal(3, grid.FindAll(checkboxes).Count));
        await grid.FindAll(checkboxes)[0].ClickAsync(new MouseEventArgs());
        grid.Render(p => p.Add(g => g.Selection, Assert.Single(selections)));
        selections.Clear();
        var oldRange = grid.FindAll(checkboxes)[2].ClickAsync(new MouseEventArgs { ShiftKey = true });
        grid.WaitForAssertion(() => Assert.Contains("Selecting rows", grid.Markup));

        provider.Rows = [staleRows[0], new(4, "Invoice", "A1"), staleRows[2]];
        await grid.Instance.RefreshAsync();
        grid.WaitForAssertion(() => Assert.Contains("Invoice", grid.Markup));
        grid.Find("button[aria-label='Edit row 2']").Click();
        grid.Find("input[aria-label='Name']").Change("Invoice revised");
        Click(grid, "Stage edit");
        grid.Render(p => p.Add(g => g.ItemKeyComparer, new TextKeyComparer(StringComparer.OrdinalIgnoreCase)));

        provider.Pending.SetResult(staleRows);
        await oldRange;
        Assert.Empty(selections);
        Assert.Empty(failures);
        Assert.Contains("Invoice revised", grid.Find("section[aria-label='Pending edits']").TextContent);
        Click(grid, "Save batch");
        Assert.NotNull(saved);
        Assert.Equal("A1", saved.ItemKey);
        Assert.Equal("Invoice revised", saved.Values["name"]);
    }

    [Fact]
    public async Task CancellingAnInFlightSaveDiscardsItsLateResultAndAFailedSaveCanRetry()
    {
        using var context = CreateContext();
        var pending = new TaskCompletionSource<BzsDataGridEditResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstToken = CancellationToken.None;
        var calls = 0;
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, new[] { new Row(41, "Invoice", "I1"), new Row(42, "Credit", "C2") })
            .Add(g => g.ItemKey, row => row.Id)
            .Add(g => g.Editing, new BzsDataGridEditing<Row>
            {
                SaveAsync = (_, token) => ++calls switch
                {
                    1 => CaptureFirstCall(token),
                    2 => Task.FromException<BzsDataGridEditResult>(new InvalidOperationException("Persistence failed.")),
                    _ => Task.FromResult(new BzsDataGridEditResult()),
                },
            })
            .Add(g => g.ChildContent, Columns));

        grid.Find("button[aria-label='Edit Name, row 1']").Click();
        grid.Find("input[aria-label='Name']").Change("Cancelled");
        var saving = grid.FindAll("button").Single(button => button.TextContent.Trim() == "Save edit").ClickAsync(new MouseEventArgs());
        grid.WaitForAssertion(() => Assert.Contains("Saving edit", grid.Find("[role=status]").TextContent));
        Click(grid, "Cancel edit");
        Assert.True(firstToken.IsCancellationRequested);
        Assert.Contains("Invoice", grid.Find("tbody").TextContent);
        grid.Find("button[aria-label='Edit Name, row 2']").Click();
        grid.Find("input[aria-label='Name']").Change("Credit revised");
        pending.SetResult(new([new("name", "Stale error")]));
        await saving;
        Assert.DoesNotContain("Stale error", grid.Markup);

        Click(grid, "Save edit");
        Assert.Contains("Could not save this edit. Try again.", grid.Find("[role=alert]").TextContent);
        Assert.Equal("Credit revised", grid.Find("input[aria-label='Name']").GetAttribute("value"));
        Click(grid, "Save edit");
        Assert.Empty(grid.FindAll("input[aria-label='Name']"));
        Assert.Equal(3, calls);

        Task<BzsDataGridEditResult> CaptureFirstCall(CancellationToken token)
        {
            firstToken = token;
            return pending.Task;
        }
    }

    private static BunitContext CreateContext()
    {
        var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        return context;
    }

    private sealed class PendingRangeProvider : IBzsDataGridProvider<Row>, IBzsDataGridRangeProvider<Row>
    {
        public Row[] Rows { get; set; } = [new(1, "Start", "X"), new(2, "Credit", "a1"), new(3, "End", "Y")];
        public TaskCompletionSource<IReadOnlyList<Row>> Pending { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ValueTask<BzsDataGridResult<Row>> GetItemsAsync(BzsDataGridRequest request, CancellationToken cancellationToken)
            => ValueTask.FromResult(new BzsDataGridResult<Row>(Rows, Rows.Length));

        public ValueTask<IReadOnlyList<Row>> GetRangeAsync(BzsDataGridRangeRequest request, CancellationToken cancellationToken)
            => new(Pending.Task);
    }

    private sealed class TextKeyComparer(StringComparer comparer) : EqualityComparer<object?>
    {
        public override bool Equals(object? left, object? right) => comparer.Equals((string?)left, (string?)right);
        public override int GetHashCode(object? key) => key is string text ? comparer.GetHashCode(text) : 0;
    }

    private static void Click(IRenderedComponent<BzsDataGrid<Row>> grid, string text) =>
        grid.FindAll("button").Single(button => button.TextContent.Trim() == text).Click();

    private static void AssertFieldError(IRenderedComponent<BzsDataGrid<Row>> grid, string name, string message)
    {
        var field = grid.Find($"input[aria-label='{name}']");
        Assert.Equal("true", field.GetAttribute("aria-invalid"));
        Assert.Equal(message, grid.Find($"#{field.GetAttribute("aria-describedby")}").TextContent.Trim());
    }

    private static RenderFragment Columns => builder =>
    {
        builder.OpenComponent<BzsDataGridColumn<Row>>(0);
        builder.AddComponentParameter(1, "Key", "name");
        builder.AddComponentParameter(2, "Title", "Name");
        builder.AddComponentParameter(3, "ValueSelector", (Func<Row, object?>)(row => row.Name));
        builder.AddComponentParameter(4, "EditorTemplate", Editor("Name"));
        builder.CloseComponent();
        builder.OpenComponent<BzsDataGridColumn<Row>>(5);
        builder.AddComponentParameter(6, "Key", "code");
        builder.AddComponentParameter(7, "Title", "Code");
        builder.AddComponentParameter(8, "ValueSelector", (Func<Row, object?>)(row => row.Code));
        builder.AddComponentParameter(9, "EditorTemplate", Editor("Code"));
        builder.CloseComponent();
    };

    private static RenderFragment<BzsDataGridEditorContext<Row>> Editor(string label) => context => builder =>
    {
        builder.OpenElement(0, "input");
        builder.AddAttribute(1, "id", context.InputId);
        builder.AddAttribute(2, "aria-label", label);
        builder.AddAttribute(3, "value", context.Value);
        builder.AddAttribute(4, "aria-invalid", context.ErrorId is null ? null : "true");
        builder.AddAttribute(5, "aria-describedby", context.ErrorId);
        builder.AddAttribute(6, "disabled", context.Busy);
        builder.AddAttribute(7, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(context,
            args => context.ValueChanged.InvokeAsync(args.Value)));
        builder.CloseElement();
    };
}
