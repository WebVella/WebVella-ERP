using WebVella.Erp.Api;
using WebVella.Erp.Api.Models;
using WebVella.Erp.Utilities;

namespace WebVella.Erp.Tests.Api.Models.Mapping;

[Collection(MappingTestCollection.Name)]
public class CurrencyMappingTests : MappingTestBase
{
	#region <--- Helpers.GetAllCurrencyType --->

	[Fact]
	public void GetAllCurrencyType_MapsEveryCurrency()
	{
		List<Currency> currencies = Helpers.GetAllCurrency();
		List<CurrencyType> result = Helpers.GetAllCurrencyType();

		Assert.Equal(currencies.Count, result.Count);
	}

	[Fact]
	public void GetAllCurrencyType_KeepsTheSourceOrder()
	{
		List<Currency> currencies = Helpers.GetAllCurrency();
		List<CurrencyType> result = Helpers.GetAllCurrencyType();

		Assert.Equal(currencies.Select(x => x.IsoCode.ToUpperInvariant()), result.Select(x => x.Code));
	}

	[Fact]
	public void GetCurrencyType_UnknownCode_ReturnsNull()
	{
		Assert.Null(Helpers.GetCurrencyType("not_a_currency"));
	}

	#endregion

	#region <--- Currency -> CurrencyType --->

	[Fact]
	public void GetCurrencyType_KnownCode_UsesTheUpperCaseIsoCode()
	{
		CurrencyType result = Helpers.GetCurrencyType("jpy")!;

		Assert.Equal("JPY", result.Code);
	}

	[Fact]
	public void GetCurrencyType_LowerCaseCode_IsResolvedCaseInsensitively()
	{
		CurrencyType lower = Helpers.GetCurrencyType("usd")!;
		CurrencyType upper = Helpers.GetCurrencyType("USD")!;

		Assert.Equal(upper.Code, lower.Code);
	}

	[Fact]
	public void GetCurrencyType_CopiesTheNameIntoBothNameAndNamePlural()
	{
		CurrencyType result = Helpers.GetCurrencyType("jpy")!;

		Assert.Equal("Japanese Yen", result.Name);
		Assert.Equal(result.Name, result.NamePlural);
	}

	[Fact]
	public void GetCurrencyType_CopiesTheNativeSymbol()
	{
		CurrencyType result = Helpers.GetCurrencyType("jpy")!;

		Assert.Equal("¥", result.SymbolNative);
	}

	[Fact]
	public void GetCurrencyType_WithAlternateSymbols_UsesTheFirstOneAsTheSymbol()
	{
		Currency currency = Helpers.GetAllCurrency().First(x => x.AlternateSymbols.Count > 0);

		CurrencyType result = Helpers.GetCurrencyType(currency.IsoCode)!;

		Assert.Equal(currency.AlternateSymbols[0], result.Symbol);
	}

	[Fact]
	public void GetCurrencyType_WithoutAlternateSymbols_UsesTheIsoCodeAsTheSymbol()
	{
		Currency currency = Helpers.GetAllCurrency().First(x => x.AlternateSymbols.Count == 0);

		CurrencyType result = Helpers.GetCurrencyType(currency.IsoCode)!;

		Assert.Equal(currency.IsoCode.ToUpperInvariant(), result.Symbol);
	}

	[Theory]
	[InlineData(true, CurrencySymbolPlacement.Before)]
	[InlineData(false, CurrencySymbolPlacement.After)]
	public void GetCurrencyType_MapsSymbolFirstToTheSymbolPlacement(bool symbolFirst, CurrencySymbolPlacement expected)
	{
		Currency currency = Helpers.GetAllCurrency().First(x => x.SymbolFirst == symbolFirst);

		CurrencyType result = Helpers.GetCurrencyType(currency.IsoCode)!;

		Assert.Equal(expected, result.SymbolPlacement);
	}

	[Fact]
	public void GetCurrencyType_ThousandSubUnitToUnit_UsesThreeDecimalDigits()
	{
		Currency currency = Helpers.GetAllCurrency().First(x => x.SubUnitToUnit == 1000);

		CurrencyType result = Helpers.GetCurrencyType(currency.IsoCode)!;

		Assert.Equal(3, result.DecimalDigits);
	}

	[Fact]
	public void GetCurrencyType_OtherSubUnitToUnit_UsesTwoDecimalDigits()
	{
		Currency currency = Helpers.GetAllCurrency().First(x => x.SubUnitToUnit != 1000);

		CurrencyType result = Helpers.GetCurrencyType(currency.IsoCode)!;

		Assert.Equal(2, result.DecimalDigits);
	}

	[Fact]
	public void GetCurrencyType_RoundingIsAlwaysZero()
	{
		Assert.All(Helpers.GetAllCurrencyType(), currency => Assert.Equal(0, currency.Rounding));
	}

	[Fact]
	public void GetCurrencyType_JapaneseYen_MapsTheKnownValues()
	{
		CurrencyType result = Helpers.GetCurrencyType("jpy")!;

		Assert.Equal("JPY", result.Code);
		Assert.Equal("Japanese Yen", result.Name);
		Assert.Equal("¥", result.SymbolNative);
		Assert.Equal("円", result.Symbol);
		Assert.Equal(CurrencySymbolPlacement.Before, result.SymbolPlacement);
		Assert.Equal(2, result.DecimalDigits);
	}

	[Fact]
	public void GetCurrencyType_BahrainiDinar_MapsTheKnownValues()
	{
		CurrencyType result = Helpers.GetCurrencyType("bhd")!;

		Assert.Equal("BHD", result.Code);
		Assert.Equal("Bahraini Dinar", result.Name);
		Assert.Equal("BD", result.Symbol);
		Assert.Equal(CurrencySymbolPlacement.Before, result.SymbolPlacement);
		Assert.Equal(3, result.DecimalDigits);
	}

	#endregion
}