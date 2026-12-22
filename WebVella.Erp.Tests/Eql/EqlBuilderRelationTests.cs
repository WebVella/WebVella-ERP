using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

[Collection(EqlTestCollection.Name)]
public class EqlBuilderRelationTests : EqlBuilderTestBase
{
	/// <summary>
	/// The correlated sub query the builder emits for a $relation reference. It always
	/// selects every field of the related entity, regardless of which field was asked for.
	/// </summary>
	private const string BookAuthorSubSelect =
		"""------->: $book_author (SELECT COALESCE( array_to_json( array_agg( row_to_json(d) )), '[]') FROM ( SELECT book_author."id" AS "id", book_author."name" AS "name" FROM rec_author book_author WHERE book_author.id = rec_book.author_id ) d )::jsonb AS "$book_author" -------< $book_author""";

	private const string BookAuthorJoin =
		"""LEFT OUTER JOIN rec_author book_author_tar_org ON book_author_tar_org.id = rec_book.author_id""";

	#region <--- Relation in the SELECT list --->

	[Fact]
	public void Build_RelationWildcardSelect_EmitsCorrelatedSubSelect()
	{
		EqlBuildResult result = Build("SELECT title, $book_author.* FROM book");

		string sql = Normalize(result.Sql);
		Assert.Contains(BookAuthorSubSelect, sql);
		Assert.Contains("""SELECT rec_book."title" AS "title",""", sql);
		Assert.Contains("FROM rec_book", sql);
		Assert.Empty(result.Errors);
	}

	[Fact]
	public void Build_RelationFieldSelect_EmitsTheSameSubSelectAsTheWildcardForm()
	{
		EqlBuildResult wildcard = Build("SELECT title, $book_author.* FROM book");
		EqlBuildResult field = Build("SELECT title, $book_author.name FROM book");

		Assert.Equal(Normalize(wildcard.Sql), Normalize(field.Sql));
	}

	[Fact]
	public void Build_RelationSelect_IsWrappedInMarkerComments()
	{
		EqlBuildResult result = Build("SELECT title, $book_author.name FROM book");

		string sql = Normalize(result.Sql);
		Assert.Contains("------->: $book_author", sql);
		Assert.Contains("-------< $book_author", sql);
	}

	[Fact]
	public void Build_RelationSelect_AliasesTheSubSelectWithTheRelationName()
	{
		EqlBuildResult result = Build("SELECT title, $book_author.name FROM book");

		Assert.Contains("""AS "$book_author" """, Normalize(result.Sql));
	}

	[Fact]
	public void Build_RelationSelect_SelectsEveryFieldOfTheRelatedEntity()
	{
		EqlBuildResult result = Build("SELECT title, $book_author.name FROM book");

		Assert.Contains(
			"""SELECT book_author."id" AS "id", book_author."name" AS "name" FROM rec_author book_author""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_RelationSelect_CorrelatesOnTheRelationTargetField()
	{
		EqlBuildResult result = Build("SELECT title, $book_author.name FROM book");

		Assert.Contains("FROM rec_author book_author WHERE book_author.id = rec_book.author_id", Normalize(result.Sql));
	}

	[Fact]
	public void Build_RelationSelect_CoalescesNullAggregatesToAnEmptyJsonArray()
	{
		EqlBuildResult result = Build("SELECT title, $book_author.name FROM book");

		Assert.Contains(
			"""COALESCE( array_to_json( array_agg( row_to_json(d) )), '[]')""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_RelationSelect_CastsTheAggregatedArrayToJsonb()
	{
		EqlBuildResult result = Build("SELECT title, $book_author.name FROM book");

		Assert.Contains(") d )::jsonb", Normalize(result.Sql));
	}

	[Fact]
	public void Build_RelationSelect_WithoutIncludeTotal_OmitsTheTotalCountColumn()
	{
		EqlSettings settings = new EqlSettings { IncludeTotal = false };
		EqlBuildResult result = Build("SELECT title, $book_author.name FROM book", settings);

		Assert.DoesNotContain("___total_count___", result.Sql);
		Assert.Contains(BookAuthorSubSelect, Normalize(result.Sql));
	}

	[Fact]
	public void Build_DoubleDollarRelationReference_ProducesTheSameSqlAsTheSingleDollarForm()
	{
		EqlBuildResult single = Build("SELECT title, $book_author.name FROM book");
		EqlBuildResult doubleDollar = Build("SELECT title, $$book_author.name FROM book");

		Assert.Equal(Normalize(single.Sql), Normalize(doubleDollar.Sql));
	}

	[Fact]
	public void Build_UnknownRelationInSelect_ThrowsEqlException()
	{
		EqlException exception = Assert.Throws<EqlException>(
			() => Build("SELECT title, $unknown_rel.* FROM book"));

		Assert.Equal("Relation 'unknown_rel' not found.", exception.Message);
	}

	#endregion

	#region <--- Relation in the WHERE clause --->

	[Fact]
	public void Build_RelationInWhereClause_AddsLeftOuterJoin()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE $book_author.name = 'x'");

		string sql = Normalize(result.Sql);
		Assert.Contains(BookAuthorJoin, sql);
		Assert.Contains("""WHERE ( book_author_tar_org."name" = 'x' )""", sql);
	}

	[Fact]
	public void Build_RelationInWhereClause_JoinComesAfterFromAndBeforeWhere()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE $book_author.name = 'x'");

		string sql = Normalize(result.Sql);
		Assert.True(sql.IndexOf("FROM rec_book", StringComparison.Ordinal) < sql.IndexOf("LEFT OUTER JOIN", StringComparison.Ordinal));
		Assert.True(sql.IndexOf("LEFT OUTER JOIN", StringComparison.Ordinal) < sql.IndexOf("WHERE (", StringComparison.Ordinal));
	}

	[Fact]
	public void Build_SameRelationUsedTwiceInWhereClause_AddsTheJoinOnlyOnce()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE $book_author.name = 'x' AND $book_author.name <> 'y'");

		string sql = Normalize(result.Sql);
		Assert.Equal(1, CountOccurrences(sql, "LEFT OUTER JOIN"));
		Assert.Contains(
			"""WHERE ( ( book_author_tar_org."name" = 'x' ) AND ( book_author_tar_org."name" <> 'y' ) )""",
			sql);
	}

	[Fact]
	public void Build_RelationFieldParameterInWhereClause_UsesParameterPlaceholder()
	{
		EqlBuildResult result = Build(
			"SELECT title FROM book WHERE $book_author.id = @aid",
			parameters: Param("aid", Guid.Empty));

		Assert.Contains("""WHERE ( book_author_tar_org."id" = @aid )""", Normalize(result.Sql));
		Assert.Equal(new[] { "@aid" }, result.ExpectedParameters);
	}

	[Fact]
	public void Build_RelationInSelectAndInWhereClause_EmitsBothTheSubSelectAndTheJoin()
	{
		EqlBuildResult result = Build("SELECT $book_author.* FROM book WHERE $book_author.name = 'x'");

		string sql = Normalize(result.Sql);
		Assert.Contains(BookAuthorSubSelect, sql);
		Assert.Contains(BookAuthorJoin, sql);
	}

	[Fact]
	public void Build_UnknownFieldOnRelationInWhereClause_ThrowsEqlException()
	{
		EqlException exception = Assert.Throws<EqlException>(
			() => Build("SELECT title FROM book WHERE $book_author.not_a_field = 'x'"));

		Assert.Equal(
			"WHERE CLAUSE: Field 'not_a_field' not found in entity 'author' from 'book_author'.",
			exception.Message);
	}

	#endregion

	#region <--- Relation from the origin side --->

	[Fact]
	public void Build_RelationFromOriginEntity_SubSelectsTheTargetEntity()
	{
		EqlBuildResult result = Build("SELECT name, $book_author.* FROM author");

		string sql = Normalize(result.Sql);
		Assert.Contains(
			"""SELECT book_author."id" AS "id", book_author."title" AS "title", book_author."price" AS "price", book_author."active" AS "active", book_author."tags" AS "tags", book_author."published_on" AS "published_on" FROM rec_book book_author""",
			sql);
		Assert.Contains("WHERE book_author.author_id = rec_author.id", sql);
		Assert.Contains("FROM rec_author", sql);
	}

	[Fact]
	public void Build_RelationFieldFromOriginEntity_ResolvesTheFieldAgainstTheTargetEntity()
	{
		// 'name' exists on author, not on book, so asking for $book_author.name from
		// the author side is a field lookup failure on the related entity.
		EqlException exception = Assert.Throws<EqlException>(
			() => Build("SELECT name, $book_author.name FROM author"));

		Assert.Equal("Field 'name' not found in entity 'book' for relation 'book_author'.", exception.Message);
	}

	[Fact]
	public void Build_RelationInWhereFromOriginEntity_JoinsTheTargetEntity()
	{
		EqlBuildResult result = Build("SELECT name FROM author WHERE $book_author.title = 'x'");

		string sql = Normalize(result.Sql);
		Assert.Contains("LEFT OUTER JOIN rec_book book_author_org_tar ON book_author_org_tar.author_id = rec_author.id", sql);
		Assert.Contains("""WHERE ( book_author_org_tar."title" = 'x' )""", sql);
	}

	#endregion

	#region <--- Malformed relation references --->

	[Fact]
	public void Build_RelationReferenceWithoutDollarSign_ProducesNoSql()
	{
		// The builder does not recognize a bare relation name and ends up in a
		// NullReferenceException that is swallowed into the error list. The message is
		// deliberately not asserted, it is an artifact of the unhandled exception.
		EqlBuildResult result = Build("SELECT book_author.name FROM book");

		Assert.Null(result.Sql);
		Assert.NotEmpty(result.Errors);
	}

	#endregion

	private static int CountOccurrences(string source, string value)
	{
		int count = 0;
		int index = source.IndexOf(value, StringComparison.Ordinal);
		while (index >= 0)
		{
			count++;
			index = source.IndexOf(value, index + value.Length, StringComparison.Ordinal);
		}
		return count;
	}
}