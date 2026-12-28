using System.Globalization;
using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Persistence;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>Liest die vom Server abgeholte Zahl der Notizfassungen (siehe <see cref="NoteVersionCountScript"/>).</summary>
internal sealed class SqliteNoteVersionCounts(ISqliteConnectionFactory connections) : INoteVersionCounts
{
    public async Task<int> GetAsync(Guid taskId, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Count FROM note_version_counts WHERE TaskId = @Id";
        command.Parameters.AddWithValue("@Id", taskId.ToString("D"));
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is null or DBNull ? 0 : (int)Math.Min(Convert.ToInt64(value, CultureInfo.InvariantCulture), int.MaxValue);
    }
}
