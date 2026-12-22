using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WebVella.Erp.Api.Models;
using WebVella.Erp.Web.Models;
using WebVella.Erp.Web.Utils;

namespace WebVella.Erp.Web.Tests.Utils;

/// <summary>
/// Covers the parts of <see cref="PageUtils"/> that can run without a database: the query string
/// readers, the URL and description builders, the action and tag generators and the container node
/// weight recalculation.
/// </summary>
public class PageUtilsTests
{
	#region <--- GetListQueryParams --->

	[Fact]
	public void GetListQueryParams_NoQuery_ReturnsTheDefaults()
	{
		PageUtils.GetListQueryParams(Context("", ""), out int pager, out string sortBy, out QuerySortType order);

		Assert.Equal(1, pager);
		Assert.Equal("", sortBy);
		Assert.Equal(QuerySortType.Ascending, order);
	}

	[Theory]
	[InlineData("page=3", 3)]
	[InlineData("page=1", 1)]
	[InlineData("page=99", 99)]
	public void GetListQueryParams_PositivePage_IsUsed(string query, int expected)
	{
		PageUtils.GetListQueryParams(Context("", query), out int pager, out _, out _);

		Assert.Equal(expected, pager);
	}

	[Theory]
	[InlineData("page=0")]
	[InlineData("page=-5")]
	[InlineData("page=abc")]
	[InlineData("page=")]
	[InlineData("page=   ")]
	public void GetListQueryParams_PageThatIsNotAPositiveInteger_FallsBackToOne(string query)
	{
		// The value is only accepted when it parses and is greater than zero. Anything else,
		// including a negative number and a non numeric string, silently becomes page 1.
		PageUtils.GetListQueryParams(Context("", query), out int pager, out _, out _);

		Assert.Equal(1, pager);
	}

	[Fact]
	public void GetListQueryParams_SortBy_IsLowerCased()
	{
		PageUtils.GetListQueryParams(Context("", "sortBy=Name"), out _, out string sortBy, out _);

		Assert.Equal("name", sortBy);
	}

	[Theory]
	[InlineData("sortOrder=desc", QuerySortType.Descending)]
	[InlineData("sortOrder=DESC", QuerySortType.Descending)]
	[InlineData("sortOrder=asc", QuerySortType.Ascending)]
	[InlineData("sortOrder=garbage", QuerySortType.Ascending)]
	[InlineData("sortOrder=", QuerySortType.Ascending)]
	public void GetListQueryParams_SortOrder_OnlyDescChangesTheDefault(string query, QuerySortType expected)
	{
		PageUtils.GetListQueryParams(Context("", query), out _, out _, out QuerySortType order);

		Assert.Equal(expected, order);
	}

	[Fact]
	public void GetListQueryParams_WithPrefix_ReadsThePrefixedKeys()
	{
		PageUtils.GetListQueryParams(
			Context("", "pre_page=7&pre_sortBy=Field&pre_sortOrder=desc"),
			out int pager, out string sortBy, out QuerySortType order,
			prefix: "pre_");

		Assert.Equal(7, pager);
		Assert.Equal("field", sortBy);
		Assert.Equal(QuerySortType.Descending, order);
	}

	[Fact]
	public void GetListQueryParams_WithCustomKeyNames_ReadsThoseKeys()
	{
		PageUtils.GetListQueryParams(
			Context("", "custom=9&by=Field&order=desc"),
			out int pager, out string sortBy, out QuerySortType order,
			pageQueryString: "custom", sortByQueryString: "by", sortOrderQueryString: "order");

		Assert.Equal(9, pager);
		Assert.Equal("field", sortBy);
		Assert.Equal(QuerySortType.Descending, order);
	}

	[Fact]
	public void GetListQueryParams_PrefixedKeyDoesNotMatchTheUnprefixedOne()
	{
		PageUtils.GetListQueryParams(
			Context("", "page=7"),
			out int pager, out _, out _,
			prefix: "pre_");

		Assert.Equal(1, pager);
	}

	#endregion

	#region <--- GetUrlQueryParamValue --->

	[Fact]
	public void GetUrlQueryParamValue_PresentKey_ReturnsItsValue()
	{
		Assert.Equal("value", PageUtils.GetUrlQueryParamValue(Context("", "key=value&other=2"), "key"));
	}

	[Fact]
	public void GetUrlQueryParamValue_MissingKey_ReturnsEmptyString()
	{
		Assert.Equal("", PageUtils.GetUrlQueryParamValue(Context("", "key=value"), "nope"));
	}

	[Fact]
	public void GetUrlQueryParamValue_EmptyValue_ReturnsEmptyString()
	{
		Assert.Equal("", PageUtils.GetUrlQueryParamValue(Context("", "key="), "key"));
	}

	#endregion

	#region <--- GetCurrentUrl --->

	[Fact]
	public void GetCurrentUrl_NoQuery_ReturnsThePathAlone()
	{
		Assert.Equal("/app/area", PageUtils.GetCurrentUrl(Context("/app/area", "")));
	}

	[Fact]
	public void GetCurrentUrl_WithQuery_AppendsIt()
	{
		Assert.Equal("/app/area?a=1&b=2", PageUtils.GetCurrentUrl(Context("/app/area", "?a=1&b=2")));
	}

	[Fact]
	public void GetCurrentUrl_ReturnUrlIsStripped()
	{
		// returnUrl is a navigation hint for the login page, not part of the location being
		// described, so it is removed before the url is built.
		Assert.Equal("/app/area?a=1", PageUtils.GetCurrentUrl(Context("/app/area", "?returnUrl=%2Fhome&a=1")));
	}

	[Fact]
	public void GetCurrentUrl_OnlyReturnUrl_ReturnsThePathWithoutAQuestionMark()
	{
		Assert.Equal("/app/area", PageUtils.GetCurrentUrl(Context("/app/area", "?returnUrl=%2Fhome")));
	}

	[Fact]
	public void GetCurrentUrl_EmptyReturnUrl_IsAlsoStripped()
	{
		Assert.Equal("/app/area", PageUtils.GetCurrentUrl(Context("/app/area", "?returnUrl=")));
	}

	#endregion

	#region <--- GetPageFiltersFromQuery --->

	[Fact]
	public void GetPageFiltersFromQuery_NoFilterKeys_ReturnsAnEmptyList()
	{
		Assert.Empty(PageUtils.GetPageFiltersFromQuery(Context("", "page=2&sortBy=name")));
	}

	[Fact]
	public void GetPageFiltersFromQuery_ValueKey_BuildsAFilter()
	{
		List<Filter> filters = PageUtils.GetPageFiltersFromQuery(Context("", "?q_Name_v=abc"));

		Single(filters);
		Assert.Equal("Name", filters[0].Name);
		Assert.Equal("", filters[0].Prefix);
		Assert.Equal("abc", filters[0].Value);
		Assert.Null(filters[0].Value2);
		Assert.Equal(FilterType.Undefined, filters[0].Type);
	}

	[Fact]
	public void GetPageFiltersFromQuery_TypeKey_SetsTheFilterType()
	{
		List<Filter> filters = PageUtils.GetPageFiltersFromQuery(Context("", "?q_Name_v=abc&q_Name_t=CONTAINS"));

		Assert.Equal(FilterType.CONTAINS, Single(filters).Type);
	}

	[Fact]
	public void GetPageFiltersFromQuery_TypeKeyWithAnUnknownValue_LeavesTheTypeUndefined()
	{
		List<Filter> filters = PageUtils.GetPageFiltersFromQuery(Context("", "?q_Name_v=abc&q_Name_t=NOT_A_TYPE"));

		Assert.Equal(FilterType.Undefined, Single(filters).Type);
	}

	[Fact]
	public void GetPageFiltersFromQuery_Value2Key_SetsTheSecondValue()
	{
		List<Filter> filters = PageUtils.GetPageFiltersFromQuery(
			Context("", "?q_Name_v=a&q_Name_v2=b&q_Name_t=BETWEEN"));

		Filter filter = Single(filters);
		Assert.Equal("a", filter.Value);
		Assert.Equal("b", filter.Value2);
		Assert.Equal(FilterType.BETWEEN, filter.Type);
	}

	[Fact]
	public void GetPageFiltersFromQuery_EmptyValue_IsSkipped()
	{
		// A filter key with no value is dropped entirely rather than producing an empty filter.
		Assert.Empty(PageUtils.GetPageFiltersFromQuery(Context("", "?q_Name_v=")));
	}

	[Fact]
	public void GetPageFiltersFromQuery_TypeKeyWithoutAValueKey_IsSkipped()
	{
		Assert.Empty(PageUtils.GetPageFiltersFromQuery(Context("", "?q_Name_t=CONTAINS")));
	}

	[Fact]
	public void GetPageFiltersFromQuery_Value2KeyWithoutAValueKey_IsSkipped()
	{
		Assert.Empty(PageUtils.GetPageFiltersFromQuery(Context("", "?q_Name_v2=b")));
	}

	[Fact]
	public void GetPageFiltersFromQuery_UnrelatedKeys_AreIgnored()
	{
		List<Filter> filters = PageUtils.GetPageFiltersFromQuery(Context("", "?q_Name_v=abc&other=1&page=2"));

		Single(filters);
		Assert.Equal("Name", filters[0].Name);
	}

	[Fact]
	public void GetPageFiltersFromQuery_PrefixedKey_RecordsThePrefixWithItsTrailingSeparator()
	{
		// The prefix is everything before "q_" in the key, trailing separator included, so it comes
		// back as "prefix_" rather than "prefix".
		List<Filter> filters = PageUtils.GetPageFiltersFromQuery(Context("", "?prefix_q_Name_v=abc"));

		Filter filter = Single(filters);
		Assert.Equal("prefix_", filter.Prefix);
		Assert.Equal("Name", filter.Name);
	}

	[Fact]
	public void GetPageFiltersFromQuery_MultipleFilterKeys_ReturnsOneFilterEach()
	{
		List<Filter> filters = PageUtils.GetPageFiltersFromQuery(
			Context("", "?q_Name_v=abc&q_Age_v=10&q_Age_v2=20&q_Age_t=BETWEEN"));

		Assert.Equal(2, filters.Count);
		Assert.Contains(filters, f => f.Name == "Name" && f.Type == FilterType.Undefined);
		Assert.Contains(filters, f => f.Name == "Age" && f.Type == FilterType.BETWEEN && f.Value2 == "20");
	}

	#endregion

	#region <--- GenerateListPageDescription --->

	[Fact]
	public void GenerateListPageDescription_NullContext_ReturnsEmptyString()
	{
		Assert.Equal("", PageUtils.GenerateListPageDescription(null, "", 0));
	}

	[Theory]
	[InlineData(0, "0 records")]
	[InlineData(1, "1 record")]
	[InlineData(5, "5 records")]
	[InlineData(100, "100 records")]
	public void GenerateListPageDescription_OnlyACount_ReturnsTheSingularOrPluralCount(long totalCount, string expected)
	{
		Assert.Equal(expected, PageUtils.GenerateListPageDescription(Context("", ""), "", totalCount));
	}

	[Fact]
	public void GenerateListPageDescription_WithSortBy_WrapsBothPartsInAList()
	{
		string result = PageUtils.GenerateListPageDescription(Context("", "?sortBy=Name"), "", 5);

		Assert.Equal(
			"<ul class=\"list-inline\">" +
			"<li class=\"list-inline-item\">5 records</li>" +
			"<li class=\"list-inline-item\"><strong>sorted by</strong> Name</li>" +
			"</ul>",
			result);
	}

	[Fact]
	public void GenerateListPageDescription_SingleRecordWithSortBy_DropsTheSpaceAfterTheLabel()
	{
		// The singular branch builds "<strong>sorted by</strong>" with no trailing space, so the
		// field name is glued to the closing tag. The plural branch keeps its space.
		string result = PageUtils.GenerateListPageDescription(Context("", "?sortBy=Name"), "", 1);

		Assert.Contains("<strong>sorted by</strong>Name</li>", result);
	}

	[Fact]
	public void GenerateListPageDescription_WithAFilter_ListsTheFilterName()
	{
		string result = PageUtils.GenerateListPageDescription(Context("", "?q_Name_v=abc"), "", 5);

		Assert.Contains("<strong>filtered by</strong> Name", result);
	}

	[Fact]
	public void GenerateListPageDescription_WithSortByAndFilter_ListsBothInOrder()
	{
		string result = PageUtils.GenerateListPageDescription(
			Context("", "?sortBy=Name&q_Age_v=10"), "", 5);

		int sortIndex = result.IndexOf("sorted by", StringComparison.Ordinal);
		int filterIndex = result.IndexOf("filtered by", StringComparison.Ordinal);

		Assert.True(sortIndex >= 0);
		Assert.True(filterIndex > sortIndex);
	}

	[Fact]
	public void GenerateListPageDescription_WithPrefix_ReadsThePrefixedSortKey()
	{
		string result = PageUtils.GenerateListPageDescription(Context("", "?pre_sortBy=Name"), "pre_", 5);

		Assert.Contains("<strong>sorted by</strong> Name", result);
	}

	#endregion

	#region <--- GenerateSitemapNodeUrl --->

	[Fact]
	public void GenerateSitemapNodeUrl_EntityList_ReturnsTheListUrl()
	{
		SitemapNode node = new() { Name = "customers", Type = SitemapNodeType.EntityList };

		Assert.Equal("/myapp/myarea/customers/l", PageUtils.GenerateSitemapNodeUrl(node, Area(), App()));
	}

	[Fact]
	public void GenerateSitemapNodeUrl_ApplicationPage_ReturnsTheApplicationUrl()
	{
		SitemapNode node = new() { Name = "reports", Type = SitemapNodeType.ApplicationPage };

		Assert.Equal("/myapp/myarea/reports/a", PageUtils.GenerateSitemapNodeUrl(node, Area(), App()));
	}

	[Fact]
	public void GenerateSitemapNodeUrl_UrlNode_ReturnsItsHardcodedUrl()
	{
		SitemapNode node = new() { Name = "docs", Type = SitemapNodeType.Url, Url = "https://example.com" };

		Assert.Equal("https://example.com", PageUtils.GenerateSitemapNodeUrl(node, Area(), App()));
	}

	[Fact]
	public void GenerateSitemapNodeUrl_UrlNodeWithNoUrl_ReturnsEmptyString()
	{
		SitemapNode node = new() { Name = "docs", Type = SitemapNodeType.Url };

		Assert.Equal("", PageUtils.GenerateSitemapNodeUrl(node, Area(), App()));
	}

	[Fact]
	public void GenerateSitemapNodeUrl_UnhandledNodeType_ReturnsEmptyString()
	{
		SitemapNode node = new() { Name = "odd", Type = (SitemapNodeType)99 };

		Assert.Equal("", PageUtils.GenerateSitemapNodeUrl(node, Area(), App()));
	}

	#endregion

	#region <--- GetActionTemplate --->

	[Fact]
	public void GetActionTemplate_Cancel_UsesGoBackWhenThereIsNoReturnUrl()
	{
		string result = PageUtils.GetActionTemplate(PageUtilsActionType.Cancel);

		Assert.Equal("<a onclick='goBack();' class='btn btn-white btn-sm' title=''>Cancel</a>", result);
	}

	[Fact]
	public void GetActionTemplate_Cancel_UsesTheReturnUrlAsAHrefWhenGiven()
	{
		string result = PageUtils.GetActionTemplate(PageUtilsActionType.Cancel, returnUrl: "/home");

		Assert.Equal("<a href='/home' class='btn btn-white btn-sm' title=''>Cancel</a>", result);
	}

	[Fact]
	public void GetActionTemplate_Cancel_UsesTheGivenLabelAndClasses()
	{
		string result = PageUtils.GetActionTemplate(
			PageUtilsActionType.Cancel, label: "No thanks", btnClass: "btn btn-red", titleText: "leave");

		Assert.Equal("<a onclick='goBack();' class='btn btn-red' title='leave'>No thanks</a>", result);
	}

	[Fact]
	public void GetActionTemplate_SubmitForm_RendersASubmitButton()
	{
		string result = PageUtils.GetActionTemplate(PageUtilsActionType.SubmitForm, formId: "the-form");

		Assert.Equal(
			"<button type='submit' form='the-form' class='btn btn-blue btn-sm' title=''>" +
			"<span class='fa fa-save go-white'></span> Save</button>",
			result);
	}

	[Fact]
	public void GetActionTemplate_ConfirmAndSubmitForm_AddsAConfirmHandler()
	{
		string result = PageUtils.GetActionTemplate(PageUtilsActionType.ConfirmAndSubmitForm, formId: "f");

		Assert.Contains("onclick='if(confirm(\"Are you sure?\")) {return true;} else {return false;}'", result);
		Assert.Contains("type='submit'", result);
	}

	[Fact]
	public void GetActionTemplate_Disabled_RendersADisabledButton()
	{
		string result = PageUtils.GetActionTemplate(PageUtilsActionType.Disabled);

		Assert.Equal(
			"<button type='button' disabled class='btn btn-white btn-sm disabled' title=''>" +
			"<span class='fa fa-fw fa-lock'></span> Locked</button>",
			result);
	}

	[Fact]
	public void GetActionTemplate_UnhandledType_ReturnsEmptyString()
	{
		Assert.Equal("", PageUtils.GetActionTemplate((PageUtilsActionType)99));
	}

	#endregion

	#region <--- GetAjaxPageBodyNode --->

	[Fact]
	public void GetAjaxPageBodyNode_SetsTheComponentOptionsAndPage()
	{
		Guid pageId = Guid.NewGuid();

		PageBodyNode node = PageUtils.GetAjaxPageBodyNode("PcGrid", pageId, "{\"a\":1}");

		Assert.Equal("PcGrid", node.ComponentName);
		Assert.Equal(pageId, node.PageId);
		Assert.Equal("{\"a\":1}", node.Options);
	}

	[Fact]
	public void GetAjaxPageBodyNode_AlwaysUsesAnEmptyId()
	{
		// An ajax node is not stored, so it has no identity of its own.
		PageBodyNode node = PageUtils.GetAjaxPageBodyNode("PcGrid", Guid.NewGuid(), "");

		Assert.Equal(Guid.Empty, node.Id);
	}

	#endregion

	#region <--- RecalculateContainerNodeWeights --->

	[Fact]
	public void RecalculateContainerNodeWeights_MovedNodeAlreadyInPlace_OnlyReportsTheMovedNode()
	{
		List<PageBodyNode> nodes = Weights(1, 2, 3);
		Guid movedId = nodes[2].Id;

		List<PageBodyNode> result = PageUtils.RecalculateContainerNodeWeights(nodes, out List<Guid> updated, movedId);

		Assert.Equal(new[] { 1, 2, 3 }, result.Select(n => n.Weight).ToArray());
		Assert.Equal(new[] { movedId }, updated);
	}

	[Fact]
	public void RecalculateContainerNodeWeights_MovedNodeAtTheEnd_RenumbersEveryone()
	{
		List<PageBodyNode> nodes = Weights(1, 2, 3);
		nodes[0].Weight = 3;
		Guid movedId = nodes[0].Id;

		List<PageBodyNode> result = PageUtils.RecalculateContainerNodeWeights(nodes, out List<Guid> updated, movedId);

		Assert.Equal(new[] { 1, 2, 3 }, result.Select(n => n.Weight).ToArray());
		Assert.Equal(3, updated.Count);
	}

	[Fact]
	public void RecalculateContainerNodeWeights_MovedNodeIsAlwaysReported()
	{
		// The moved node is added to the update list before any weight comparison runs, so it is
		// reported even when its weight did not change.
		List<PageBodyNode> nodes = Weights(1, 2, 3);

		PageUtils.RecalculateContainerNodeWeights(nodes, out List<Guid> updated, nodes[0].Id);

		Assert.Contains(nodes[0].Id, updated);
	}

	[Fact]
	public void RecalculateContainerNodeWeights_ContainersAreNumberedIndependently()
	{
		List<PageBodyNode> nodes = new()
		{
			new() { Id = Guid.NewGuid(), Weight = 1, ContainerId = "c1" },
			new() { Id = Guid.NewGuid(), Weight = 2, ContainerId = "c1" },
			new() { Id = Guid.NewGuid(), Weight = 3, ContainerId = "c1" },
			new() { Id = Guid.NewGuid(), Weight = 1, ContainerId = "c2" },
			new() { Id = Guid.NewGuid(), Weight = 2, ContainerId = "c2" },
		};

		List<PageBodyNode> result = PageUtils.RecalculateContainerNodeWeights(nodes, out _, nodes[2].Id);

		// Each parent plus container pair is its own sequence. If the numbering ran across containers
		// the second one would start at 4 instead of 1.
		Assert.Equal(
			new[] { 1, 2 },
			result.Where(n => n.ContainerId == "c2").Select(n => n.Weight).OrderBy(w => w).ToArray());
	}

	[Fact]
	public void RecalculateContainerNodeWeights_WeightBeyondTheContainer_LandsTheNodeLast()
	{
		// The weight is clamped to the end of the container once the moved node has been taken out of
		// it, so a weight past the end moves the node to the last position instead of throwing.
		List<PageBodyNode> nodes = new()
		{
			new() { Id = Guid.NewGuid(), Weight = 1, ContainerId = "c1" },
			new() { Id = Guid.NewGuid(), Weight = 2, ContainerId = "c1" },
			new() { Id = Guid.NewGuid(), Weight = 10, ContainerId = "c1" },
		};
		Guid movedId = nodes[2].Id;

		List<PageBodyNode> result = PageUtils.RecalculateContainerNodeWeights(nodes, out _, movedId);

		Assert.Equal(3, result.Count);
		Assert.Equal(movedId, result[2].Id);
		Assert.Equal(new[] { 1, 2, 3 }, result.Select(n => n.Weight).ToArray());
	}

	[Fact]
	public void RecalculateContainerNodeWeights_NegativeWeight_LandsTheNodeFirst()
	{
		// The clamp runs at zero as well as at the end, so a weight the caller computed below one
		// still produces a move rather than an ArgumentOutOfRangeException.
		List<PageBodyNode> nodes = new()
		{
			new() { Id = Guid.NewGuid(), Weight = 1, ContainerId = "c1" },
			new() { Id = Guid.NewGuid(), Weight = 2, ContainerId = "c1" },
			new() { Id = Guid.NewGuid(), Weight = 0, ContainerId = "c1" },
		};
		Guid movedId = nodes[2].Id;

		List<PageBodyNode> result = PageUtils.RecalculateContainerNodeWeights(nodes, out _, movedId);

		Assert.Equal(movedId, result[0].Id);
		Assert.Equal(new[] { 1, 2, 3 }, result.Select(n => n.Weight).ToArray());
	}

	[Fact]
	public void RecalculateContainerNodeWeights_MovedNodeIsAloneInItsContainer_KeepsItAtWeightOne()
	{
		// An empty container clamps every weight to index zero, which is the only position it has.
		List<PageBodyNode> nodes = new()
		{
			new() { Id = Guid.NewGuid(), Weight = 5, ContainerId = "c1" },
			new() { Id = Guid.NewGuid(), Weight = 5, ContainerId = "c2" },
		};

		List<PageBodyNode> result = PageUtils.RecalculateContainerNodeWeights(nodes, out _, nodes[0].Id);

		PageBodyNode moved = Single(result.Where(n => n.ContainerId == "c1").ToList());
		Assert.Equal(1, moved.Weight);
	}

	[Fact]
	public void RecalculateContainerNodeWeights_MovedNodeIsNotInTheList_Throws()
	{
		Exception exception = Assert.Throws<Exception>(
			() => PageUtils.RecalculateContainerNodeWeights(Weights(1, 2), out _, Guid.NewGuid()));

		Assert.Contains("Moved node is not found for id", exception.Message);
	}

	[Fact]
	public void RecalculateContainerNodeWeights_NullList_ThrowsArgumentNullException()
	{
		ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
			() => PageUtils.RecalculateContainerNodeWeights(null!, out _, Guid.NewGuid()));

		Assert.Equal("source", exception.ParamName);
	}

	[Fact]
	public void RecalculateContainerNodeWeights_EmptyList_Throws()
	{
		Assert.Throws<Exception>(
			() => PageUtils.RecalculateContainerNodeWeights(new List<PageBodyNode>(), out _, Guid.NewGuid()));
	}

	#endregion

	#region <--- ConvertStringToJObject --->

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData("{}")]
	[InlineData("\"{}\"")]
	public void ConvertStringToJObject_EmptyLikeInput_ReturnsAnEmptyObject(string? input)
	{
		JObject result = PageUtils.ConvertStringToJObject(input!);

		Assert.NotNull(result);
		Assert.Empty(result.Properties());
	}

	[Fact]
	public void ConvertStringToJObject_JsonObject_ParsesIt()
	{
		JObject result = PageUtils.ConvertStringToJObject("{\"a\":1,\"b\":\"two\"}");

		Assert.Equal(1, result["a"]!.Value<int>());
		Assert.Equal("two", result["b"]!.Value<string>());
	}

	[Fact]
	public void ConvertStringToJObject_MalformedInput_ThrowsJsonReaderException()
	{
		Assert.Throws<JsonReaderException>(() => PageUtils.ConvertStringToJObject("not json"));
	}

	[Fact]
	public void ConvertStringToJObject_JsonArray_ThrowsJsonSerializationException()
	{
		// The target type is JObject, so a json array cannot be deserialized into it.
		Assert.Throws<JsonSerializationException>(() => PageUtils.ConvertStringToJObject("[1,2]"));
	}

	#endregion

	#region <--- GetDataSourceIconBadge --->

	[Fact]
	public void GetDataSourceIconBadge_Database_ReturnsTheDatabaseBadge()
	{
		Assert.Equal(
			"<div class='badge badge-pill' style='font-size:18px;color:#9C27B0;'><span class='fas fa-fw fa-database'></span></div>",
			PageUtils.GetDataSourceIconBadge(DataSourceType.DATABASE));
	}

	[Fact]
	public void GetDataSourceIconBadge_Code_ReturnsTheCodeBadge()
	{
		Assert.Equal(
			"<div class='badge badge-pill' style='font-size:18px;color:#E91E63;'><span class='fas fa-fw fa-code'></span></div>",
			PageUtils.GetDataSourceIconBadge(DataSourceType.CODE));
	}

	[Fact]
	public void GetDataSourceIconBadge_UnhandledType_ReturnsEmptyString()
	{
		Assert.Equal("", PageUtils.GetDataSourceIconBadge((DataSourceType)99));
	}

	#endregion

	#region <--- GenerateTagsFromObject: script --->

	[Fact]
	public void GenerateScriptTag_ExternalResource_RendersSrcAndType()
	{
		ScriptTagInclude tag = new() { Src = "/js/app.js" };

		Assert.Equal("<script src=\"/js/app.js\" type=\"text/javascript\" ></script>",
			PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateScriptTag_ExternalResourceWithCacheBreaker_AppendsItToTheSrc()
	{
		ScriptTagInclude tag = new() { Src = "/js/app.js", CacheBreaker = "v3" };

		Assert.Equal("<script src=\"/js/app.js?cb=v3\" type=\"text/javascript\" ></script>",
			PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateScriptTag_Nomodule_ReplacesTheTypeAttribute()
	{
		ScriptTagInclude tag = new() { Src = "/js/legacy.js", IsNomodule = true };

		Assert.Equal("<script src=\"/js/legacy.js\" nomodule ></script>",
			PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateScriptTag_InlineContent_RendersTheContentBetweenTheTags()
	{
		ScriptTagInclude tag = new() { InlineContent = "var x = 1;" };

		Assert.Equal("<script type=\"text/javascript\" >var x = 1;</script>",
			PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateScriptTag_InlineContentIsNotEscaped()
	{
		// The content is written straight into the markup, so a closing script tag inside it would
		// end the element early.
		ScriptTagInclude tag = new() { InlineContent = "</script><script>alert(1)</script>" };

		string result = PageUtils.GenerateTagsFromObject(tag);

		Assert.Contains("</script><script>alert(1)</script>", result);
	}

	[Fact]
	public void GenerateScriptTag_InlineIgnoresTheCacheBreaker()
	{
		// Only the external branch reads CacheBreaker.
		ScriptTagInclude tag = new() { InlineContent = "var x = 1;", CacheBreaker = "v3" };

		Assert.DoesNotContain("cb=", PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateScriptTag_DeferAsyncCharsetCrossOriginAndIntegrity_AreNeverEmitted()
	{
		// The model declares these attributes but the generator does not read any of them.
		ScriptTagInclude tag = new()
		{
			Src = "/js/app.js",
			Defer = true,
			Async = true,
			Charset = "utf-8",
			CrossOrigin = CrossOriginType.Anonymous,
			Integrity = "sha256-abc"
		};

		string result = PageUtils.GenerateTagsFromObject(tag);

		Assert.DoesNotContain("defer", result);
		Assert.DoesNotContain("async", result);
		Assert.DoesNotContain("charset", result);
		Assert.DoesNotContain("crossorigin", result);
		Assert.DoesNotContain("integrity", result);
	}

	#endregion

	#region <--- GenerateTagsFromObject: link --->

	[Fact]
	public void GenerateLinkTag_ExternalResource_RendersHrefRelAndType()
	{
		LinkTagInclude tag = new() { Href = "/css/app.css" };

		Assert.Equal("<link href=\"/css/app.css\" rel=\"stylesheet\" type=\"text/css\" />",
			PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateLinkTag_ExternalResourceWithCacheBreaker_AppendsItToTheHref()
	{
		LinkTagInclude tag = new() { Href = "/css/app.css", CacheBreaker = "v3" };

		Assert.Equal("<link href=\"/css/app.css?cb=v3\" rel=\"stylesheet\" type=\"text/css\" />",
			PageUtils.GenerateTagsFromObject(tag));
	}

	[Theory]
	[InlineData(RelType.Alternate, "rel=\"alternate\"")]
	[InlineData(RelType.Author, "rel=\"author\"")]
	[InlineData(RelType.DnsPrefetch, "rel=\"dns-prefetch\"")]
	[InlineData(RelType.Help, "rel=\"help\"")]
	[InlineData(RelType.Icon, "rel=\"icon\"")]
	[InlineData(RelType.License, "rel=\"license\"")]
	[InlineData(RelType.Next, "rel=\"next\"")]
	[InlineData(RelType.Pingback, "rel=\"pingback\"")]
	[InlineData(RelType.Preconnect, "rel=\"preconnect\"")]
	[InlineData(RelType.Prefetch, "rel=\"prefetch\"")]
	[InlineData(RelType.Preload, "rel=\"preload\"")]
	[InlineData(RelType.Prerender, "rel=\"prerender\"")]
	[InlineData(RelType.Prev, "rel=\"prev\"")]
	[InlineData(RelType.Search, "rel=\"search\"")]
	[InlineData(RelType.Stylesheet, "rel=\"stylesheet\"")]
	public void GenerateLinkTag_EveryRelType_RendersItsKebabCaseName(RelType rel, string expected)
	{
		LinkTagInclude tag = new() { Href = "/x", Rel = rel };

		Assert.Contains(expected, PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateLinkTag_CrossOriginNone_AddsNoAttribute()
	{
		LinkTagInclude tag = new() { Href = "/x", CrossOrigin = CrossOriginType.None };

		Assert.DoesNotContain("crossorigin", PageUtils.GenerateTagsFromObject(tag));
	}

	[Theory]
	[InlineData(CrossOriginType.Anonymous, "crossorigin=\"anonymous\"")]
	[InlineData(CrossOriginType.UseCredentials, "crossorigin=\"use-credentials\"")]
	public void GenerateLinkTag_CrossOrigin_AddsTheAttribute(CrossOriginType crossOrigin, string expected)
	{
		LinkTagInclude tag = new() { Href = "/x", CrossOrigin = crossOrigin };

		Assert.Contains(expected, PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateLinkTag_Integrity_AddsTheAttribute()
	{
		LinkTagInclude tag = new() { Href = "/x", Integrity = "sha256-abc" };

		Assert.Contains("integrity=\"sha256-abc\"", PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateLinkTag_InlineContent_RendersAStyleElement()
	{
		LinkTagInclude tag = new() { InlineContent = "body { margin: 0; }" };

		Assert.Equal("<style>body { margin: 0; }</style>", PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateLinkTag_HrefLangSizesMediaAndCharset_AreNeverEmitted()
	{
		LinkTagInclude tag = new()
		{
			Href = "/x",
			HrefLang = "en",
			Sizes = "16x16",
			Media = "screen",
			Charset = "utf-8"
		};

		string result = PageUtils.GenerateTagsFromObject(tag);

		Assert.DoesNotContain("hreflang", result);
		Assert.DoesNotContain("sizes", result);
		Assert.DoesNotContain("media", result);
		Assert.DoesNotContain("charset", result);
	}

	#endregion

	#region <--- GenerateTagsFromObject: meta --->

	[Fact]
	public void GenerateMetaTag_NothingSet_RendersAnEmptyMetaTag()
	{
		Assert.Equal("<meta  >", PageUtils.GenerateTagsFromObject(new MetaTagInclude()));
	}

	[Fact]
	public void GenerateMetaTag_NameOnly_RendersTheNameAttribute()
	{
		MetaTagInclude tag = new() { Name = "description" };

		Assert.Equal("<meta name=\"description\" >", PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateMetaTag_NameAndContent_RendersBothInOrder()
	{
		MetaTagInclude tag = new() { Name = "description", Content = "hello" };

		Assert.Equal("<meta name=\"description\" content=\"hello\" >", PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateMetaTag_AllFourAttributes_RendersThemInOrder()
	{
		MetaTagInclude tag = new()
		{
			Name = "n",
			Content = "c",
			Property = "p",
			Charset = "utf-8"
		};

		Assert.Equal("<meta name=\"n\" content=\"c\" property=\"p\" charset=\"utf-8\" >",
			PageUtils.GenerateTagsFromObject(tag));
	}

	[Fact]
	public void GenerateMetaTag_ContentIsNotEscaped()
	{
		MetaTagInclude tag = new() { Name = "description", Content = "\"><script>alert(1)</script>" };

		string result = PageUtils.GenerateTagsFromObject(tag);

		Assert.Contains("\"><script>alert(1)</script>", result);
	}

	#endregion

	#region <--- Helpers --->

	private static HttpContext Context(string path, string query)
	{
		DefaultHttpContext context = new();
		context.Request.Path = path;
		context.Request.QueryString = string.IsNullOrEmpty(query)
			? QueryString.Empty
			: new QueryString(query.StartsWith("?") ? query : "?" + query);
		return context;
	}

	private static List<PageBodyNode> Weights(params int[] weights)
	{
		return weights.Select(w => new PageBodyNode { Id = Guid.NewGuid(), Weight = w }).ToList();
	}

	private static SitemapArea Area() => new() { Name = "myarea" };

	private static App App() => new() { Name = "myapp" };

	private static T Single<T>(List<T> items)
	{
		Assert.Single(items);
		return items[0];
	}

	#endregion
}