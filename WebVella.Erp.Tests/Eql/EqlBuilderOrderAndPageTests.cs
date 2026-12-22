using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

[Collection(EqlTestCollection.Name)]
public class EqlBuilderOrderAndPageTests : EqlBuilderTestBase
{
	#region <--- ORDER BY --->

	[Fact]
	public void Build_OrderByWithoutDirection_DefaultsToAscending()
	{
		EqlBuildResult result = Build("SELECT title FROM book ORDER BY title");

		Assert.Contains("""ORDER BY rec_book."title" ASC""", Normalize(result.Sql));
	}

	[Fact]
	public void Build_OrderByDescending_KeepsDescending()
	{
		EqlBuildResult result = Build("SELECT title FROM book ORDER BY title DESC");

		Assert.Contains("""ORDER BY rec_book."title" DESC""", Normalize(result.Sql));
	}

	[Theory]
	[InlineData("ASC")]
	[InlineData("DESC")]
	public void Build_OrderByNumericField_QuotesTheColumnName(string direction)
	{
		EqlBuildResult result = Build($"SELECT title FROM book ORDER BY price {direction}");

		Assert.Contains($"""ORDER BY rec_book."price" {direction}""", Normalize(result.Sql));
	}

	[Fact]
	public void Build_OrderByMultipleFields_PreservesOrderAndPerFieldDirection()
	{
		EqlBuildResult result = Build("SELECT title FROM book ORDER BY title, price DESC");

		Assert.Contains(
			"""ORDER BY rec_book."title" ASC , rec_book."price" DESC""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_OrderByUnknownField_ReportsErrorAndReturnsNoSql()
	{
		EqlBuildResult result = Build("SELECT title FROM book ORDER BY not_a_field");

		Assert.Equal(
			"Order field 'not_a_field' is not found in entity 'book'",
			Assert.Single(result.Errors).Message);
		Assert.Equal(string.Empty, result.Sql);
	}

	[Fact]
	public void Build_OrderByWithoutOrderBy_OmitsOrderByFromSql()
	{
		EqlBuildResult result = Build("SELECT title FROM book");

		Assert.DoesNotContain("ORDER BY", result.Sql);
	}

	#endregion

	#region <--- PAGE / PAGESIZE --->

	[Fact]
	public void Build_PageAndPageSize_AppendsLimitAndOffset()
	{
		EqlBuildResult result = Build("SELECT title FROM book PAGE 2 PAGESIZE 10");

		Assert.Contains("LIMIT 10 OFFSET 10", Normalize(result.Sql));
	}

	[Fact]
	public void Build_FirstPage_OffsetIsZero()
	{
		EqlBuildResult result = Build("SELECT title FROM book PAGE 1 PAGESIZE 10");

		Assert.Contains("LIMIT 10 OFFSET 0", Normalize(result.Sql));
	}

	[Fact]
	public void Build_LaterPage_OffsetIsPageMinusOneTimesPageSize()
	{
		EqlBuildResult result = Build("SELECT title FROM book PAGE 4 PAGESIZE 25");

		Assert.Contains("LIMIT 25 OFFSET 75", Normalize(result.Sql));
	}

	[Fact]
	public void Build_PagingWithoutOrderBy_LimitAndOffsetComeAfterFrom()
	{
		EqlBuildResult result = Build("SELECT title FROM book PAGE 2 PAGESIZE 10");

		Assert.Contains("FROM rec_book LIMIT 10 OFFSET 10", Normalize(result.Sql));
	}

	[Fact]
	public void Build_OrderByWithPaging_OrderByPrecedesLimitAndOffset()
	{
		EqlBuildResult result = Build("SELECT title FROM book ORDER BY title DESC PAGE 2 PAGESIZE 10");

		Assert.Contains(
			"""FROM rec_book ORDER BY rec_book."title" DESC LIMIT 10 OFFSET 10""",
			Normalize(result.Sql));
	}

	[Fact]
	public void Build_NoPaging_OmitsLimitAndOffset()
	{
		EqlBuildResult result = Build("SELECT title FROM book");

		Assert.DoesNotContain("LIMIT", result.Sql);
		Assert.DoesNotContain("OFFSET", result.Sql);
	}

	[Theory]
	[InlineData("SELECT title FROM book PAGESIZE 5")]
	[InlineData("SELECT title FROM book PAGE 3")]
	public void Build_PageOrPageSizeAlone_ReportsErrorAndReturnsNoSql(string eql)
	{
		EqlBuildResult result = Build(eql);

		Assert.Equal(
			"When PAGE or PAGESIZE commands are used, both of them should be used together.",
			Assert.Single(result.Errors).Message);
		Assert.Equal(string.Empty, result.Sql);
	}

	[Fact]
	public void Build_NonPositivePage_ReportsErrorAndReturnsNoSql()
	{
		EqlBuildResult result = Build("SELECT title FROM book PAGE 0 PAGESIZE 10");

		Assert.Equal("PAGE should be positive number", Assert.Single(result.Errors).Message);
		Assert.Equal(string.Empty, result.Sql);
	}

	[Fact]
	public void Build_NonPositivePageSize_ReportsErrorAndReturnsNoSql()
	{
		EqlBuildResult result = Build("SELECT title FROM book PAGE 1 PAGESIZE 0");

		Assert.Equal("PAGESIZE should be positive number", Assert.Single(result.Errors).Message);
		Assert.Equal(string.Empty, result.Sql);
	}

	#endregion

	#region <--- Clause ordering --->

	[Fact]
	public void Build_AllClauses_AppendsThemInSelectFromWhereOrderByPageOrder()
	{
		EqlBuildResult result = Build(
			"SELECT title FROM book WHERE active = TRUE ORDER BY title DESC PAGE 2 PAGESIZE 10");

		string sql = Normalize(result.Sql);
		Assert.Contains("FROM rec_book", sql);
		Assert.True(sql.IndexOf("WHERE", StringComparison.Ordinal) < sql.IndexOf("ORDER BY", StringComparison.Ordinal));
		Assert.True(sql.IndexOf("ORDER BY", StringComparison.Ordinal) < sql.IndexOf("LIMIT", StringComparison.Ordinal));
	}

	#endregion
}