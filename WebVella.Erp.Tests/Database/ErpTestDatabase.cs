using Microsoft.Extensions.Configuration;
using Npgsql;
using WebVella.Erp.Api;
using WebVella.Erp.Database;

namespace WebVella.Erp.Tests.Database;

/// <summary>
/// Provisions the PostgreSQL database that the database backed tests run against.
///
/// The connection string comes from configuration, loaded in this order so that each layer
/// overrides the previous one:
/// <list type="number">
/// <item><description><c>config.json</c> - committed, never contains a credential</description></item>
/// <item><description><c>config.local.json</c> - git ignored, holds the real connection string</description></item>
/// <item><description>environment variables, so <c>Settings__ConnectionString</c> works too</description></item>
/// <item><description>the <see cref="ConnectionVariableName"/> variable, as an explicit override</description></item>
/// </list>
///
/// The fixture never creates or drops a database: it expects the caller to have created one, and
/// it only ever resets the <c>public</c> schema of the database named in the configuration.
/// Databases that look like server maintenance databases are refused outright.
///
/// When no connection string is configured or the server cannot be reached,
/// <see cref="IsAvailable"/> stays false and every test that derives from
/// <see cref="ErpDatabaseTestBase"/> returns without asserting, so the rest of the suite still
/// runs anywhere.
/// </summary>
public sealed class ErpTestDatabase
{
	public const string ConnectionVariableName = "WEBVELLA_ERP_TEST_CONNECTION";

	private const string ConnectionStringKey = "Settings:ConnectionString";

	private static readonly HashSet<string> ReservedDatabases = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
		"postgres",
		"template0",
		"template1"
	};

	public bool IsAvailable { get; private set; }

	public string ConnectionString { get; private set; } = string.Empty;

	public string SkipReason { get; private set; } = string.Empty;

	public ErpTestDatabase()
	{
		Provision();
	}

	private void Provision()
	{
		IConfiguration configuration;
		try
		{
			configuration = BuildConfiguration();
		}
		catch (Exception ex)
		{
			Skip($"could not load config.json or config.local.json ({ex.GetType().Name}: {ex.Message})");
			return;
		}

		string? configured = configuration[ConnectionStringKey];
		if (string.IsNullOrWhiteSpace(configured))
			configured = Environment.GetEnvironmentVariable(ConnectionVariableName);

		if (string.IsNullOrWhiteSpace(configured))
		{
			Skip($"no connection string in '{ConnectionStringKey}'. Create config.local.json next to config.json and set it, or export {ConnectionVariableName}.");
			return;
		}

		NpgsqlConnectionStringBuilder builder;
		try
		{
			builder = new NpgsqlConnectionStringBuilder(configured);
		}
		catch (Exception ex)
		{
			Skip($"the configured connection string is not valid for Npgsql ({ex.GetType().Name})");
			return;
		}

		if (string.IsNullOrWhiteSpace(builder.Database))
		{
			Skip($"the configured connection string has no Database");
			return;
		}

		if (ReservedDatabases.Contains(builder.Database))
		{
			Skip($"refusing to reset the maintenance database '{builder.Database}'");
			return;
		}

		// Hand the resolved connection string back to the configuration so ErpSettings reads the
		// same value the fixture is about to use, whichever layer supplied it.
		configuration = AppendOverrides(configuration, builder.ConnectionString);
		ConnectionString = builder.ConnectionString;

		try
		{
			ErpSettings.Initialize(configuration);
			ResetPublicSchema();
			InstallSystemEntities();
		}
		catch (Exception ex)
		{
			Skip($"cannot provision '{builder.Database}' ({ex.GetType().Name}: {ex.Message})");
			ConnectionString = string.Empty;
			return;
		}

		IsAvailable = true;
	}

	private static IConfiguration BuildConfiguration()
	{
		return new ConfigurationBuilder()
			.SetBasePath(AppContext.BaseDirectory)
			.AddJsonFile("config.json", optional: true, reloadOnChange: false)
			.AddJsonFile("config.local.json", optional: true, reloadOnChange: false)
			.AddEnvironmentVariables()
			.Build();
	}

	/// <summary>
	/// Two settings are not left to the configuration files, because the tests depend on them:
	/// background jobs would poll the test database for work, and development mode is what makes
	/// a failure report a stack trace instead of a generic message.
	/// </summary>
	private static IConfiguration AppendOverrides(IConfiguration configuration, string connectionString)
	{
		return new ConfigurationBuilder()
			.AddConfiguration(configuration)
			.AddInMemoryCollection(new Dictionary<string, string?> {
				[ConnectionStringKey] = connectionString,
				["Settings:EnableBackgroundJobs"] = "false",
				["Settings:DevelopmentMode"] = "true"
			})
			.Build();
	}

	/// <summary>
	/// Empties the schema so every run starts from the same state. The installer only creates
	/// tables that are missing, so without this a previous run would linger.
	/// </summary>
	private void ResetPublicSchema()
	{
		using NpgsqlConnection connection = new NpgsqlConnection(ConnectionString);
		connection.Open();
		using NpgsqlCommand command = new NpgsqlCommand(
			"DROP SCHEMA IF EXISTS public CASCADE; CREATE SCHEMA public;", connection);
		command.ExecuteNonQuery();
	}

	private void InstallSystemEntities()
	{
		DbContext.CreateContext(ConnectionString);
		try
		{
			// InitializeSystemEntities creates fields and relations, and every one of those
			// writes goes through SecurityContext.HasMetaPermission(). The installer never
			// opens a scope of its own, so without this it fails with "no permissions to
			// manipulate erp meta".
			using (SecurityContext.OpenSystemScope())
				new ErpService().InitializeSystemEntities();
		}
		finally
		{
			// CloseContext throws when the installer left a transaction open. That must not
			// replace the exception that is already unwinding, so it is reported separately.
			try
			{
				DbContext.CloseContext();
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[WebVella.Erp.Tests] could not close the provisioning context ({ex.GetType().Name}: {ex.Message}).");
			}
		}
	}

	private void Skip(string reason)
	{
		SkipReason = reason;
		Console.WriteLine();
		Console.WriteLine($"[WebVella.Erp.Tests] DATABASE TESTS DISABLED: {reason}.");
		Console.WriteLine($"[WebVella.Erp.Tests] The fixture drops the public schema of the target database on every run,");
		Console.WriteLine($"[WebVella.Erp.Tests] so point it at a dedicated test database, never at a real one.");
		Console.WriteLine();
	}
}