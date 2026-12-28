using System.Text;

namespace BetterAmongUs.Modules.Logic;

/// <summary>
/// Splits long text into messages that fit in one Among Us chat message. Plain .NET only (no game types), so it can be unit tested.
/// </summary>
internal static class ChatText
{
    /// <summary>Longest message EBAU sends in one go. The chat box allows a little more, this leaves room for safety.</summary>
    internal const int MaxMessageLength = 100;

    /// <summary>
    /// Every line of <paramref name="text"/> becomes one or more messages of at most <paramref name="maxLength"/> characters.
    /// Lines are broken between words; a single word longer than a message is cut. Empty lines are dropped. Order is kept.
    /// </summary>
    internal static List<string> Split(string? text, int maxLength = MaxMessageLength)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(text) || maxLength < 1)
            return result;

        foreach (var rawLine in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0)
                continue;

            var current = new StringBuilder();
            foreach (var part in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string word = part;
                while (word.Length > maxLength)
                {
                    if (current.Length > 0)
                    {
                        result.Add(current.ToString());
                        current.Clear();
                    }
                    result.Add(word[..maxLength]);
                    word = word[maxLength..];
                }
                if (word.Length == 0)
                    continue;

                if (current.Length == 0)
                {
                    current.Append(word);
                }
                else if (current.Length + 1 + word.Length <= maxLength)
                {
                    current.Append(' ').Append(word);
                }
                else
                {
                    result.Add(current.ToString());
                    current.Clear().Append(word);
                }
            }
            if (current.Length > 0)
                result.Add(current.ToString());
        }
        return result;
    }

    /// <summary>Removes rich text tags such as &lt;color=#fff&gt; (the game strips them from sent chat anyway).</summary>
    internal static string StripTags(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;
        return System.Text.RegularExpressions.Regex.Replace(text, "<[^<>]*>", string.Empty);
    }
}
