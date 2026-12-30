namespace Huskety.Server.Application.Scan;

/// <summary>Der Prompt fuer den Scan, als eingebettete Ressource <c>ScanPrompt.txt</c> neben dieser Klasse.</summary>
internal static class ScanPrompt
{
    private static readonly Lazy<string> _text = new(Load);

    public static string Text => _text.Value;

    private static string Load()
    {
        var type = typeof(ScanPrompt);
        using var stream = type.Assembly.GetManifestResourceStream($"{type.Namespace}.ScanPrompt.txt")
            ?? throw new InvalidOperationException("The embedded scan prompt is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
