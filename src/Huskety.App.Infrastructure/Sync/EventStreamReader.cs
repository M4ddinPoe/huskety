namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// Liest Server-Sent Events zeilenweise: <c>event:</c> und <c>data:</c> bis zur Leerzeile, Kommentare (<c>:</c>) und andere
/// Felder werden uebergangen. Kommt laenger als <paramref name="idle"/> nichts an (auch kein Lebenszeichen), gilt die Verbindung
/// als abgerissen und der Abbruch kommt als <see cref="OperationCanceledException"/>.
/// </summary>
internal sealed class EventStreamReader(TextReader reader, TimeProvider time, TimeSpan idle)
{
    /// <summary>Das naechste vollstaendige Ereignis; <c>null</c>, wenn der Strom endet.</summary>
    public async Task<(string Name, string Data)?> ReadAsync(CancellationToken cancellationToken)
    {
        var name = "message";
        var data = new List<string>();
        while (await ReadLineAsync(cancellationToken) is { } line)
        {
            if (line.Length == 0)
            {
                if (data.Count > 0)
                {
                    return (name, string.Join('\n', data));
                }

                name = "message";
                continue;
            }

            var (field, value) = Split(line);
            if (field == "event")
            {
                name = value;
            }
            else if (field == "data")
            {
                data.Add(value);
            }
        }

        return null;
    }

    private async Task<string?> ReadLineAsync(CancellationToken cancellationToken)
    {
        using var quiet = new CancellationTokenSource(idle, time);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, quiet.Token);
        return await reader.ReadLineAsync(linked.Token);
    }

    private static (string Field, string Value) Split(string line)
    {
        var colon = line.IndexOf(':', StringComparison.Ordinal);
        if (colon < 0)
        {
            return (line, string.Empty);
        }

        var value = line[(colon + 1)..];
        return (line[..colon], value.StartsWith(' ') ? value[1..] : value);
    }
}
