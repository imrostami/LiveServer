namespace LiveServer.Infrastructure;

public sealed class ConsolePrinter
{
    private readonly bool _noColor;
    private readonly bool _quiet;

    public ConsolePrinter(bool noColor, bool quiet)
    {
        _noColor = noColor;
        _quiet = quiet;
    }

    public bool Quiet => _quiet;

    public void Write(string text, ConsoleColor? color = null)
    {
        if (_quiet)
        {
            return;
        }

        if (color.HasValue
            && !_noColor
            && !Console.IsOutputRedirected)
        {
            var previousColor = Console.ForegroundColor;
            Console.ForegroundColor = color.Value;
            Console.Write(text);
            Console.ForegroundColor = previousColor;
        }
        else
        {
            Console.Write(text);
        }
    }

    public void WriteLine(
        string text = "",
        ConsoleColor? color = null)
    {
        Write(text + Environment.NewLine, color);
    }

    public void Info(string key, string value)
    {
        WriteLine("  " + key.PadRight(10) + " " + value);
    }
}
