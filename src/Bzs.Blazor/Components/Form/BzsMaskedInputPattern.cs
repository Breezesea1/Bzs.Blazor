using System.Text;

namespace Bzs.Blazor;

internal sealed class BzsMaskedInputPattern
{
    private readonly string[] _slots;
    private readonly bool _hasMixedSlots;

    internal BzsMaskedInputPattern(string mask)
    {
        ArgumentException.ThrowIfNullOrEmpty(mask);
        var tokens = new List<string>();
        for (var index = 0; index < mask.Length; index++)
        {
            var character = mask[index];
            if (character == '\\')
            {
                if (++index == mask.Length)
                {
                    throw new ArgumentException("A mask cannot end with an escape character.", nameof(mask));
                }

                tokens.Add($"={mask[index]}");
            }
            else
            {
                tokens.Add(character is '0' or 'A' or '*' ? character.ToString() : $"={character}");
            }
        }

        Tokens = tokens.ToArray();
        _slots = Tokens.Where(token => token[0] != '=').ToArray();
        if (_slots.Length == 0)
        {
            throw new ArgumentException("A mask must contain at least one input slot.", nameof(mask));
        }

        _hasMixedSlots = _slots.Any(slot => slot != _slots[0]);
    }

    internal string[] Tokens { get; }
    internal bool IsNumeric => _slots.All(slot => slot == "0");

    internal bool IsComplete(string raw) => raw.Length == _slots.Length
        && !raw.Where((character, index) => !Accepts(_slots[index], character)).Any();

    internal string Read(string visible)
    {
        var raw = new StringBuilder(_slots.Length);
        var offset = 0;
        foreach (var token in Tokens)
        {
            if (token[0] == '=')
            {
                if (offset < visible.Length && visible[offset] == token[1])
                {
                    offset++;
                }

                continue;
            }

            while (offset < visible.Length)
            {
                var character = visible[offset++];
                if (Accepts(token, character))
                {
                    raw.Append(character);
                    break;
                }
            }
        }

        var compact = raw.ToString();
        if (!_hasMixedSlots || visible.Length > Tokens.Length || Format(compact) == visible)
        {
            return compact;
        }

        // A formatted draft can have empty slots before occupied slots of another type.
        // Match the whole draft so escaped literals are kept out of the bound value.
        var matches = new bool[Tokens.Length + 1, visible.Length + 1];
        for (var index = Tokens.Length; index >= 0; index--)
        {
            matches[index, visible.Length] = true;
            if (index == Tokens.Length)
            {
                continue;
            }

            var token = Tokens[index];
            for (var position = visible.Length - 1; position >= 0; position--)
            {
                matches[index, position] = token[0] == '='
                    ? token[1] == visible[position] && matches[index + 1, position + 1]
                    : matches[index + 1, position]
                        || (Accepts(token, visible[position]) && matches[index + 1, position + 1]);
            }
        }

        if (!matches[0, 0])
        {
            return compact;
        }

        raw.Clear();
        offset = 0;
        for (var index = 0; index < Tokens.Length && offset < visible.Length; index++)
        {
            var token = Tokens[index];
            if (token[0] == '=')
            {
                offset++;
            }
            else if (Accepts(token, visible[offset]) && matches[index + 1, offset + 1])
            {
                raw.Append(visible[offset++]);
            }
        }

        var draft = raw.ToString();
        return Format(draft) == visible ? draft : compact;
    }

    internal string Format(string raw)
    {
        var visible = new StringBuilder(Tokens.Length);
        var offset = 0;
        var occupiedEnd = 0;
        foreach (var token in Tokens)
        {
            if (offset == raw.Length && offset < _slots.Length)
            {
                break;
            }

            if (token[0] == '=')
            {
                visible.Append(token[1]);
            }
            else if (offset < raw.Length && Accepts(token, raw[offset]))
            {
                visible.Append(raw[offset++]);
                occupiedEnd = visible.Length;
            }
        }

        if (offset < _slots.Length)
        {
            visible.Length = occupiedEnd;
        }

        return visible.ToString();
    }

    private static bool Accepts(string token, char character) => token[0] switch
    {
        '0' => char.IsAsciiDigit(character),
        'A' => char.IsAsciiLetter(character),
        _ => char.IsAsciiLetterOrDigit(character),
    };
}
