using WebVella.Erp.Api.Models;
using WebVella.Erp.Exceptions;
using WebVella.Erp.Web.Models;
using WebVella.Erp.Web.Utils;
using WebVella.TagHelpers.Models;

namespace WebVella.Erp.Web.Tests.Utils;

/// <summary>
/// Covers <see cref="ModelExtensions"/>, the helpers that turn models into the shapes the page
/// components and the tag helpers consume.
/// </summary>
public class ModelExtensionsTests
{
	#region <--- SanitizeHeaderValue --->

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	public void SanitizeHeaderValue_EmptyInput_ReturnsItUnchanged(string? input)
	{
		Assert.Equal(input, input.SanitizeHeaderValue());
	}

	[Fact]
	public void SanitizeHeaderValue_PrintableAscii_IsUnchanged()
	{
		Assert.Equal("Hello World", "Hello World".SanitizeHeaderValue());
		Assert.Equal("a b.c-d_e", "a b.c-d_e".SanitizeHeaderValue());
	}

	[Fact]
	public void SanitizeHeaderValue_ControlCharacters_AreRemoved()
	{
		// Tab, newline, carriage return, NUL and DEL are control characters and are stripped. A
		// header value that carries them would otherwise be a header injection vector.
		Assert.Equal("abcd", "a\tb\nc\rd".SanitizeHeaderValue());
		Assert.Equal("ab", "a\u0000b".SanitizeHeaderValue());
		Assert.Equal("ab", "a\u007Fb".SanitizeHeaderValue());
	}

	[Fact]
	public void SanitizeHeaderValue_NonAsciiCharacters_AreRemoved()
	{
		// The filter keeps only characters up to 127, so every accented or non latin character is
		// dropped rather than transcoded.
		Assert.Equal("caf", "café".SanitizeHeaderValue());
		Assert.Equal("OK cafm", "OK cafém".SanitizeHeaderValue());
	}

	[Fact]
	public void SanitizeHeaderValue_EntirelyNonAscii_ReturnsEmptyString()
	{
		Assert.Equal("", "éèê".SanitizeHeaderValue());
		Assert.Equal("", "日本語".SanitizeHeaderValue());
	}

	#endregion

	#region <--- GetLabel --->

	[Fact]
	public void GetLabel_EnumMemberWithSelectOptionAttribute_ReturnsItsLabel()
	{
		Assert.Equal("First label", LabelEnum.First.GetLabel());
	}

	[Fact]
	public void GetLabel_EnumMemberWithoutSelectOptionAttribute_ReturnsEmptyString()
	{
		Assert.Equal("", LabelEnum.Second.GetLabel());
		Assert.Equal("", LabelEnum.None.GetLabel());
	}

	[Theory]
	[InlineData(5)]
	[InlineData(0)]
	public void GetLabel_ValueThatIsNotAnEnum_ReturnsEmptyString(int value)
	{
		Assert.Equal("", value.GetLabel());
	}

	[Fact]
	public void GetLabel_StringValue_ReturnsEmptyString()
	{
		Assert.Equal("", "abc".GetLabel());
	}

	[Fact]
	public void GetLabel_NullValue_ReturnsEmptyString()
	{
		// The is Enum check is false for null, so the method never dereferences it.
		Assert.Equal("", ((string)null!).GetLabel());
	}

	[Fact]
	public void GetLabel_EnumValueOutsideTheDefinedMembers_ReturnsEmptyString()
	{
		// The value is not in Enum.GetValues, so the loop finds no match and the label stays empty.
		Assert.Equal("", ((LabelEnum)99).GetLabel());
	}

	[Fact]
	public void GetLabel_EnumWithLongUnderlyingType_ReturnsItsLabel()
	{
		// Enum.GetValues boxes each member with its declared underlying type, so unboxing straight
		// to int used to fail for an enum declared as ": long". The conversion now goes through
		// Convert.ToInt32, which handles any underlying type.
		Assert.Equal("Ten label", LongLabelEnum.Ten.GetLabel());
	}

	[Fact]
	public void GetLabel_EnumWithByteUnderlyingType_ReturnsItsLabel()
	{
		Assert.Equal("One label", ByteLabelEnum.One.GetLabel());
	}

	#endregion

	#region <--- GetEnumAsSelectOptions --->

	[Fact]
	public void GetEnumAsSelectOptions_OneOptionPerEnumMember()
	{
		List<SelectOption> options = ModelExtensions.GetEnumAsSelectOptions<LabelEnum>();

		Assert.Equal(3, options.Count);
	}

	[Fact]
	public void GetEnumAsSelectOptions_ValueIsTheIntegerNotTheMemberName()
	{
		// The option value is the numeric form of the member. A consumer that posts the value back
		// gets a number, not "First".
		List<SelectOption> options = ModelExtensions.GetEnumAsSelectOptions<LabelEnum>();

		Assert.Equal(new[] { "0", "1", "2" }, options.Select(o => o.Value).ToArray());
	}

	[Fact]
	public void GetEnumAsSelectOptions_MemberWithAttribute_CarriesLabelIconAndColor()
	{
		SelectOption option = ModelExtensions.GetEnumAsSelectOptions<LabelEnum>()
			.First(o => o.Value == "1");

		Assert.Equal("First label", option.Label);
		Assert.Equal("fas fa-flag", option.IconClass);
		Assert.Equal("red", option.Color);
	}

	[Fact]
	public void GetEnumAsSelectOptions_MemberWithoutAttribute_HasEmptyLabelIconAndColor()
	{
		SelectOption option = ModelExtensions.GetEnumAsSelectOptions<LabelEnum>()
			.First(o => o.Value == "2");

		Assert.Equal("", option.Label);
		Assert.Equal("", option.IconClass);
		Assert.Equal("", option.Color);
	}

	[Fact]
	public void GetEnumAsSelectOptions_EnumWithLongUnderlyingType_UsesItsIntegerForm()
	{
		List<SelectOption> options = ModelExtensions.GetEnumAsSelectOptions<LongLabelEnum>();

		Assert.Equal(new[] { "10", "20" }, options.Select(o => o.Value).ToArray());
		Assert.Equal("Ten label", options[0].Label);
	}

	[Fact]
	public void GetEnumAsSelectOptions_EnumWithByteUnderlyingType_UsesItsIntegerForm()
	{
		List<SelectOption> options = ModelExtensions.GetEnumAsSelectOptions<ByteLabelEnum>();

		Assert.Equal(new[] { "1", "2" }, options.Select(o => o.Value).ToArray());
	}

	[Fact]
	public void GetEnumAsSelectOptions_ValueBeyondTheIntRange_ThrowsOverflowException()
	{
		// Convert.ToInt32 cannot represent a long backed value above int.MaxValue. Overflow is the
		// honest failure here: the value genuinely cannot become the option's integer string.
		Assert.Throws<OverflowException>(
			() => ModelExtensions.GetEnumAsSelectOptions<HugeLabelEnum>());
	}

	[Fact]
	public void GetEnumAsSelectOptions_TypeThatIsNotAnEnum_ThrowsArgumentException()
	{
		ArgumentException exception = Assert.Throws<ArgumentException>(
			() => ModelExtensions.GetEnumAsSelectOptions<int>());

		Assert.Equal("enumType", exception.ParamName);
	}

	#endregion

	#region <--- ToErrorList --->

	[Fact]
	public void ToErrorList_NullException_ReturnsNull()
	{
		Assert.Null(((ValidationException)null!).ToErrorList());
	}

	[Fact]
	public void ToErrorList_WithoutFilters_ReturnsEveryError()
	{
		List<KeyValuePair<string, string>> result = SampleException().ToErrorList();

		Assert.Equal(2, result.Count);
		Assert.Equal(new[] { "name", "email" }, result.Select(p => p.Key).ToArray());
		Assert.Equal(new[] { "name is required", "email is bad" }, result.Select(p => p.Value).ToArray());
	}

	[Fact]
	public void ToErrorList_WithEmptyException_ReturnsEmptyList()
	{
		Assert.Empty(new ValidationException().ToErrorList());
	}

	[Fact]
	public void ToErrorList_WithIncludeFields_ReturnsOnlyThoseFields()
	{
		List<KeyValuePair<string, string>> result =
			SampleException().ToErrorList(new List<string> { "name" });

		Assert.Single(result);
		Assert.Equal("name", result[0].Key);
	}

	[Fact]
	public void ToErrorList_IncludeFieldIsMatchedCaseSensitivelyAgainstTheLowerCasedPropertyName()
	{
		// ValidationError lower cases the property name it is given, so an include list written in
		// the original casing matches nothing and the error disappears from the result.
		List<KeyValuePair<string, string>> result =
			SampleException().ToErrorList(new List<string> { "Name" });

		Assert.Empty(result);
	}

	[Fact]
	public void ToErrorList_WithExcludeFields_ReturnsTheRest()
	{
		List<KeyValuePair<string, string>> result =
			SampleException().ToErrorList(null, new List<string> { "name" });

		Assert.Single(result);
		Assert.Equal("email", result[0].Key);
	}

	[Fact]
	public void ToErrorList_ExcludeWinsOverInclude()
	{
		List<KeyValuePair<string, string>> result = SampleException().ToErrorList(
			new List<string> { "name" },
			new List<string> { "name" });

		Assert.Empty(result);
	}

	[Fact]
	public void ToErrorList_IncludeFieldThatHasNoError_IsIgnored()
	{
		List<KeyValuePair<string, string>> result =
			SampleException().ToErrorList(new List<string> { "nonexistent" });

		Assert.Empty(result);
	}

	#endregion

	#region <--- ToKeyValuePair --->

	[Fact]
	public void ToKeyValuePair_NullList_ReturnsNull()
	{
		Assert.Null(((List<ValidationError>)null!).ToKeyValuePair());
	}

	[Fact]
	public void ToKeyValuePair_EmptyList_ReturnsEmptyList()
	{
		Assert.Empty(new List<ValidationError>().ToKeyValuePair());
	}

	[Fact]
	public void ToKeyValuePair_MapsPropertyNameToMessage()
	{
		List<ValidationError> errors = new()
		{
			new ValidationError("Name", "m1"),
			new ValidationError("Email", "m2")
		};

		List<KeyValuePair<string, string>> result = errors.ToKeyValuePair();

		Assert.Equal(2, result.Count);
		Assert.Equal("name", result[0].Key);
		Assert.Equal("m1", result[0].Value);
		Assert.Equal("email", result[1].Key);
		Assert.Equal("m2", result[1].Value);
	}

	#endregion

	#region <--- ToWvSelectOption --->

	[Fact]
	public void ToWvSelectOption_NullList_ReturnsNull()
	{
		Assert.Null(((List<SelectOption>)null!).ToWvSelectOption());
	}

	[Fact]
	public void ToWvSelectOption_EmptyList_ReturnsEmptyList()
	{
		Assert.Empty(new List<SelectOption>().ToWvSelectOption());
	}

	[Fact]
	public void ToWvSelectOption_CopiesEveryField()
	{
		List<SelectOption> origin = new() { new SelectOption("v1", "l1", "ic1", "c1") };

		WvSelectOption converted = origin.ToWvSelectOption().Single();

		Assert.Equal("v1", converted.Value);
		Assert.Equal("l1", converted.Label);
		Assert.Equal("ic1", converted.IconClass);
		Assert.Equal("c1", converted.Color);
	}

	[Fact]
	public void ToWvSelectOption_PreservesOrder()
	{
		List<SelectOption> origin = new()
		{
			new SelectOption("a", "A"),
			new SelectOption("b", "B"),
			new SelectOption("c", "C")
		};

		Assert.Equal(new[] { "a", "b", "c" }, origin.ToWvSelectOption().Select(o => o.Value).ToArray());
	}

	#endregion

	#region <--- ToWvSelectOptionsAjaxDatasource --->

	[Fact]
	public void ToWvSelectOptionsAjaxDatasource_NullSource_ReturnsNull()
	{
		Assert.Null(((SelectOptionsAjaxDatasource)null!).ToWvSelectOptionsAjaxDatasource());
	}

	[Fact]
	public void ToWvSelectOptionsAjaxDatasource_CopiesEveryField()
	{
		SelectOptionsAjaxDatasource origin = new()
		{
			DatasourceName = "my_ds",
			UseSelectApi = true,
			Value = "code",
			Label = "title",
			PageSize = 25,
			InitOptions = new List<SelectOption> { new SelectOption("a", "A") }
		};

		WvSelectOptionsAjaxDatasource result = origin.ToWvSelectOptionsAjaxDatasource();

		Assert.Equal("my_ds", result.DatasourceName);
		Assert.True(result.UseSelectApi);
		Assert.Equal("code", result.Value);
		Assert.Equal("title", result.Label);
		Assert.Equal(25, result.PageSize);
		Assert.Single(result.InitOptions);
		Assert.Equal("a", result.InitOptions.Single().Value);
	}

	[Fact]
	public void ToWvSelectOptionsAjaxDatasource_NullInitOptions_BecomesNullInitOptions()
	{
		// ToWvSelectOption returns null for a null list, and the result is assigned straight through.
		SelectOptionsAjaxDatasource origin = new() { InitOptions = null! };

		WvSelectOptionsAjaxDatasource result = origin.ToWvSelectOptionsAjaxDatasource();

		Assert.Null(result.InitOptions);
	}

	[Fact]
	public void ToWvSelectOptionsAjaxDatasource_EmptyInitOptions_StaysAnEmptyList()
	{
		SelectOptionsAjaxDatasource origin = new() { InitOptions = new List<SelectOption>() };

		WvSelectOptionsAjaxDatasource result = origin.ToWvSelectOptionsAjaxDatasource();

		Assert.NotNull(result.InitOptions);
		Assert.Empty(result.InitOptions);
	}

	#endregion

	#region <--- Helpers --->

	private static ValidationException SampleException()
	{
		ValidationException exception = new("boom");
		exception.AddError("Name", "name is required");
		exception.AddError("Email", "email is bad");
		return exception;
	}

	#endregion
}

/// <summary>
/// An enum decorated with the <see cref="SelectOptionAttribute"/> that both
/// <see cref="ModelExtensions.GetLabel{T}"/> and
/// <see cref="ModelExtensions.GetEnumAsSelectOptions{T}"/> read.
/// </summary>
public enum LabelEnum
{
	None = 0,

	[SelectOption(Label = "First label", IconClass = "fas fa-flag", Color = "red")]
	First = 1,

	Second = 2
}

/// <summary>
/// An enum whose underlying type is not <see cref="int"/>. The label helpers convert through
/// Convert.ToInt32, so these are labelled and converted like any int backed enum.
/// </summary>
public enum LongLabelEnum : long
{
	[SelectOption(Label = "Ten label")]
	Ten = 10,

	Twenty = 20
}

public enum ByteLabelEnum : byte
{
	[SelectOption(Label = "One label")]
	One = 1,

	Two = 2
}

/// <summary>
/// An enum with a member above int.MaxValue, which Convert.ToInt32 cannot represent.
/// </summary>
public enum HugeLabelEnum : long
{
	TooBig = 9_000_000_000L
}