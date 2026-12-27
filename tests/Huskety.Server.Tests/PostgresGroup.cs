namespace Huskety.Server.Tests;

/// <summary>Alle Integrationstests teilen sich einen PostgreSQL-Container.</summary>
[CollectionDefinition(Name)]
public sealed class PostgresGroup : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Integration";
}
