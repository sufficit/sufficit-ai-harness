using System.Text;

namespace Sufficit.AI.Harness;

/// <summary>
/// Removes model reasoning blocks that are accidentally emitted as ordinary
/// response text. The filter is incremental because a streamed <c>&lt;think&gt;</c>
/// tag can be split across several deltas.
/// </summary>
public sealed class ThinkBlockFilter
{
    private const string OpeningName = "<think";
    private const string ClosingName = "</think";
    private readonly StringBuilder _pendingTag = new();
    private bool _insideThink;

    /// <summary>Processes one streamed text fragment and returns safe text.</summary>
    public string Process(string? fragment)
    {
        if (string.IsNullOrEmpty(fragment)) return string.Empty;

        var visible = new StringBuilder(fragment.Length);
        foreach (var character in fragment)
        {
            if (_insideThink)
                ProcessInsideThink(character);
            else
                ProcessOutsideThink(character, visible);
        }

        return visible.ToString();
    }

    /// <summary>
    /// Flushes a partial, non-tag fragment at the end of a stream. An
    /// incomplete <c>&lt;think</c> marker is discarded rather than exposed.
    /// Anything buffered while inside a reasoning block remains hidden.
    /// </summary>
    public string Complete()
    {
        if (_insideThink)
        {
            _pendingTag.Clear();
            return string.Empty;
        }

        var pending = _pendingTag.ToString();
        _pendingTag.Clear();
        if (CouldBeThinkTagPrefix(pending)) return string.Empty;

        return pending;
    }

    /// <summary>Removes reasoning blocks from already-buffered text.</summary>
    public static string Strip(string? text)
    {
        var filter = new ThinkBlockFilter();
        return filter.Process(text) + filter.Complete();
    }

    private void ProcessOutsideThink(char character, StringBuilder visible)
    {
        if (_pendingTag.Length > 0)
        {
            _pendingTag.Append(character);
            var pending = _pendingTag.ToString();
            if (IsThinkTag(pending))
            {
                _insideThink = pending.StartsWith(OpeningName, StringComparison.OrdinalIgnoreCase)
                    && !IsSelfClosing(pending);
                _pendingTag.Clear();
            }
            else if (!CouldBeThinkTagPrefix(pending))
            {
                visible.Append(pending);
                _pendingTag.Clear();
            }

            return;
        }

        if (character == '<')
            _pendingTag.Append(character);
        else
            visible.Append(character);
    }

    private void ProcessInsideThink(char character)
    {
        if (_pendingTag.Length == 0)
        {
            if (character == '<') _pendingTag.Append(character);
            return;
        }

        _pendingTag.Append(character);
        var pending = _pendingTag.ToString();
        if (IsClosingThinkTag(pending))
        {
            _insideThink = false;
            _pendingTag.Clear();
        }
        else if (!CouldBeClosingTagPrefix(pending))
        {
            // This was just content inside the hidden block. Keep scanning
            // without retaining it, while allowing a later '<' to start the
            // closing-tag candidate.
            _pendingTag.Clear();
        }
    }

    private static bool IsThinkTag(string value) =>
        IsOpeningThinkTag(value) || IsClosingThinkTag(value);

    private static bool IsOpeningThinkTag(string value) =>
        IsCompleteTag(value, OpeningName);

    private static bool IsClosingThinkTag(string value) =>
        IsCompleteTag(value, ClosingName);

    private static bool IsCompleteTag(string value, string name)
    {
        if (!value.EndsWith('>')
            || !value.StartsWith(name, StringComparison.OrdinalIgnoreCase)
            || value.Length <= name.Length)
        {
            return false;
        }

        return IsNameBoundary(value[name.Length]);
    }

    private static bool CouldBeThinkTagPrefix(string value) =>
        CouldBeTagPrefix(value, OpeningName) || CouldBeTagPrefix(value, ClosingName);

    private static bool CouldBeClosingTagPrefix(string value) =>
        CouldBeTagPrefix(value, ClosingName);

    private static bool CouldBeTagPrefix(string value, string name)
    {
        if (value.Length <= name.Length)
            return name.StartsWith(value, StringComparison.OrdinalIgnoreCase);

        if (!value.StartsWith(name, StringComparison.OrdinalIgnoreCase))
            return false;

        return IsNameBoundary(value[name.Length]);
    }

    private static bool IsNameBoundary(char character) =>
        character == '>' || character == '/' || char.IsWhiteSpace(character);

    private static bool IsSelfClosing(string value)
    {
        var closingMarker = value.LastIndexOf('>') - 1;
        while (closingMarker >= 0 && char.IsWhiteSpace(value[closingMarker])) closingMarker--;
        return closingMarker >= 0 && value[closingMarker] == '/';
    }
}
