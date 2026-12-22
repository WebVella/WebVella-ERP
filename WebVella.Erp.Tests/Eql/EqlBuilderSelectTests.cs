using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

[Collection(EqlTestCollection.Name)]
public class EqlBuilderSelectTests : EqlBuilderTestBase
{
	private const string TotalCountColumn = "COUNT(*) OVER() AS ___total_count___";

	[Fact]
	public void Build_WildcardSelect_ReturnsEveryEntityFieldAndTotalCount()
	{
		EqlBuildResult result = Build("SELECT * FROM book");

		string expected = Normalize("""
			SELECT row_to_json( X ) FROM (
			SELECT
				rec_book."id" AS "id",
				rec_book."title" AS "title",
				rec_book."price" AS "price",
				rec_book."active" AS "active",
				rec_book."tags" AS "tags",
				rec_book."published_on" AS "published_on",
				COUNT(*) OVER() AS ___total_count___
			FROM rec_book
			) X
			""");

		Assert.Equal(expected, Normalize(result.Sql));
		Assert.Empty(result.Errors);
	}

	[Fact]
	public void Build_ExplicitFieldList_ReturnsOnlyRequestedFields()
	{
		EqlBuildResult result = Build("SELECT title, price FROM book");

		string expected = Normalize("""
			SELECT row_to_json( X ) FROM (
			SELECT
				rec_book."title" AS "title",
				rec_book."price" AS "price",
				COUNT(*) OVER() AS ___total_count___
			FROM rec_book
			) X
			""");

		Assert.Equal(expected, Normalize(result.Sql));
	}

	[Fact]
	public void Build_SingleFieldList_ReturnsThatFieldOnly()
	{
		EqlBuildResult result = Build("SELECT title FROM book");

		string expected = Normalize("""
			SELECT row_to_json( X ) FROM (
			SELECT
				rec_book."title" AS "title",
				COUNT(*) OVER() AS ___total_count___
			FROM rec_book
			) X
			""");

		Assert.Equal(expected, Normalize(result.Sql));
	}

	[Fact]
	public void Build_DuplicateFieldInList_IsSelectedOnce()
	{
		EqlBuildResult result = Build("SELECT title, title FROM book");

		string expected = Normalize("""
			SELECT row_to_json( X ) FROM (
			SELECT
				rec_book."title" AS "title",
				COUNT(*) OVER() AS ___total_count___
			FROM rec_book
			) X
			""");

		Assert.Equal(expected, Normalize(result.Sql));
	}

	[Fact]
	public void Build_WildcardAfterNamedField_KeepsFieldOrderAndRemovesDuplicates()
	{
		EqlBuildResult result = Build("SELECT title, * FROM book");

		string expected = Normalize("""
			SELECT row_to_json( X ) FROM (
			SELECT
				rec_book."title" AS "title",
				rec_book."id" AS "id",
				rec_book."price" AS "price",
				rec_book."active" AS "active",
				rec_book."tags" AS "tags",
				rec_book."published_on" AS "published_on",
				COUNT(*) OVER() AS ___total_count___
			FROM rec_book
			) X
			""");

		Assert.Equal(expected, Normalize(result.Sql));
	}

	[Fact]
	public void Build_WithIncludeTotalDisabled_OmitsTotalCountColumn()
	{
		EqlSettings settings = new EqlSettings { IncludeTotal = false };

		EqlBuildResult result = Build("SELECT title FROM book", settings);

		Assert.DoesNotContain(TotalCountColumn, result.Sql);
		string expected = Normalize("""
			SELECT row_to_json( X ) FROM (
			SELECT
				rec_book."title" AS "title"
			FROM rec_book
			) X
			""");

		Assert.Equal(expected, Normalize(result.Sql));
	}

	[Fact]
	public void Build_WithIncludeTotalEnabled_AddsTotalCountColumn()
	{
		EqlSettings settings = new EqlSettings { IncludeTotal = true };

		EqlBuildResult result = Build("SELECT title FROM book", settings);

		Assert.Contains(TotalCountColumn, result.Sql);
	}

	[Fact]
	public void Build_WithDistinctEnabled_SelectsDistinct()
	{
		EqlSettings settings = new EqlSettings { Distinct = true };

		EqlBuildResult result = Build("SELECT title FROM book", settings);

		string expected = Normalize("""
			SELECT row_to_json( X ) FROM (
			SELECT DISTINCT
				rec_book."title" AS "title",
				COUNT(*) OVER() AS ___total_count___
			FROM rec_book
			) X
			""");

		Assert.Equal(expected, Normalize(result.Sql));
	}

	[Fact]
	public void Build_WrapsTheQueryInARowToJsonOuterSelect()
	{
		EqlBuildResult result = Build("SELECT title FROM book");

		Assert.StartsWith("SELECT row_to_json( X ) FROM (", result.Sql.TrimStart());
		Assert.Contains(") X", result.Sql);
	}

	[Fact]
	public void Build_UsesRecordCollectionPrefixedEntityNameInFromClause()
	{
		EqlBuildResult result = Build("SELECT title FROM book");

		Assert.Contains("FROM rec_book", result.Sql);
	}

	[Fact]
	public void Build_WithoutArguments_ReportsNoExpectedParameters()
	{
		EqlBuildResult result = Build("SELECT * FROM book");

		Assert.Empty(result.ExpectedParameters);
	}

	[Fact]
	public void Build_PassesSuppliedParametersThroughToTheResult()
	{
		EqlBuildResult result = Build("SELECT * FROM book", parameters: Param("title", "Dune"));

		EqlParameter parameter = Assert.Single(result.Parameters);
		Assert.Equal("@title", parameter.ParameterName);
		Assert.Equal("Dune", parameter.Value);
	}

	[Fact]
	public void Build_UnknownEntity_ReportsErrorAndReturnsNoSql()
	{
		EqlBuildResult result = Build("SELECT * FROM not_an_entity");

		Assert.Equal(string.Empty, result.Sql);
		EqlError error = Assert.Single(result.Errors);
		Assert.Equal("Entity 'not_an_entity' specified in FROM clause not found.", error.Message);
	}

	[Fact]
	public void Build_UnknownFieldInSelectList_ThrowsEqlException()
	{
		EqlException exception = Assert.Throws<EqlException>(() => Build("SELECT not_a_field FROM book"));

		Assert.Equal("Field 'not_a_field' not found.", exception.Message);
	}

	[Fact]
	public void Build_EmptyText_ThrowsEqlException()
	{
		EqlException exception = Assert.Throws<EqlException>(() => Build("   "));

		Assert.Equal("Source is empty.", exception.Message);
	}

	[Fact]
	public void Build_UnparsableText_ReportsParseErrorAndNoSql()
	{
		EqlBuildResult result = Build("SELECT FROM");

		Assert.NotEmpty(result.Errors);
		Assert.Null(result.Sql);
	}
}