namespace WebVella.Erp.Tests.Database;

/// <summary>
/// Pins every database backed test to a single <see cref="ErpTestDatabase"/> instance so the
/// database is provisioned once for the whole run instead of once per test class.
/// </summary>
[CollectionDefinition(ErpDatabaseTestCollection.Name)]
public sealed class ErpDatabaseTestCollection : ICollectionFixture<ErpTestDatabase>
{
	public const string Name = "WebVella ERP test database";
}