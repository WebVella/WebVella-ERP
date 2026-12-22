using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

[Collection(EqlTestCollection.Name)]
public class EqlBuilderWhereTests : EqlBuilderTestBase
{
	#region <--- Comparison operators --->

	[Fact]
	public void Build_TextEquality_CompareToQuotedLiteral()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title = 'Dune'");

		Assert.Contains("""WHERE ( rec_book."title" = 'Dune' )""", Normalize(result.Sql));
		Assert.Empty(result.Errors);
	}

	[Theory]
	[InlineData(">", "WHERE ( rec_book.\"price\" > '100' )")]
	[InlineData("<", "WHERE ( rec_book.\"price\" < '100' )")]
	[InlineData(">=", "WHERE ( rec_book.\"price\" >= '100' )")]
	[InlineData("<=", "WHERE ( rec_book.\"price\" <= '100' )")]
	[InlineData("<>", "WHERE ( rec_book.\"price\" <> '100' )")]
	[InlineData("!=", "WHERE ( rec_book.\"price\" != '100' )")]
	public void Build_NumericComparison_UsesTheOperatorAsWritten(string op, string expected)
	{
		EqlBuildResult result = Build($"SELECT title FROM book WHERE price {op} 100");

		Assert.Contains(expected, Normalize(result.Sql));
	}

	[Fact]
	public void Build_NumericComparison_QuotesTheNumberAsStringLiteral()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE price > 100");

		Assert.Contains("""rec_book."price" > '100'""", Normalize(result.Sql));
	}

	[Fact]
	public void Build_BooleanKeywordComparison_UsesUppercaseKeyword()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE active = TRUE");

		Assert.Contains("""WHERE ( rec_book."active" = TRUE )""", Normalize(result.Sql));
	}

	[Fact]
	public void Build_BooleanKeywordFalseComparison_UsesUppercaseKeyword()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE active = FALSE");

		Assert.Contains("""WHERE ( rec_book."active" = FALSE )""", Normalize(result.Sql));
	}

	#endregion

	#region <--- Parameters --->

	[Fact]
	public void Build_ParameterComparison_UsesParameterPlaceholder()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title = @title", parameters: Param("title", "Dune"));

		Assert.Contains("""WHERE ( rec_book."title" = @title )""", Normalize(result.Sql));
	}

	[Fact]
	public void Build_ParameterComparison_RecordsExpectedParameter()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title = @title", parameters: Param("title", "Dune"));

		Assert.Equal(new[] { "@title" }, result.ExpectedParameters);
	}

	[Fact]
	public void Build_MultipleParameters_RecordsAllExpectedParametersInEncounterOrder()
	{
		EqlBuildResult result = Build(
			"SELECT title FROM book WHERE title = @title AND price > @price",
			parameters: new[] { Param("title", "Dune"), Param("price", 5) });

		Assert.Equal(new[] { "@title", "@price" }, result.ExpectedParameters);
	}

	[Fact]
	public void Build_ParameterWithNullValue_BecomesIsNullComparison()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title = @title", parameters: Param("title", null!));

		Assert.Contains("""WHERE ( rec_book."title" IS NULL )""", Normalize(result.Sql));
	}

	[Fact]
	public void Build_ParameterWithNullValueAndNotEqualOperator_BecomesIsNotNullComparison()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title != @title", parameters: Param("title", null!));

		Assert.Contains("""WHERE ( rec_book."title" IS NOT NULL )""", Normalize(result.Sql));
	}

	[Fact]
	public void Build_MissingParameter_ThrowsEqlException()
	{
		EqlException exception = Assert.Throws<EqlException>(
			() => Build("SELECT title FROM book WHERE title = @missing"));

		Assert.Equal("WHERE: Parameter '@missing' not found.", exception.Message);
	}

	#endregion

	#region <--- NULL keyword --->

	[Fact]
	public void Build_EqualityWithNullKeyword_BecomesIsNull()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title = NULL");

		Assert.Contains("""WHERE ( rec_book."title" IS NULL )""", Normalize(result.Sql));
	}

	[Fact]
	public void Build_NotEqualWithNullKeyword_BecomesIsNotNull()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title <> NULL");

		Assert.Contains("""WHERE ( rec_book."title" IS NOT NULL )""", Normalize(result.Sql));
	}

	[Fact]
	public void Build_NullKeywordOnLeftSide_ThrowsEqlException()
	{
		// NULL is only recognized as the right hand side of a comparison.
		EqlException exception = Assert.Throws<EqlException>(
			() => Build("SELECT title FROM book WHERE NULL = title"));

		Assert.Contains("First operand in where expressions should always be an entity field name", exception.Message);
	}

	[Fact]
	public void Build_NullKeywordWithComparisonOperator_ThrowsEqlException()
	{
		EqlException exception = Assert.Throws<EqlException>(
			() => Build("SELECT title FROM book WHERE price > NULL"));

		Assert.Equal("WHERE: NULL can be used only with '=' and '<>' comparison.", exception.Message);
	}

	#endregion

	#region <--- Logical operators --->

	[Fact]
	public void Build_AndExpression_CombinesBothSides()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title = 'a' AND price > 5");

		Assert.Contains(
			"""WHERE ( ( rec_book."title" = 'a' ) AND ( rec_book."price" > '5' ) )""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_OrExpression_CombinesBothSides()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title = 'a' OR price > 5");

		Assert.Contains(
			"""WHERE ( ( rec_book."title" = 'a' ) OR ( rec_book."price" > '5' ) )""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_ParenthesizedGrouping_PreservesTheGroupAsASubExpression()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE (title = 'a' OR price > 5) AND active = TRUE");

		Assert.Contains(
			"""WHERE ( ( ( rec_book."title" = 'a' ) OR ( rec_book."price" > '5' ) ) AND ( rec_book."active" = TRUE ) )""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_ThreeWayAndExpression_IsLeftAssociative()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title = 'a' AND price > 5 AND active = TRUE");

		Assert.Contains(
			"""WHERE ( ( ( rec_book."title" = 'a' ) AND ( rec_book."price" > '5' ) ) AND ( rec_book."active" = TRUE ) )""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_NoWhereClause_OmitsWhereFromSql()
	{
		EqlBuildResult result = Build("SELECT title FROM book");

		Assert.DoesNotContain("WHERE", result.Sql);
	}

	#endregion

	#region <--- Text operators --->

	[Fact]
	public void Build_ContainsOnTextField_UsesCaseInsensitiveLikeWithWildcards()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title CONTAINS @q", parameters: Param("q", "une"));

		Assert.Contains(
			"""WHERE ( rec_book."title" ILIKE CONCAT ( '%' , @q , '%' ) )""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_StartsWithOnTextField_UsesCaseInsensitiveLikeWithTrailingWildcard()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title STARTSWITH @q", parameters: Param("q", "Dun"));

		Assert.Contains(
			"""WHERE ( rec_book."title" ILIKE CONCAT ( @q,'%' ) )""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_ContainsOnMultiSelectField_UsesArrayContainsOperator()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE tags CONTAINS @q", parameters: Param("q", "scifi"));

		Assert.Contains("""WHERE ( rec_book."tags" @> @q_converted_to_array )""", Normalize(result.Sql));
	}

	[Fact]
	public void Build_ContainsOnMultiSelectField_AddsConvertedArrayParameter()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE tags CONTAINS @q", parameters: Param("q", "scifi"));

		EqlParameter converted = result.Parameters.Single(p => p.ParameterName == "@q_converted_to_array");
		Assert.Equal(new List<string> { "scifi" }, converted.Value);
	}

	[Fact]
	public void Build_ContainsWithMissingParameter_ThrowsEqlException()
	{
		EqlException exception = Assert.Throws<EqlException>(
			() => Build("SELECT title FROM book WHERE title CONTAINS @q"));

		Assert.Equal("WHERE: Parameter '@q' not found.", exception.Message);
	}

	[Fact]
	public void Build_ContainsWithLiteralOnLeftSide_ThrowsEqlException()
	{
		EqlException exception = Assert.Throws<EqlException>(
			() => Build("SELECT title FROM book WHERE 'a' CONTAINS @q", parameters: Param("q", "a")));

		Assert.Contains("First operand in where expressions should always be an entity field name", exception.Message);
	}

	#endregion

	#region <--- Regex operators --->

	[Theory]
	[InlineData("~", """WHERE ( rec_book."title" ~ 'pattern' )""")]
	[InlineData("~*", """WHERE ( rec_book."title" ~* 'pattern' )""")]
	[InlineData("!~", """WHERE ( rec_book."title" !~ 'pattern' )""")]
	[InlineData("!~*", """WHERE ( rec_book."title" !~* 'pattern' )""")]
	public void Build_RegexOperator_UsesTheOperatorAsWritten(string op, string expected)
	{
		EqlBuildResult result = Build($"SELECT title FROM book WHERE title {op} 'pattern'");

		Assert.Contains(expected, Normalize(result.Sql));
	}

	#endregion

	#region <--- Full text search --->

	[Fact]
	public void Build_FtsWithSingleWordLiteral_UsesPrefixTsQuery()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title @@ 'dune'");

		Assert.Contains(
			"""WHERE to_tsvector( 'simple', rec_book."title" ) @@ to_tsquery( 'simple', 'dune:*')""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_FtsWithMultipleWordLiteral_UsesPlaintoTsQuery()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title @@ 'dune arrakis'");

		Assert.Contains(
			"""WHERE to_tsvector( 'simple', rec_book."title" ) @@ plainto_tsquery( 'simple', 'dune arrakis')""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_FtsWithSingleWordParameter_UsesPrefixTsQueryAndRewritesTheParameter()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title @@ @q", parameters: Param("q", "dune"));

		Assert.Contains(
			"""WHERE to_tsvector( 'simple', rec_book."title" ) @@ to_tsquery( 'simple', @q )""",
			Normalize(result.Sql));
		Assert.Equal("dune:*", result.Parameters.Single(p => p.ParameterName == "@q").Value);
	}

	[Fact]
	public void Build_FtsWithMultipleWordParameter_UsesPlaintoTsQueryWithCoalesce()
	{
		EqlBuildResult result = Build("SELECT title FROM book WHERE title @@ @q", parameters: Param("q", "dune book"));

		Assert.Contains(
			"""WHERE to_tsvector( 'simple', rec_book."title" ) @@ plainto_tsquery( 'simple', COALESCE( @q, ' ') )""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_FtsWithMissingParameter_ThrowsEqlException()
	{
		EqlException exception = Assert.Throws<EqlException>(
			() => Build("SELECT title FROM book WHERE title @@ @q"));

		Assert.Equal("WHERE: Parameter '@q' not found.", exception.Message);
	}

	#endregion

	#region <--- Operand validation --->

	[Fact]
	public void Build_LiteralAsFirstOperand_ThrowsEqlException()
	{
		EqlException exception = Assert.Throws<EqlException>(
			() => Build("SELECT title FROM book WHERE 'a' = title"));

		Assert.Contains("First operand in where expressions should always be an entity field name", exception.Message);
	}

	[Fact]
	public void Build_UnknownFieldInWhereClause_ThrowsEqlException()
	{
		EqlException exception = Assert.Throws<EqlException>(
			() => Build("SELECT title FROM book WHERE not_a_field = 'a'"));

		Assert.Equal("WHERE CLAUSE: Field 'not_a_field' not found in entity book", exception.Message);
	}

	#endregion
}