using System.Text.Json.Serialization;

namespace Bzs.Blazor;

/// <summary>Combines the conditions in a Grid Query filter group.</summary>
public enum BzsGridFilterJoin
{
    /// <summary>Every condition must match.</summary>
    All,

    /// <summary>At least one condition must match.</summary>
    Any,
}

/// <summary>A typed condition or a nested group of conditions.</summary>
[JsonDerivedType(typeof(BzsDataGridTextFilter), "text")]
[JsonDerivedType(typeof(BzsDataGridNumberFilter), "number")]
[JsonDerivedType(typeof(BzsDataGridDateFilter), "date")]
[JsonDerivedType(typeof(BzsDataGridBooleanFilter), "boolean")]
[JsonDerivedType(typeof(BzsDataGridChoiceFilter), "choice")]
[JsonDerivedType(typeof(BzsGridFilterGroup), "group")]
public abstract class BzsGridFilterExpression
{
    private protected BzsGridFilterExpression()
    {
    }

    internal abstract bool Evaluate(Func<string, object?> valueForColumn);
}

/// <summary>A non-empty group of typed filters and nested groups.</summary>
public sealed class BzsGridFilterGroup : BzsGridFilterExpression
{
    /// <summary>Creates a group and snapshots its conditions.</summary>
    public BzsGridFilterGroup(BzsGridFilterJoin join, IReadOnlyList<BzsGridFilterExpression> conditions)
    {
        if (!Enum.IsDefined(join))
        {
            throw new ArgumentOutOfRangeException(nameof(join));
        }
        ArgumentNullException.ThrowIfNull(conditions);
        var snapshot = conditions.ToArray();
        if (snapshot.Length == 0 || snapshot.Any(static condition => condition is null))
        {
            throw new ArgumentException("A filter group needs one or more non-null conditions.", nameof(conditions));
        }

        Join = join;
        Conditions = Array.AsReadOnly(snapshot);
    }

    /// <summary>Gets how conditions are combined.</summary>
    public BzsGridFilterJoin Join { get; }

    /// <summary>Gets the conditions in application-supplied order.</summary>
    public IReadOnlyList<BzsGridFilterExpression> Conditions { get; }

    /// <summary>Evaluates the group using the same typed conditions as an in-memory DataGrid.</summary>
    public bool Matches(Func<string, object?> valueForColumn)
    {
        ArgumentNullException.ThrowIfNull(valueForColumn);
        return Evaluate(valueForColumn);
    }

    internal override bool Evaluate(Func<string, object?> valueForColumn)
    {
        var requireAll = Join == BzsGridFilterJoin.All;
        foreach (var condition in Conditions)
        {
            if (condition.Evaluate(valueForColumn) != requireAll)
            {
                return !requireAll;
            }
        }
        return requireAll;
    }

    internal IEnumerable<BzsDataGridFilter> GetFilters() => Conditions.SelectMany(static condition =>
        condition is BzsGridFilterGroup group ? group.GetFilters() : [(BzsDataGridFilter)condition]);
}
