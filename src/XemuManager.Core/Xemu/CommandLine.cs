using System.Text;

namespace XemuManager.Core.Xemu;

public static class CommandLine
{
    /// <summary>Splits text into arguments at spaces, except inside "quotes".</summary>
    public static List<string> Split(string? text)
    {
        var arguments = new List<string>();
        var current = new StringBuilder();
        var quoted = false;

        foreach (var c in text ?? "")
        {
            if (c == '"')
                quoted = !quoted;
            else if (c == ' ' && !quoted)
                Finish();
            else
                current.Append(c);
        }

        Finish();
        return arguments;

        void Finish()
        {
            if (current.Length > 0)
                arguments.Add(current.ToString());
            current.Clear();
        }
    }
}
