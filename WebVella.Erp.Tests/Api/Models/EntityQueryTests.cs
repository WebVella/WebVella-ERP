using WebVella.Erp.Api.Models;

namespace WebVella.Erp.Tests.Api.Models;

public class EntityQueryTests
{
	#region <--- Constructor --->

	[Fact]
	public void Constructor_SetsAllProperties()
	{
		QueryObject query = EntityQuery.QueryEQ("name", "value");
		QuerySortObject[] sort = new[] { new QuerySortObject("name", QuerySortType.Ascending) };
		List<KeyValuePair<string, string>> overwriteArgs = new List<KeyValuePair<string, string>>();

		EntityQuery result = new EntityQuery("my_entity", "id,name", query, sort, 5, 10, overwriteArgs);

		Assert.Equal("my_entity", result.EntityName);
		Assert.Equal("id,name", result.Fields);
		Assert.Same(query, result.Query);
		Assert.Same(sort, result.Sort);
		Assert.Equal(5, result.Skip);
		Assert.Equal(10, result.Limit);
		Assert.Same(overwriteArgs, result.OverwriteArgs);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void Constructor_InvalidEntityName_ThrowsArgumentException(string entityName)
	{
		Assert.Throws<ArgumentException>(() => new EntityQuery(entityName));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void Constructor_InvalidFields_DefaultsToWildcard(string fields)
	{
		EntityQuery result = new EntityQuery("my_entity", fields);

		Assert.Equal("*", result.Fields);
	}

	[Fact]
	public void Constructor_OptionalArgumentsDefaultToNull()
	{
		EntityQuery result = new EntityQuery("my_entity");

		Assert.Equal("*", result.Fields);
		Assert.Null(result.Query);
		Assert.Null(result.Sort);
		Assert.Null(result.Skip);
		Assert.Null(result.Limit);
		Assert.Null(result.OverwriteArgs);
	}

	#endregion

	#region <--- Comparison queries --->

	[Theory]
	[InlineData(QueryType.EQ)]
	[InlineData(QueryType.NOT)]
	[InlineData(QueryType.LT)]
	[InlineData(QueryType.LTE)]
	[InlineData(QueryType.GT)]
	[InlineData(QueryType.GTE)]
	[InlineData(QueryType.CONTAINS)]
	[InlineData(QueryType.STARTSWITH)]
	public void ComparisonQuery_SetsQueryTypeFieldNameAndValue(QueryType queryType)
	{
		Func<string, object, QueryObject> factory = queryType switch
		{
			QueryType.EQ => EntityQuery.QueryEQ,
			QueryType.NOT => EntityQuery.QueryNOT,
			QueryType.LT => EntityQuery.QueryLT,
			QueryType.LTE => EntityQuery.QueryLTE,
			QueryType.GT => EntityQuery.QueryGT,
			QueryType.GTE => EntityQuery.QueryGTE,
			QueryType.CONTAINS => EntityQuery.QueryContains,
			QueryType.STARTSWITH => EntityQuery.QueryStartsWith,
			_ => throw new ArgumentOutOfRangeException(nameof(queryType))
		};

		QueryObject result = factory("name", 5);

		Assert.Equal(queryType, result.QueryType);
		Assert.Equal("name", result.FieldName);
		Assert.Equal(5, result.FieldValue);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void QueryEQ_InvalidFieldName_ThrowsArgumentNullException(string fieldName)
	{
		Assert.Throws<ArgumentNullException>(() => EntityQuery.QueryEQ(fieldName, "value"));
	}

	[Fact]
	public void QueryEQ_NullFieldName_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => EntityQuery.QueryEQ(null, "value"));
	}

	#endregion

	#region <--- Logical queries --->

	[Fact]
	public void QueryAND_SubQueries_AreCombinedWithAnd()
	{
		QueryObject first = EntityQuery.QueryEQ("a", 1);
		QueryObject second = EntityQuery.QueryEQ("b", 2);

		QueryObject result = EntityQuery.QueryAND(first, second);

		Assert.Equal(QueryType.AND, result.QueryType);
		Assert.Equal(2, result.SubQueries.Count);
		Assert.Same(first, result.SubQueries[0]);
		Assert.Same(second, result.SubQueries[1]);
	}

	[Fact]
	public void QueryOR_SubQueries_AreCombinedWithOr()
	{
		QueryObject first = EntityQuery.QueryEQ("a", 1);

		QueryObject result = EntityQuery.QueryOR(first);

		Assert.Equal(QueryType.OR, result.QueryType);
		Assert.Single(result.SubQueries);
	}

	[Fact]
	public void QueryAND_WithoutSubQueries_ReturnsEmptySubQueryList()
	{
		QueryObject result = EntityQuery.QueryAND();

		Assert.Equal(QueryType.AND, result.QueryType);
		Assert.NotNull(result.SubQueries);
		Assert.Empty(result.SubQueries);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void LogicalQuery_WithNullSubQuery_ThrowsArgumentException(bool useAnd)
	{
		Func<QueryObject[], QueryObject> factory = useAnd
			? (Func<QueryObject[], QueryObject>)EntityQuery.QueryAND
			: EntityQuery.QueryOR;

		Assert.Throws<ArgumentException>(() => factory(new QueryObject[] { EntityQuery.QueryEQ("a", 1), null! }));
	}

	#endregion

	#region <--- Specialized queries --->

	[Fact]
	public void QueryRegex_WithoutOperator_DefaultsToCaseSensitive()
	{
		QueryObject result = EntityQuery.QueryRegex("name", "pattern");

		Assert.Equal(QueryType.REGEX, result.QueryType);
		Assert.Equal(QueryObjectRegexOperator.MatchCaseSensitive, result.RegexOperator);
	}

	[Fact]
	public void QueryRegex_WithOperator_UsesIt()
	{
		QueryObject result = EntityQuery.QueryRegex("name", "pattern", QueryObjectRegexOperator.MatchCaseInsensitive);

		Assert.Equal(QueryObjectRegexOperator.MatchCaseInsensitive, result.RegexOperator);
	}

	[Fact]
	public void QueryFTS_WithoutLanguage_LeavesLanguageNull()
	{
		QueryObject result = EntityQuery.QueryFTS("name", "search text");

		Assert.Equal(QueryType.FTS, result.QueryType);
		Assert.Null(result.FtsLanguage);
	}

	[Fact]
	public void QueryFTS_WithLanguage_UsesIt()
	{
		QueryObject result = EntityQuery.QueryFTS("name", "search text", "bulgarian");

		Assert.Equal("bulgarian", result.FtsLanguage);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void RelationQuery_WithoutDirection_DefaultsToOriginTarget(bool related)
	{
		QueryObject result = related
			? EntityQuery.Related("my_relation")
			: EntityQuery.NotRelated("my_relation");

		Assert.Equal(related ? QueryType.RELATED : QueryType.NOTRELATED, result.QueryType);
		Assert.Equal("my_relation", result.FieldName);
		Assert.Equal("origin-target", result.FieldValue);
	}

	[Fact]
	public void Related_WithDirection_StoresDirectionAsFieldValue()
	{
		QueryObject result = EntityQuery.Related("my_relation", "target-origin");

		Assert.Equal("target-origin", result.FieldValue);
	}

	#endregion

	#region <--- Sort --->

	[Theory]
	[InlineData("name", QuerySortType.Ascending)]
	[InlineData("created_on", QuerySortType.Descending)]
	public void QuerySortObject_Constructor_SetsFieldNameAndSortType(string fieldName, QuerySortType sortType)
	{
		QuerySortObject result = new QuerySortObject(fieldName, sortType);

		Assert.Equal(fieldName, result.FieldName);
		Assert.Equal(sortType, result.SortType);
	}

	#endregion
}