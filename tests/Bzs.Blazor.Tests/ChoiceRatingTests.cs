using System.ComponentModel.DataAnnotations;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class ChoiceRatingTests
{
    [Fact]
    public async Task AcceptedRatingCanBeClearedAndValidatedAgain()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var model = new RatingModel { Rating = 3 };
        var editContext = new EditContext(model);
        var requests = new List<int?>();
        var changes = new List<FieldIdentifier>();
        editContext.OnFieldChanged += (_, args) => changes.Add(args.FieldIdentifier);
        var cut = context.Render<EditForm>(parameters => parameters
            .Add(component => component.EditContext, editContext)
            .Add(component => component.ChildContent, (RenderFragment<EditContext>)(_ => builder =>
            {
                builder.OpenComponent<DataAnnotationsValidator>(0);
                builder.CloseComponent();
                builder.OpenComponent<BzsRating>(1);
                builder.AddAttribute(2, nameof(BzsRating.Id), "review-rating");
                builder.AddAttribute(3, nameof(BzsRating.Label), "Review rating");
                builder.AddAttribute(4, nameof(BzsRating.Required), true);
                builder.AddAttribute(5, nameof(BzsRating.Value), model.Rating);
                builder.AddAttribute(6, nameof(BzsRating.ValueExpression), (System.Linq.Expressions.Expression<Func<int?>>)(() => model.Rating));
                builder.AddAttribute(7, nameof(BzsRating.ValueChanged), EventCallback.Factory.Create<int?>(model, value =>
                {
                    requests.Add(value);
                    model.Rating = value;
                }));
                builder.CloseComponent();
            })));

        Assert.Equal("3", cut.Find("input:checked").GetAttribute("value"));
        cut.Find("button").Click();
        cut.Render();

        Assert.Null(Assert.Single(requests));
        Assert.Null(model.Rating);
        Assert.Equal(editContext.Field(nameof(RatingModel.Rating)), Assert.Single(changes));
        Assert.Empty(cut.FindAll("input:checked"));
        Assert.Equal("Not rated", cut.Find("[role='status']").TextContent.Trim());
        Assert.False(await cut.InvokeAsync(editContext.Validate));
        Assert.Equal("Choose a review rating.", cut.Find("[role='alert']").TextContent);

        cut.Find("input[value='4']").Change("4");
        cut.Render();

        Assert.Equal(new int?[] { null, 4 }, requests);
        Assert.Equal("4", cut.Find("input:checked").GetAttribute("value"));
        Assert.Equal("4 of 5", cut.Find("[role='status']").TextContent.Trim());
        Assert.True(await cut.InvokeAsync(editContext.Validate));
        Assert.Empty(cut.FindAll("[role='alert']"));
    }

    private sealed class RatingModel
    {
        [Required(ErrorMessage = "Choose a review rating.")]
        public int? Rating { get; set; }
    }
}
