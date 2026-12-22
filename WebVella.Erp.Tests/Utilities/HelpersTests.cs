using WebVella.Erp.Api.Models;
using WebVella.Erp.Utilities;

namespace WebVella.Erp.Tests.Utilities;

public class HelpersTests
{
	#region <--- GetAllCurrency --->

	[Fact]
	public void GetAllCurrency_ReturnsANonEmptyList()
	{
		List<Currency> result = Helpers.GetAllCurrency();

		Assert.NotEmpty(result);
	}

	[Fact]
	public void GetAllCurrency_IsOrderedByPriorityAscending()
	{
		List<Currency> result = Helpers.GetAllCurrency();

		Assert.True(result.Select(x => x.Priority).SequenceEqual(result.Select(x => x.Priority).OrderBy(x => x)));
	}

	[Fact]
	public void GetAllCurrency_EveryEntryHasAnIsoCodeAndAName()
	{
		List<Currency> result = Helpers.GetAllCurrency();

		Assert.All(result, currency =>
		{
			Assert.False(string.IsNullOrWhiteSpace(currency.IsoCode));
			Assert.False(string.IsNullOrWhiteSpace(currency.Name));
		});
	}

	[Fact]
	public void GetAllCurrency_ReturnsANewListEachCall()
	{
		List<Currency> first = Helpers.GetAllCurrency();
		List<Currency> second = Helpers.GetAllCurrency();

		Assert.NotSame(first, second);
		Assert.Equal(first.Select(x => x.IsoCode), second.Select(x => x.IsoCode));
	}

	#endregion

	#region <--- GetCurrency --->

	[Theory]
	[InlineData("usd")]
	[InlineData("USD")]
	[InlineData("UsD")]
	public void GetCurrency_MatchesTheIsoCodeCaseInsensitively(string code)
	{
		Currency? result = Helpers.GetCurrency(code);

		Assert.NotNull(result);
		Assert.Equal("USD", result.IsoCode);
	}

	[Fact]
	public void GetCurrency_UnknownCode_ReturnsNull()
	{
		Assert.Null(Helpers.GetCurrency("not_a_currency"));
	}

	[Fact]
	public void GetCurrency_EmptyCode_ReturnsNull()
	{
		Assert.Null(Helpers.GetCurrency(""));
	}

	#endregion

	#region <--- FixDoubleDollarSignProblem --->

	[Fact]
	public void FixDoubleDollarSignProblem_WithoutEscapedKeys_ReturnsTheRecordUnchanged()
	{
		EntityRecord record = new EntityRecord { ["title"] = "Dune" };

		EntityRecord result = Helpers.FixDoubleDollarSignProblem(record);

		Assert.Same(record, result);
		Assert.Equal("Dune", result["title"]);
		Assert.Single(result.Properties);
	}

	[Fact]
	public void FixDoubleDollarSignProblem_RenamesTheAngularEscapedKey()
	{
		EntityRecord record = new EntityRecord { ["_$title"] = "Dune" };

		Helpers.FixDoubleDollarSignProblem(record);

		Assert.Equal("Dune", record["$$title"]);
		Assert.False(record.Properties.ContainsKey("_$title"));
	}

	[Fact]
	public void FixDoubleDollarSignProblem_KeepsKeysThatDoNotStartWithTheEscapedPrefix()
	{
		EntityRecord record = new EntityRecord { ["title"] = "Dune", ["_title"] = "Arrakis" };

		Helpers.FixDoubleDollarSignProblem(record);

		Assert.Equal("Dune", record["title"]);
		Assert.Equal("Arrakis", record["_title"]);
	}

	[Fact]
	public void FixDoubleDollarSignProblem_RenamesEveryEscapedKey()
	{
		EntityRecord record = new EntityRecord { ["_$title"] = "Dune", ["_$author"] = "Herbert" };

		Helpers.FixDoubleDollarSignProblem(record);

		Assert.Equal("Dune", record["$$title"]);
		Assert.Equal("Herbert", record["$$author"]);
		Assert.Equal(2, record.Properties.Count);
	}

	[Fact]
	public void FixDoubleDollarSignProblem_OnAnEmptyRecord_ReturnsTheSameEmptyRecord()
	{
		EntityRecord record = new EntityRecord();

		EntityRecord result = Helpers.FixDoubleDollarSignProblem(record);

		Assert.Same(record, result);
		Assert.Empty(result.Properties);
	}

	#endregion
}