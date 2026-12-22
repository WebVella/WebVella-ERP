using Npgsql;
using WebVella.Erp.Api;
using WebVella.Erp.Api.Models;
using WebVella.Erp.Database;
using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Database;

/// <summary>
/// Structural tests over a database provisioned by <see cref="ErpTestDatabase"/>. They cover
/// what the installer is supposed to leave behind and one end to end EQL query, so that a
/// regression in the bootstrap path is caught before the richer record and relation tests are
/// built on top of it.
/// </summary>
public class ErpDatabaseSmokeTests : ErpDatabaseTestBase
{
	public ErpDatabaseSmokeTests(ErpTestDatabase database) : base(database)
	{
	}

	#region <--- Provisioning --->

	[Fact]
	public void InitializeSystemEntities_CreatesTheMetadataTables()
	{
		if (!RequireDatabase()) return;

		List<string> tables = ReadPublicTableNames();

		Assert.Contains("entities", tables);
		Assert.Contains("entity_relations", tables);
		Assert.Contains("system_settings", tables);
	}

	[Fact]
	public void InitializeSystemEntities_CreatesTheSystemRecordTables()
	{
		if (!RequireDatabase()) return;

		List<string> tables = ReadPublicTableNames();

		Assert.Contains("rec_user", tables);
		Assert.Contains("rec_role", tables);
		Assert.Contains("rec_user_file", tables);
	}

	[Fact]
	public void InitializeSystemEntities_CreatesTheTextToUuidCast()
	{
		if (!RequireDatabase()) return;

		string? target = ReadScalarText("""
			SELECT t.typname
			FROM pg_cast c
				INNER JOIN pg_type s ON s.oid = c.castsource
				INNER JOIN pg_type t ON t.oid = c.casttarget
			WHERE s.typname = 'text' AND t.typname = 'uuid';
			""");

		Assert.Equal("uuid", target);
	}

	#endregion

	#region <--- Entity metadata --->

	[Fact]
	public void ReadEntities_ReturnsTheSystemEntities()
	{
		if (!RequireDatabase()) return;

		EntityListResponse response = new EntityManager().ReadEntities();

		Assert.True(response.Success, response.Message);
		Assert.NotNull(response.Object);
		List<string> names = response.Object.Select(x => x.Name).ToList();
		Assert.Contains("user", names);
		Assert.Contains("role", names);
		Assert.Contains("user_file", names);
	}

	[Fact]
	public void ReadEntities_MarksTheSystemEntitiesAsSystem()
	{
		if (!RequireDatabase()) return;

		EntityListResponse response = new EntityManager().ReadEntities();

		Entity user = response.Object.Single(x => x.Name == "user");
		Assert.True(user.System);
	}

	[Fact]
	public void ReadEntity_ByName_ReturnsTheUserEntity()
	{
		if (!RequireDatabase()) return;

		EntityResponse response = new EntityManager().ReadEntity("user");

		Assert.True(response.Success, response.Message);
		Assert.NotNull(response.Object);
		Assert.Equal("user", response.Object.Name);
	}

	[Fact]
	public void ReadEntity_ByUnknownName_ReturnsNoEntity()
	{
		if (!RequireDatabase()) return;

		EntityResponse response = new EntityManager().ReadEntity("definitely_not_an_entity");

		Assert.True(response.Success);
		Assert.Null(response.Object);
	}

	[Fact]
	public void ReadEntity_IncludesTheFieldsOfTheUserEntity()
	{
		if (!RequireDatabase()) return;

		EntityResponse response = new EntityManager().ReadEntity("user");

		Assert.NotNull(response.Object);
		Assert.NotNull(response.Object.Fields);
		Assert.NotEmpty(response.Object.Fields);
		Assert.Contains("username", response.Object.Fields.Select(x => x.Name));
	}

	#endregion

	#region <--- Relations --->

	[Fact]
	public void ReadRelations_ReturnsTheUserRoleRelation()
	{
		if (!RequireDatabase()) return;

		EntityRelationListResponse response = new EntityRelationManager().Read();

		Assert.True(response.Success, response.Message);
		Assert.NotNull(response.Object);
		Assert.NotEmpty(response.Object);
	}

	#endregion

	#region <--- End to end EQL --->

	[Fact]
	public void EqlCommand_Execute_ReturnsTheSystemRoles()
	{
		if (!RequireDatabase()) return;

		EqlCommand command = new EqlCommand("SELECT name FROM role", new List<EqlParameter>());

		EntityRecordList records;
		using (SecurityContext.OpenSystemScope())
			records = command.Execute();

		Assert.NotNull(records);
		Assert.NotEmpty(records);
		Assert.Contains("administrator", records.Select(x => (string)x["name"]));
	}

	#endregion

	#region <--- Helpers --->

	private List<string> ReadPublicTableNames()
	{
		List<string> names = new List<string>();
		using DbConnection connection = Context.CreateConnection();
		using NpgsqlCommand command = connection.CreateCommand(
			"SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' ORDER BY table_name;");
		using NpgsqlDataReader reader = command.ExecuteReader();
		while (reader.Read())
			names.Add(reader.GetString(0));
		return names;
	}

	private string? ReadScalarText(string sql)
	{
		using DbConnection connection = Context.CreateConnection();
		using NpgsqlCommand command = connection.CreateCommand(sql);
		object? value = command.ExecuteScalar();
		return value == null || value == DBNull.Value ? null : value.ToString();
	}

	#endregion
}