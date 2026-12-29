using System.Globalization;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor;

internal sealed class BzsOptionTypeahead
{
    private long _timestamp;
    private string _prefix = string.Empty;

    internal static bool IsPrintable(KeyboardEventArgs args) =>
        !args.CtrlKey && !args.AltKey && !args.MetaKey && !args.IsComposing
        && args.Key is { Length: 1 } && !char.IsWhiteSpace(args.Key[0]) && !char.IsControl(args.Key[0]);

    internal void Reset() => _prefix = string.Empty;

    internal void MoveToMatch<TValue>(BzsOptionListState<BzsSelectOption<TValue>> list, string key)
    {
        var now = Environment.TickCount64;
        if (now - _timestamp > 700)
        {
            Reset();
        }

        _timestamp = now;
        var compare = CultureInfo.CurrentCulture.CompareInfo;
        const CompareOptions comparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        var cycle = _prefix.Length == 0 || compare.Compare(_prefix, key, comparison) == 0;
        _prefix = cycle ? key : _prefix + key;
        var start = Math.Max(0, list.ActiveIndex + (cycle ? 1 : 0));
        for (var offset = 0; offset < list.Options.Count; offset++)
        {
            var index = (start + offset) % list.Options.Count;
            var option = list.Options[index];
            if (!option.Disabled && compare.IsPrefix(option.Label, _prefix, comparison))
            {
                list.Activate(index);
                return;
            }
        }
    }
}
