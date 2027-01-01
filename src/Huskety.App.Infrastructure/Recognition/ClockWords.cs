namespace Huskety.App.Infrastructure.Recognition;

/// <summary>Woerter rund um eine Uhrzeit, als Alternativen eines regulaeren Ausdrucks.</summary>
internal sealed record ClockWords
{
    /// <summary>Woerter vor der Uhrzeit ("kl.", "a las").</summary>
    public required string At { get; init; }

    /// <summary>Ob das Wort davor genuegt, um eine blosse Zahl als Uhrzeit zu lesen ("kl. 9", aber nicht "à 9 personnes").</summary>
    public bool AtIsEnough { get; init; } = true;

    /// <summary>Angaben nach der Uhrzeit fuer den Vormittag ("de la mañana").</summary>
    public required string Morning { get; init; }

    /// <summary>Angaben nach der Uhrzeit fuer Nachmittag und Abend ("de la tarde"); aus 5 wird 17 Uhr.</summary>
    public required string Afternoon { get; init; }

    /// <summary>Angaben nach der Uhrzeit fuer die Nacht ("de la noche"): wie Abend, aber 12 heisst Mitternacht (0 Uhr).</summary>
    public string? Night { get; init; }
}
