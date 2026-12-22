using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

[Collection(EqlTestCollection.Name)]
public class EqlCommandTests : EqlBuilderTestBase
{
	private const string SelectBookTitle = "SELECT title FROM book";

	#region <--- Constructor --->

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void Constructor_WithABlankText_ThrowsArgumentException(string text)
	{
		ArgumentException exception = Assert.Throws<ArgumentException>(
			() => new EqlCommand(text!, new List<EqlParameter>()));

		Assert.Equal("Command text cannot be null or empty.", exception.Message);
	}

	[Fact]
	public void Constructor_StoresTheText()
	{
		EqlCommand command = new EqlCommand(SelectBookTitle, new List<EqlParameter>());

		Assert.Equal(SelectBookTitle, command.Text);
	}

	[Fact]
	public void Constructor_WithParameters_AddsThemToTheCommand()
	{
		EqlCommand command = new EqlCommand(
			"SELECT title FROM book WHERE title = @title",
			new List<EqlParameter> { new EqlParameter("title", "Dune") });

		Assert.Single(command.Parameters);
		Assert.Equal("@title", command.Parameters[0].ParameterName);
	}

	[Fact]
	public void Constructor_WithoutParameters_LeavesTheListEmpty()
	{
		EqlCommand command = new EqlCommand(SelectBookTitle, new List<EqlParameter>());

		Assert.Empty(command.Parameters);
	}

	[Fact]
	public void Constructor_WithSettings_UsesThem()
	{
		EqlSettings settings = new EqlSettings { IncludeTotal = false };

		EqlCommand command = new EqlCommand(SelectBookTitle, settings, new List<EqlParameter>());

		Assert.Same(settings, command.Settings);
	}

	[Fact]
	public void Constructor_WithNullSettings_UsesTheDefaults()
	{
		EqlCommand command = new EqlCommand(SelectBookTitle, (EqlSettings)null!, new List<EqlParameter>());

		Assert.NotNull(command.Settings);
		Assert.True(command.Settings.IncludeTotal);
		Assert.False(command.Settings.Distinct);
	}

	[Fact]
	public void Constructor_WithoutSettings_UsesTheDefaults()
	{
		EqlCommand command = new EqlCommand(SelectBookTitle, new List<EqlParameter>());

		Assert.True(command.Settings.IncludeTotal);
	}

	[Fact]
	public void Constructor_DoesNotOpenAConnection()
	{
		EqlCommand command = new EqlCommand(SelectBookTitle, new List<EqlParameter>());

		Assert.Null(command.Connection);
		Assert.Null(command.NpgConnection);
		Assert.Null(command.NpgTransaction);
	}

	#endregion

	#region <--- GetSql --->

	[Fact]
	public void GetSql_ReturnsTheGeneratedSql()
	{
		EqlCommand command = new EqlCommand(SelectBookTitle, new List<EqlParameter>());

		string sql = command.GetSql();

		Assert.Contains("FROM rec_book", sql);
		Assert.Contains("""rec_book."title" AS "title",""", sql);
	}

	[Fact]
	public void GetSql_RespectsTheSettings()
	{
		EqlSettings settings = new EqlSettings { IncludeTotal = false };
		EqlCommand command = new EqlCommand(SelectBookTitle, settings, new List<EqlParameter>());

		Assert.DoesNotContain("___total_count___", command.GetSql());
	}

	[Fact]
	public void GetSql_WithAParameter_BindsIt()
	{
		EqlCommand command = new EqlCommand(
			"SELECT title FROM book WHERE title = @title",
			new List<EqlParameter> { new EqlParameter("title", "Dune") });

		Assert.Contains("@title", command.GetSql());
	}

	[Fact]
	public void GetSql_ForAParseError_PropagatesTheEqlException()
	{
		EqlCommand command = new EqlCommand("SELECT FROM", new List<EqlParameter>());

		Assert.Throws<EqlException>(() => command.GetSql());
	}

	[Fact]
	public void GetSql_ForACollectedError_ThrowsAnEqlExceptionCarryingTheErrors()
	{
		EqlCommand command = new EqlCommand("SELECT title FROM book ORDER BY not_a_field", new List<EqlParameter>());

		EqlException exception = Assert.Throws<EqlException>(() => command.GetSql());

		Assert.Equal("One or more Eql errors occurred.", exception.Message);
		Assert.Equal("Order field 'not_a_field' is not found in entity 'book'", Assert.Single(exception.Errors).Message);
	}

	#endregion

	#region <--- GetMeta --->

	[Fact]
	public void GetMeta_ReturnsOneEntryPerSelectedField()
	{
		EqlCommand command = new EqlCommand("SELECT title, price FROM book", new List<EqlParameter>());

		List<EqlFieldMeta> meta = command.GetMeta();

		Assert.Equal(new[] { "title", "price" }, meta.Select(x => x.Name));
		Assert.All(meta, entry => Assert.NotNull(entry.Field));
	}

	[Fact]
	public void GetMeta_ResolvesTheFieldMetadataFromTheEntity()
	{
		EqlCommand command = new EqlCommand("SELECT title FROM book", new List<EqlParameter>());

		EqlFieldMeta entry = Assert.Single(command.GetMeta());

		Assert.Equal("title", entry.Field.Name);
		Assert.Null(entry.Relation);
	}

	[Fact]
	public void GetMeta_ForARejectedQuery_ThrowsAnEqlException()
	{
		EqlCommand command = new EqlCommand("SELECT title FROM book PAGE 3", new List<EqlParameter>());

		EqlException exception = Assert.Throws<EqlException>(() => command.GetMeta());

		Assert.Equal("One or more Eql errors occurred.", exception.Message);
		Assert.Single(exception.Errors);
	}

	#endregion
}