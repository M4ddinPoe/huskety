namespace Huskety.App.Views;

/// <summary>Berechnet die Zielposition beim Ziehen, auch wenn die ListBox nicht alle Zeilen realisiert hat.</summary>
internal static class DropIndex
{
    /// <summary>
    /// <paramref name="centers"/> enthaelt je Listeneintrag die Zeilenmitte oder <c>null</c>, wenn die Zeile
    /// (virtualisiert) nicht realisiert ist. Nicht realisierte Zeilen vor der ersten realisierten liegen oberhalb
    /// des sichtbaren Bereichs und zaehlen mit, die dahinter liegen unterhalb und zaehlen nicht.
    /// </summary>
    public static int Compute(IReadOnlyList<double?> centers, int draggedIndex, double y)
    {
        var firstRealized = FirstRealizedIndex(centers);
        var index = 0;
        for (var i = 0; i < centers.Count; i++)
        {
            if (i != draggedIndex && IsAbove(centers[i], i, firstRealized, y))
            {
                index++;
            }
        }

        return index;
    }

    private static int FirstRealizedIndex(IReadOnlyList<double?> centers)
    {
        for (var i = 0; i < centers.Count; i++)
        {
            if (centers[i] is not null)
            {
                return i;
            }
        }

        return centers.Count;
    }

    private static bool IsAbove(double? center, int i, int firstRealized, double y) =>
        center is { } c ? c < y : i < firstRealized;
}
