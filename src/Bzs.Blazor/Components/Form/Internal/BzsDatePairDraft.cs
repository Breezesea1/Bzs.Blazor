using Microsoft.AspNetCore.Components.Forms;

namespace Bzs.Blazor;

internal interface IBzsDatePairDraft
{
    Task RecoverAsync();
}

internal sealed class BzsDatePairDraft<TSecond>(Func<Task> recover) : IBzsDatePairDraft
    where TSecond : struct
{
    internal EditContext Context => _context ??= new EditContext(this);
    internal DateOnly? Date { get; set; }
    internal TSecond? Second { get; set; }
    internal string? Error => Context.GetValidationMessages().FirstOrDefault();

    private EditContext? _context;

    Task IBzsDatePairDraft.RecoverAsync() => recover();
}
