using WebVella.Erp.Api;
using WebVella.Erp.Api.Models;
using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Database;

/// <summary>
/// Record and EQL tests that run against the provisioned test database.
///
/// Every test writes through the <c>role</c> entity and removes what it created in a
/// <c>finally</c>, so the tests stay independent of each other and of the rows the installer
/// leaves behind.
/// </summary>
public class ErpRecordManagerTests : ErpDatabaseTestBase
{
	public ErpRecordManagerTests(ErpTestDatabase database) : base(database)
	{
	}

	#region <--- Create --->

	[Fact]
	public void CreateRecord_WithAnExplicitId_PersistsTheRecord()
	{
		if (!RequireDatabase()) return;

		Guid id = Guid.NewGuid();
		string name = UniqueRoleName();
		RecordManager manager = new RecordManager();

		try
		{
			QueryResponse response = manager.CreateRecord("role", NewRole(id, name, "created by a unit test"));

			Assert.True(response.Success, response.Message);
			EntityRecord created = Assert.Single(response.Object.Data);
			Assert.Equal(id, (Guid)created["id"]);
			Assert.Equal(name, (string)created["name"]);
			Assert.Equal("created by a unit test", (string)created["description"]);
			Assert.NotNull(response.Object.FieldsMeta);
			Assert.NotEmpty(response.Object.FieldsMeta);
		}
		finally
		{
			manager.DeleteRecord("role", id);
		}
	}

	[Fact]
	public void CreateRecord_WithoutAnId_IsRejected()
	{
		if (!RequireDatabase()) return;

		// The id column is not nullable and CreateRecord does not generate one, so the insert
		// is rejected by PostgreSQL rather than by the manager.
		RecordManager manager = new RecordManager();
		EntityRecord record = new EntityRecord();
		record["name"] = UniqueRoleName();

		QueryResponse response = manager.CreateRecord("role", record);

		Assert.False(response.Success);
		Assert.Contains("id", response.Message);
	}

	[Fact]
	public void CreateRecord_ForAnUnknownEntity_Fails()
	{
		if (!RequireDatabase()) return;

		RecordManager manager = new RecordManager();
		QueryResponse response = manager.CreateRecord("definitely_not_an_entity", NewRole(Guid.NewGuid(), "x", "x"));

		Assert.False(response.Success);
		Assert.NotEmpty(response.Errors);
	}

	#endregion

	#region <--- Find and count --->

	[Fact]
	public void Find_WithAnEqualityQuery_ReturnsTheMatchingRecord()
	{
		if (!RequireDatabase()) return;

		Guid id = Guid.NewGuid();
		string name = UniqueRoleName();
		RecordManager manager = new RecordManager();

		try
		{
			manager.CreateRecord("role", NewRole(id, name, "find me"));

			QueryResponse response = manager.Find(new EntityQuery("role", query: EntityQuery.QueryEQ("name", name)));

			Assert.True(response.Success, response.Message);
			EntityRecord found = Assert.Single(response.Object.Data);
			Assert.Equal(id, (Guid)found["id"]);
			Assert.Equal("find me", (string)found["description"]);
		}
		finally
		{
			manager.DeleteRecord("role", id);
		}
	}

	[Fact]
	public void Find_WithAQueryThatMatchesNothing_ReturnsNoRecords()
	{
		if (!RequireDatabase()) return;

		RecordManager manager = new RecordManager();
		QueryResponse response = manager.Find(new EntityQuery("role", query: EntityQuery.QueryEQ("name", "no_such_role")));

		Assert.True(response.Success, response.Message);
		Assert.NotNull(response.Object.Data);
		Assert.Empty(response.Object.Data);
	}

	[Fact]
	public void Find_ForAnUnknownEntity_Fails()
	{
		if (!RequireDatabase()) return;

		RecordManager manager = new RecordManager();
		QueryResponse response = manager.Find(new EntityQuery("definitely_not_an_entity"));

		Assert.False(response.Success);
		Assert.Contains("does not exist", response.Message);
	}

	[Fact]
	public void Count_ReturnsTheNumberOfRecordsInTheEntity()
	{
		if (!RequireDatabase()) return;

		Guid id = Guid.NewGuid();
		string name = UniqueRoleName();
		RecordManager manager = new RecordManager();

		try
		{
			long before = manager.Count(new EntityQuery("role")).Object;

			manager.CreateRecord("role", NewRole(id, name, "counted"));
			long after = manager.Count(new EntityQuery("role")).Object;

			Assert.Equal(before + 1, after);
		}
		finally
		{
			manager.DeleteRecord("role", id);
		}
	}

	#endregion

	#region <--- Update and delete --->

	[Fact]
	public void UpdateRecord_ChangesTheStoredValues()
	{
		if (!RequireDatabase()) return;

		Guid id = Guid.NewGuid();
		string name = UniqueRoleName();
		RecordManager manager = new RecordManager();

		try
		{
			manager.CreateRecord("role", NewRole(id, name, "before"));

			EntityRecord update = new EntityRecord();
			update["id"] = id;
			update["description"] = "after";

			QueryResponse updated = manager.UpdateRecord("role", update);
			Assert.True(updated.Success, updated.Message);

			QueryResponse response = manager.Find(new EntityQuery("role", query: EntityQuery.QueryEQ("name", name)));
			Assert.Equal("after", (string)Assert.Single(response.Object.Data)["description"]);
		}
		finally
		{
			manager.DeleteRecord("role", id);
		}
	}

	[Fact]
	public void DeleteRecord_RemovesTheRecord()
	{
		if (!RequireDatabase()) return;

		Guid id = Guid.NewGuid();
		string name = UniqueRoleName();
		RecordManager manager = new RecordManager();

		manager.CreateRecord("role", NewRole(id, name, "delete me"));

		QueryResponse deleted = manager.DeleteRecord("role", id);
		Assert.True(deleted.Success, deleted.Message);

		QueryResponse response = manager.Find(new EntityQuery("role", query: EntityQuery.QueryEQ("name", name)));
		Assert.Empty(response.Object.Data);
	}

	#endregion

	#region <--- End to end EQL --->

	[Fact]
	public void EqlCommand_WithAParameter_ReturnsTheMatchingRecord()
	{
		if (!RequireDatabase()) return;

		Guid id = Guid.NewGuid();
		string name = UniqueRoleName();
		RecordManager manager = new RecordManager();

		try
		{
			manager.CreateRecord("role", NewRole(id, name, "queried through eql"));

			EqlCommand command = new EqlCommand(
				"SELECT name FROM role WHERE name = @n",
				new List<EqlParameter> { new EqlParameter("@n", name, "text") });

			EntityRecordList records = command.Execute();

			EntityRecord record = Assert.Single(records);
			Assert.Equal(name, (string)record["name"]);
		}
		finally
		{
			manager.DeleteRecord("role", id);
		}
	}

	[Fact]
	public void EqlCommand_ReturnsTheRolesInTheInstallerCreated()
	{
		if (!RequireDatabase()) return;

		EqlCommand command = new EqlCommand("SELECT name FROM role ORDER BY name", new List<EqlParameter>());

		EntityRecordList records = command.Execute();

		Assert.Contains("administrator", records.Select(x => (string)x["name"]));
		Assert.Contains("regular", records.Select(x => (string)x["name"]));
		Assert.Contains("guest", records.Select(x => (string)x["name"]));
	}

	[Fact]
	public void EqlCommand_ForAnUnknownEntity_ThrowsEqlException()
	{
		if (!RequireDatabase()) return;

		EqlCommand command = new EqlCommand(
			"SELECT name FROM definitely_not_an_entity", new List<EqlParameter>());

		EqlException exception = Assert.Throws<EqlException>(() => command.Execute());
		Assert.NotEmpty(exception.Errors);
	}

	#endregion

	#region <--- Helpers --->

	private static string UniqueRoleName() => "unit_test_role_" + Guid.NewGuid().ToString("N");

	private static EntityRecord NewRole(Guid id, string name, string description)
	{
		EntityRecord record = new EntityRecord();
		record["id"] = id;
		record["name"] = name;
		record["description"] = description;
		return record;
	}

	#endregion
}