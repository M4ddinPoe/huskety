using FsCheck;
using FsCheck.Fluent;
using Huskety.Domain.Sync;

namespace Huskety.Domain.Tests;

/// <summary>
/// Eigenschaftstests: drei Geraete mit verstellten Uhren aendern dieselben Felder, die Aenderungen kommen in
/// beliebiger Reihenfolge, mehrfach (Verbindungsabbruch, Wiederholung) oder gar nicht sofort an. Am Ende gleicht
/// sich alles zu demselben Stand wie der Server.
/// </summary>
public sealed class SyncConvergenceTests
{
    private static readonly DateTimeOffset _start = new(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);
    private static readonly string[] _devices = ["0192-a", "0192-b", "0192-c"];
    private static readonly TimeSpan[] _skew = [TimeSpan.Zero, TimeSpan.FromHours(-3), TimeSpan.FromDays(2)];

    private sealed record Edit(string Field, int Device, DateTimeOffset At, int Value);

    private sealed class Replica
    {
        public Dictionary<string, Versioned<int>> Fields { get; } = [];

        public void Apply(Edit edit)
        {
            var current = Fields.GetValueOrDefault(edit.Field, new Versioned<int>(0, DateTimeOffset.MinValue, string.Empty));
            Fields[edit.Field] = current.Merge(edit.Value, edit.At, _devices[edit.Device]);
        }
    }

    private static Gen<Edit> EditGen() =>
        from field in Gen.Elements("title", "dueDate", "deleted")
        from device in Gen.Choose(0, 2)
        from minute in Gen.Choose(0, 40)
        from value in Gen.Choose(1, 5)
        select new Edit(field, device, _start.AddMinutes(minute) + _skew[device], value);

    /// <summary>Ein Geraet schreibt dasselbe Feld nie zweimal im selben Augenblick.</summary>
    private static List<Edit> Unique(IEnumerable<Edit> edits) =>
        edits.GroupBy(edit => (edit.Field, edit.Device, edit.At)).Select(group => group.First()).ToList();

    private static Replica Receive(IReadOnlyList<Edit> edits, int seed)
    {
        var random = new Random(seed);
        var replica = new Replica();
        var delivered = edits.Concat(edits.Where(_ => random.Next(3) == 0)).OrderBy(_ => random.Next()).ToList();
        delivered.ForEach(replica.Apply);
        return replica;
    }

    [Fact]
    public void Merge_ZufaelligeAenderungenAufDreiGeraeten_EndenImSelbenStand()
    {
        var property = Prop.ForAll<List<Edit>, int>(
            Gen.ListOf(EditGen()).ToArbitrary(),
            Gen.Choose(0, 100_000).ToArbitrary(),
            new Action<List<Edit>, int>((generated, seed) => AssertConverges(Unique(generated), seed)));

        Check.One(Config.QuickThrowOnFailure.WithMaxTest(500), property);
    }

    private static void AssertConverges(List<Edit> edits, int seed)
    {
        var replicas = new[] { Receive(edits, seed), Receive(edits, seed + 1), Receive(edits, seed + 2) };
        var expected = edits.GroupBy(edit => edit.Field).ToDictionary(
            group => group.Key,
            group => group.OrderBy(edit => edit.At).ThenBy(edit => _devices[edit.Device], StringComparer.Ordinal).Last());
        Assert.All(replicas, replica =>
        {
            Assert.Equal(expected.Count, replica.Fields.Count);
            Assert.All(expected, pair => Assert.Equal((pair.Value.Value, pair.Value.At), (replica.Fields[pair.Key].Value, replica.Fields[pair.Key].ChangedAt)));
        });
    }

    [Fact]
    public void Merge_TitelUndDatumVonZweiGeraeten_BleibenBeideErhalten()
    {
        var phone = new Edit("title", 0, _start.AddMinutes(1), 1);
        var laptop = new Edit("dueDate", 1, _start.AddMinutes(2), 2);
        var replica = new Replica();

        new[] { laptop, phone }.ToList().ForEach(replica.Apply);

        Assert.Equal(1, replica.Fields["title"].Value);
        Assert.Equal(2, replica.Fields["dueDate"].Value);
    }
}
