using WebVella.Erp.Api.Models;

namespace WebVella.Erp.Tests.Api.Models;

public class SearchModelTests
{
	#region <--- SearchQuery --->

	[Fact]
	public void SearchQuery_Defaults_ToACompactContainsQueryWithAFixedLimit()
	{
		SearchQuery query = new SearchQuery();

		Assert.Equal(SearchType.Contains, query.SearchType);
		Assert.Equal(SearchResultType.Compact, query.ResultType);
		Assert.Equal(string.Empty, query.Text);
		Assert.Equal(0, query.Skip);
		Assert.Equal(20, query.Limit);
	}

	[Fact]
	public void SearchQuery_Defaults_ToEmptyScopeLists()
	{
		SearchQuery query = new SearchQuery();

		Assert.NotNull(query.Entities);
		Assert.NotNull(query.Apps);
		Assert.NotNull(query.Records);
		Assert.Empty(query.Entities);
		Assert.Empty(query.Apps);
		Assert.Empty(query.Records);
	}

	[Fact]
	public void SearchQuery_SkipAndLimitAreNullable()
	{
		SearchQuery query = new SearchQuery { Skip = null, Limit = null };

		Assert.Null(query.Skip);
		Assert.Null(query.Limit);
	}

	#endregion

	#region <--- SearchResult --->

	[Fact]
	public void SearchResult_Defaults_ToAnEmptyResult()
	{
		SearchResult result = new SearchResult();

		Assert.Equal(Guid.Empty, result.Id);
		Assert.Equal(string.Empty, result.Content);
		Assert.Equal(string.Empty, result.StemContent);
		Assert.Equal(string.Empty, result.Snippet);
		Assert.Equal(string.Empty, result.Url);
		Assert.Equal(string.Empty, result.AuxData);
		Assert.Equal(default, result.Timestamp);
	}

	[Fact]
	public void SearchResult_Defaults_ToEmptyScopeLists()
	{
		SearchResult result = new SearchResult();

		Assert.NotNull(result.Entities);
		Assert.NotNull(result.Apps);
		Assert.NotNull(result.Records);
		Assert.Empty(result.Entities);
		Assert.Empty(result.Apps);
		Assert.Empty(result.Records);
	}

	#endregion

	#region <--- SearchResultList --->

	[Fact]
	public void SearchResultList_Defaults_ToATotalCountOfZero()
	{
		SearchResultList list = new SearchResultList();

		Assert.Equal(0, list.TotalCount);
		Assert.Empty(list);
	}

	[Fact]
	public void SearchResultList_IsAListOfSearchResults()
	{
		SearchResultList list = new SearchResultList { new SearchResult { Content = "dune" } };

		Assert.IsType<SearchResult>(Assert.Single(list));
		Assert.Equal("dune", list.First().Content);
	}

	#endregion
}