using System.Data;
using WebVella.Erp.Api.Models;
using WebVella.Erp.Utilities;

namespace WebVella.Erp.Tests.Utilities;

public class DatasetExtensionsTests
{
	#region <--- AsRecordList --->

	[Fact]
	public void AsRecordList_EmptyTable_ReturnsEmptyList()
	{
		DataTable table = CreateTable();

		List<EntityRecord> result = table.AsRecordList();

		Assert.Empty(result);
	}

	[Fact]
	public void AsRecordList_TableWithRows_ReturnsOneRecordPerRow()
	{
		DataTable table = CreateTable();
		AddRow(table, Guid.NewGuid(), "first");
		AddRow(table, Guid.NewGuid(), "second");

		List<EntityRecord> result = table.AsRecordList();

		Assert.Equal(2, result.Count);
	}

	[Fact]
	public void AsRecordList_MapsEveryColumnToRecordField()
	{
		DataTable table = CreateTable();
		Guid id = Guid.NewGuid();
		AddRow(table, id, "name value", 42);

		EntityRecord record = table.AsRecordList().Single();

		Assert.Equal(id, record["id"]);
		Assert.Equal("name value", record["name"]);
		Assert.Equal(42, record["amount"]);
	}

	[Fact]
	public void AsRecordList_NullableColumnWithValueDbNull_StoresDbNullValue()
	{
		DataTable table = CreateTable();
		DataRow row = table.NewRow();
		row["id"] = Guid.NewGuid();
		row["name"] = DBNull.Value;
		row["amount"] = DBNull.Value;
		table.Rows.Add(row);

		EntityRecord record = table.AsRecordList().Single();

		Assert.Null(record["name"] as string);
		Assert.Equal(DBNull.Value, record["amount"]);
	}

	[Theory]
	[InlineData(DateTimeKind.Utc)]
	[InlineData(DateTimeKind.Unspecified)]
	public void AsRecordList_DateTimeColumn_StoresValueWithUtcKind(DateTimeKind sourceKind)
	{
		DataTable table = CreateTable();
		AddRowWithDate(table, new DateTime(2024, 3, 10, 12, 30, 45, sourceKind));

		EntityRecord record = table.AsRecordList().Single();

		DateTime? stored = (DateTime?)record["created_on"];
		Assert.NotNull(stored);
		Assert.Equal(DateTimeKind.Utc, stored.Value.Kind);
	}

	[Fact]
	public void AsRecordList_DateTimeColumnWithValueUnspecifiedKind_ConvertsFromLocalTime()
	{
		DataTable table = CreateTable();
		// DataTable stores DateTime values without a kind, so the guard in AsRecordList
		// always treats the value as local time
		DateTime source = new DateTime(2024, 3, 10, 12, 30, 45, DateTimeKind.Unspecified);
		AddRowWithDate(table, source);

		EntityRecord record = table.AsRecordList().Single();

		DateTime? stored = (DateTime?)record["created_on"];
		Assert.NotNull(stored);
		Assert.Equal(source.ToUniversalTime(), stored.Value);
	}

	#endregion

	#region <--- AsRecordDictionary --->

	[Fact]
	public void AsRecordDictionary_EmptyList_ReturnsEmptyDictionary()
	{
		List<EntityRecord> records = new List<EntityRecord>();

		Dictionary<Guid, EntityRecord> result = records.AsRecordDictionary();

		Assert.Empty(result);
	}

	[Fact]
	public void AsRecordList_KeysRecordsByIdColumn()
	{
		DataTable table = CreateTable();
		Guid firstId = Guid.NewGuid();
		Guid secondId = Guid.NewGuid();
		AddRow(table, firstId, "first");
		AddRow(table, secondId, "second");

		Dictionary<Guid, EntityRecord> result = table.AsRecordList().AsRecordDictionary();

		Assert.Equal(2, result.Count);
		Assert.Equal("first", result[firstId]["name"]);
		Assert.Equal("second", result[secondId]["name"]);
	}

	[Fact]
	public void AsRecordDictionary_RecordWithoutIdColumn_Throws()
	{
		List<EntityRecord> records = new List<EntityRecord> { new EntityRecord() };

		Assert.Throws<KeyNotFoundException>(() => records.AsRecordDictionary());
	}

	#endregion

	#region <--- DataRowToHash --->

	[Fact]
	public void DataRowToHash_SameRow_Twice_ReturnsSameHash()
	{
		DataTable table = CreateTable();
		Guid id = Guid.NewGuid();
		AddRow(table, id, "name value", 42);
		DataRow row = table.Rows[0];

		string first = row.DataRowToHash();
		string second = row.DataRowToHash();

		Assert.Equal(first, second);
	}

	[Fact]
	public void DataRowToHash_KnownRow_ReturnsHashOfConcatenatedColumnNamesAndValues()
	{
		DataTable table = CreateTable();
		Guid id = Guid.NewGuid();
		AddRow(table, id, "name value", 42);
		string expectedSource = "id" + id.ToString() + "name" + "name value" + "amount" + "42"
			+ "created_on" + NULL_MARKER + "created_by" + NULL_MARKER;

		string result = table.Rows[0].DataRowToHash();

		Assert.Equal(CryptoUtility.ComputeMD5Hash(expectedSource), result);
	}

	[Fact]
	public void DataRowToHash_DifferentValues_ReturnDifferentHashes()
	{
		DataTable firstTable = CreateTable();
		AddRow(firstTable, Guid.NewGuid(), "first", 1);
		DataTable secondTable = CreateTable();
		AddRow(secondTable, Guid.NewGuid(), "second", 2);

		string firstHash = firstTable.Rows[0].DataRowToHash();
		string secondHash = secondTable.Rows[0].DataRowToHash();

		Assert.NotEqual(firstHash, secondHash);
	}

	#endregion

	private const string NULL_MARKER = "NULL";

	private static DataTable CreateTable()
	{
		DataTable table = new DataTable("test");
		table.Columns.Add("id", typeof(Guid));
		table.Columns.Add("name", typeof(string));
		table.Columns.Add("amount", typeof(int));
		table.Columns.Add("created_on", typeof(DateTime));
		table.Columns.Add("created_by", typeof(Guid));
		return table;
	}

	private static void AddRow(DataTable table, Guid id, string name, int amount = 0)
	{
		DataRow row = table.NewRow();
		row["id"] = id;
		row["name"] = name;
		row["amount"] = amount;
		row["created_on"] = DBNull.Value;
		row["created_by"] = DBNull.Value;
		table.Rows.Add(row);
	}

	private static void AddRowWithDate(DataTable table, DateTime createdOn)
	{
		DataRow row = table.NewRow();
		row["id"] = Guid.NewGuid();
		row["name"] = "name value";
		row["amount"] = 1;
		row["created_on"] = createdOn;
		row["created_by"] = DBNull.Value;
		table.Rows.Add(row);
	}
}