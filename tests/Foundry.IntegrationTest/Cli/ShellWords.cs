using System.Text;

namespace Foundry.IntegrationTest.Cli;

/// <summary>A command line written as a shell writes it, single quotes only (<c>--api 'Claims API:0.9'</c>): its words.</summary>
internal static class ShellWords
{
    public static string[] Split(string line)
    {
        var words = new List<string>();
        var word = new StringBuilder();
        var started = false;
        var quoted = false;
        foreach (var character in line)
        {
            if (character == '\'')
            {
                quoted = !quoted;
                started = true;
            }
            else if (character == ' ' && !quoted)
            {
                if (started)
                {
                    words.Add(word.ToString());
                    word.Clear();
                    started = false;
                }
            }
            else
            {
                word.Append(character);
                started = true;
            }
        }
        if (started)
        {
            words.Add(word.ToString());
        }
        return [.. words];
    }
}
