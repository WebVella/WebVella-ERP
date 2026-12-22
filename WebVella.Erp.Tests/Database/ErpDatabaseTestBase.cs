using WebVella.Erp.Api;
using WebVella.Erp.Database;

namespace WebVella.Erp.Tests.Database;

/// <summary>
/// Base class for tests that run against a real PostgreSQL database.
///
/// Three pieces of ambient state have to be in place before a test body runs, so the
/// constructor establishes all of them:
/// <list type="number">
/// <item><description>
/// a <see cref="DbContext"/>, because the managers resolve storage through
/// <see cref="DbContext.Current"/>, which is an <c>AsyncLocal</c>;
/// </description></item>
/// <item><description>
/// a system security scope, because every metadata and record write goes through
/// <see cref="SecurityContext.HasMetaPermission"/> or the equivalent record check;
/// </description></item>
/// <item><description>
/// warm entity metadata, because the managers read entity definitions from the process wide
/// cache rather than from the database on every call.
/// </description></item>
/// </list>
///
/// xUnit 2.x has no dynamic skip, so <see cref="RequireDatabase"/> is used instead: when the
/// database is unavailable the test returns without asserting, and <see cref="ErpTestDatabase"/>
/// has already printed why.
/// </summary>
[Collection(ErpDatabaseTestCollection.Name)]
public abstract class ErpDatabaseTestBase : IDisposable
{
	private DbContext? _context;
	private IDisposable? _securityScope;

	protected ErpDatabaseTestBase(ErpTestDatabase database)
	{
		Database = database;
		if (!Database.IsAvailable)
			return;

		_context = DbContext.CreateContext(Database.ConnectionString);
		_securityScope = SecurityContext.OpenSystemScope();

		// Populate the metadata cache. Without this the first manager call of a test sees no
		// entities and reports that the entity does not exist.
		new EntityManager().ReadEntities();
	}

	protected ErpTestDatabase Database { get; }

	/// <summary>
	/// The database context for the current test.
	/// </summary>
	protected DbContext Context => _context ??= DbContext.CreateContext(Database.ConnectionString);

	/// <summary>
	/// Returns false when no database is configured, so the calling test can return without
	/// asserting. <see cref="ErpTestDatabase"/> prints the reason once when it is constructed.
	/// </summary>
	protected bool RequireDatabase() => Database.IsAvailable;

	public void Dispose()
	{
		if (_securityScope != null)
		{
			IDisposable scope = _securityScope;
			_securityScope = null;
			scope.Dispose();
		}

		if (_context == null)
			return;

		_context = null;
		DbContext.CloseContext();
	}
}