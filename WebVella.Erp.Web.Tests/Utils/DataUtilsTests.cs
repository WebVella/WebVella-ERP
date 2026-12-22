using WebVella.Erp.Api.Models;
using WebVella.Erp.Web.Models;
using WebVella.Erp.Web.Utils;

namespace WebVella.Erp.Web.Tests.Utils;

/// <summary>
/// Covers <see cref="DataUtils"/>, the validation and filter-type mapping used when a page form
/// submits a value for a field.
/// </summary>
public class DataUtilsTests
{
	#region <--- ValidateValueToFieldType: decimal fields --->

	[Theory]
	[InlineData(FieldType.AutoNumberField)]
	[InlineData(FieldType.CurrencyField)]
	[InlineData(FieldType.NumberField)]
	[InlineData(FieldType.PercentField)]
	public void ValidateValue_DecimalFieldWithANumberString_ParsesIt(FieldType fieldType)
	{
		(object? value, List<string> errors) = Validate(fieldType, "42.5");

		Assert.Empty(errors);
		Assert.Equal(42.5m, value);
	}

	[Theory]
	[InlineData(FieldType.AutoNumberField)]
	[InlineData(FieldType.CurrencyField)]
	[InlineData(FieldType.NumberField)]
	[InlineData(FieldType.PercentField)]
	public void ValidateValue_DecimalFieldWithADecimal_PassesItThrough(FieldType fieldType)
	{
		(object? value, List<string> errors) = Validate(fieldType, 10m);

		Assert.Empty(errors);
		Assert.Equal(10m, value);
	}

	[Theory]
	[InlineData(FieldType.AutoNumberField)]
	[InlineData(FieldType.CurrencyField)]
	[InlineData(FieldType.NumberField)]
	[InlineData(FieldType.PercentField)]
	public void ValidateValue_DecimalFieldWithAnEmptyString_ReturnsNull(FieldType fieldType)
	{
		(object? value, List<string> errors) = Validate(fieldType, "");

		Assert.Empty(errors);
		Assert.Null(value);
	}

	[Theory]
	[InlineData(FieldType.AutoNumberField)]
	[InlineData(FieldType.CurrencyField)]
	[InlineData(FieldType.NumberField)]
	[InlineData(FieldType.PercentField)]
	public void ValidateValue_DecimalFieldWithNull_ReturnsNull(FieldType fieldType)
	{
		(object? value, List<string> errors) = Validate(fieldType, null);

		Assert.Empty(errors);
		Assert.Null(value);
	}

	[Theory]
	[InlineData(FieldType.AutoNumberField)]
	[InlineData(FieldType.CurrencyField)]
	[InlineData(FieldType.NumberField)]
	[InlineData(FieldType.PercentField)]
	public void ValidateValue_DecimalFieldWithText_ReportsAnError(FieldType fieldType)
	{
		(object? value, List<string> errors) = Validate(fieldType, "not a number");

		Assert.Equal(new[] { "Value should be a decimal" }, errors);
		Assert.Null(value);
	}

	#endregion

	#region <--- ValidateValueToFieldType: boolean field --->

	[Fact]
	public void ValidateValue_CheckboxFieldWithATrueString_ParsesIt()
	{
		(object? value, List<string> errors) = Validate(FieldType.CheckboxField, "true");

		Assert.Empty(errors);
		Assert.Equal(true, value);
	}

	[Fact]
	public void ValidateValue_CheckboxFieldWithABool_PassesItThrough()
	{
		(object? value, List<string> errors) = Validate(FieldType.CheckboxField, false);

		Assert.Empty(errors);
		Assert.Equal(false, value);
	}

	[Fact]
	public void ValidateValue_CheckboxFieldWithAnEmptyString_ReturnsNull()
	{
		(object? value, List<string> errors) = Validate(FieldType.CheckboxField, "");

		Assert.Empty(errors);
		Assert.Null(value);
	}

	[Fact]
	public void ValidateValue_CheckboxFieldWithText_ReportsAnError()
	{
		(object? value, List<string> errors) = Validate(FieldType.CheckboxField, "maybe");

		Assert.Equal(new[] { "Value should be a boolean" }, errors);
		Assert.Null(value);
	}

	#endregion

	#region <--- ValidateValueToFieldType: date and datetime fields --->

	[Theory]
	[InlineData(FieldType.DateField)]
	[InlineData(FieldType.DateTimeField)]
	public void ValidateValue_DateFieldWithADateTime_PassesItThrough(FieldType fieldType)
	{
		DateTime expected = new DateTime(2024, 5, 17, 0, 0, 0, DateTimeKind.Unspecified);

		(object? value, List<string> errors) = Validate(fieldType, expected);

		Assert.Empty(errors);
		Assert.Equal(expected, value);
	}

	[Theory]
	[InlineData(FieldType.DateField)]
	[InlineData(FieldType.DateTimeField)]
	public void ValidateValue_DateFieldWithAnEmptyString_ReturnsNull(FieldType fieldType)
	{
		(object? value, List<string> errors) = Validate(fieldType, "");

		Assert.Empty(errors);
		Assert.Null(value);
	}

	[Theory]
	[InlineData(FieldType.DateField)]
	[InlineData(FieldType.DateTimeField)]
	public void ValidateValue_DateFieldWithText_ReportsAnError(FieldType fieldType)
	{
		(object? value, List<string> errors) = Validate(fieldType, "not a date");

		Assert.Equal(new[] { "Value should be a DateTime" }, errors);
		Assert.Null(value);
	}

	#endregion

	#region <--- ValidateValueToFieldType: email field --->

	[Theory]
	[InlineData("user@example.com")]
	[InlineData("first.last@sub.example.co.uk")]
	public void ValidateValue_EmailFieldWithAValidAddress_KeepsIt(string email)
	{
		(object? value, List<string> errors) = Validate(FieldType.EmailField, email);

		Assert.Empty(errors);
		Assert.Equal(email, value);
	}

	[Theory]
	[InlineData("not-an-email")]
	[InlineData("user@")]
	[InlineData("@example.com")]
	public void ValidateValue_EmailFieldWithAnInvalidAddress_ReportsAnErrorButStillReturnsTheValue(string email)
	{
		(object? value, List<string> errors) = Validate(FieldType.EmailField, email);

		// Unlike the other field types, an invalid email is reported but the value is still
		// returned rather than nulled out.
		Assert.Equal(new[] { "Value is not a valid email!" }, errors);
		Assert.Equal(email, value);
	}

	[Fact]
	public void ValidateValue_EmailFieldWithAnEmptyString_ReturnsAnEmptyString()
	{
		(object? value, List<string> errors) = Validate(FieldType.EmailField, "");

		Assert.Empty(errors);
		Assert.Equal(string.Empty, value);
	}

	#endregion

	#region <--- ValidateValueToFieldType: guid field --->

	[Fact]
	public void ValidateValue_GuidFieldWithAGuid_PassesItThrough()
	{
		Guid expected = Guid.NewGuid();

		(object? value, List<string> errors) = Validate(FieldType.GuidField, expected);

		Assert.Empty(errors);
		Assert.Equal(expected, value);
	}

	[Fact]
	public void ValidateValue_GuidFieldWithAGuidString_ParsesIt()
	{
		Guid expected = Guid.NewGuid();

		(object? value, List<string> errors) = Validate(FieldType.GuidField, expected.ToString());

		Assert.Empty(errors);
		Assert.Equal(expected, value);
	}

	[Fact]
	public void ValidateValue_GuidFieldWithText_ReportsAnError()
	{
		(object? value, List<string> errors) = Validate(FieldType.GuidField, "not-a-guid");

		Assert.Equal(new[] { "Value should be a Guid" }, errors);
		Assert.Null(value);
	}

	#endregion

	#region <--- ValidateValueToFieldType: text-like fields --->

	[Theory]
	[InlineData(FieldType.FileField)]
	[InlineData(FieldType.ImageField)]
	[InlineData(FieldType.MultiLineTextField)]
	[InlineData(FieldType.PasswordField)]
	[InlineData(FieldType.PhoneField)]
	[InlineData(FieldType.SelectField)]
	[InlineData(FieldType.TextField)]
	[InlineData(FieldType.UrlField)]
	public void ValidateValue_TextFieldKeepsTheString(FieldType fieldType)
	{
		(object? value, List<string> errors) = Validate(fieldType, "hello");

		Assert.Empty(errors);
		Assert.Equal("hello", value);
	}

	[Theory]
	[InlineData(FieldType.FileField)]
	[InlineData(FieldType.ImageField)]
	[InlineData(FieldType.MultiLineTextField)]
	[InlineData(FieldType.PasswordField)]
	[InlineData(FieldType.PhoneField)]
	[InlineData(FieldType.SelectField)]
	[InlineData(FieldType.TextField)]
	[InlineData(FieldType.UrlField)]
	public void ValidateValue_TextFieldWithAnEmptyString_ReturnsAnEmptyString(FieldType fieldType)
	{
		(object? value, List<string> errors) = Validate(fieldType, "");

		Assert.Empty(errors);
		Assert.Equal(string.Empty, value);
	}

	[Theory]
	[InlineData(FieldType.FileField)]
	[InlineData(FieldType.ImageField)]
	[InlineData(FieldType.MultiLineTextField)]
	[InlineData(FieldType.PasswordField)]
	[InlineData(FieldType.PhoneField)]
	[InlineData(FieldType.SelectField)]
	[InlineData(FieldType.TextField)]
	[InlineData(FieldType.UrlField)]
	public void ValidateValue_TextFieldWithNull_ReturnsAnEmptyString(FieldType fieldType)
	{
		(object? value, List<string> errors) = Validate(fieldType, null);

		Assert.Empty(errors);
		Assert.Equal(string.Empty, value);
	}

	#endregion

	#region <--- ValidateValueToFieldType: html and multiselect fields --->

	[Fact]
	public void ValidateValue_HtmlFieldWithMarkup_ReturnsTheOuterHtml()
	{
		(object? value, List<string> errors) = Validate(FieldType.HtmlField, "<p>hello</p>");

		Assert.Empty(errors);
		Assert.Equal("<p>hello</p>", value);
	}

	[Fact]
	public void ValidateValue_HtmlFieldWithAnEmptyString_ReturnsAnEmptyString()
	{
		(object? value, List<string> errors) = Validate(FieldType.HtmlField, "");

		Assert.Empty(errors);
		Assert.Equal(string.Empty, value);
	}

	[Fact]
	public void ValidateValue_MultiSelectFieldWithNull_ReturnsAnEmptyList()
	{
		(object? value, List<string> errors) = Validate(FieldType.MultiSelectField, null);

		Assert.Empty(errors);
		Assert.Equal(new List<string>(), value);
	}

	[Fact]
	public void ValidateValue_MultiSelectFieldWithAListOfStrings_KeepsIt()
	{
		List<string> expected = new List<string> { "a", "b" };

		(object? value, List<string> errors) = Validate(FieldType.MultiSelectField, expected);

		Assert.Empty(errors);
		Assert.Same(expected, value);
	}

	[Fact]
	public void ValidateValue_MultiSelectFieldWithASingleValue_WrapsItInTheList()
	{
		(object? value, List<string> errors) = Validate(FieldType.MultiSelectField, "only");

		Assert.Empty(errors);
		Assert.Equal(new List<string> { "only" }, value);
	}

	#endregion

	#region <--- ValidateValueToFieldType: enum, default and null field type --->

	[Fact]
	public void ValidateValue_WithATopLevelEnumValue_UsesItsIntegerForm()
	{
		// The method converts any Enum input to its integer string before the switch runs, so a
		// decimal field accepts an enum whose underlying value is a number.
		(object? value, List<string> errors) = Validate(FieldType.NumberField, SampleEnum.Second);

		Assert.Empty(errors);
		Assert.Equal(2m, value);
	}

	[Fact]
	public void ValidateValue_WithANestedEnumValue_UsesItsIntegerForm()
	{
		// A nested enum used to throw RuntimeBinderException, because the conversion went through
		// the dynamic runtime binder, which cannot convert a nested enum to int. It now goes through
		// Convert.ToInt32 and behaves like a top level enum.
		(object? value, List<string> errors) = Validate(FieldType.NumberField, NestedSampleEnum.Second);

		Assert.Empty(errors);
		Assert.Equal(2m, value);
	}

	[Fact]
	public void ValidateValue_EnumWithALongUnderlyingType_UsesItsIntegerForm()
	{
		// The old ((int)InValue) cast also rejected an enum whose underlying type is not int.
		(object? value, List<string> errors) = Validate(FieldType.NumberField, LongBackedSampleEnum.Twenty);

		Assert.Empty(errors);
		Assert.Equal(20m, value);
	}

	[Fact]
	public void ValidateValue_EnumWithAByteUnderlyingType_UsesItsIntegerForm()
	{
		(object? value, List<string> errors) = Validate(FieldType.NumberField, ByteBackedSampleEnum.Two);

		Assert.Empty(errors);
		Assert.Equal(2m, value);
	}

	[Fact]
	public void ValidateValue_WithANullFieldType_PassesTheValueThrough()
	{
		(object? value, List<string> errors) = Validate(null, "anything");

		Assert.Empty(errors);
		Assert.Equal("anything", value);
	}

	[Fact]
	public void ValidateValue_WithAnUnknownFieldType_PassesTheValueThrough()
	{
		(object? value, List<string> errors) = Validate((FieldType)9999, "anything");

		Assert.Empty(errors);
		Assert.Equal("anything", value);
	}

	#endregion

	#region <--- GetFilterTypesForFieldType --->

	[Fact]
	public void GetFilterTypes_CheckboxField_OffersEqualityOnly()
	{
		List<FilterType> types = DataUtils.GetFilterTypesForFieldType(FieldType.CheckboxField);

		Assert.Equal(new[] { FilterType.EQ }, types);
	}

	[Fact]
	public void GetFilterTypes_GuidField_OffersEqualityOnly()
	{
		List<FilterType> types = DataUtils.GetFilterTypesForFieldType(FieldType.GuidField);

		Assert.Equal(new[] { FilterType.EQ }, types);
	}

	[Fact]
	public void GetFilterTypes_MultiSelectField_OffersContainsOnly()
	{
		List<FilterType> types = DataUtils.GetFilterTypesForFieldType(FieldType.MultiSelectField);

		Assert.Equal(new[] { FilterType.CONTAINS }, types);
	}

	[Theory]
	[InlineData(FieldType.AutoNumberField)]
	[InlineData(FieldType.CurrencyField)]
	[InlineData(FieldType.NumberField)]
	[InlineData(FieldType.PercentField)]
	[InlineData(FieldType.DateField)]
	[InlineData(FieldType.DateTimeField)]
	public void GetFilterTypes_NumericAndDateFields_OffersTheComparisonSet(FieldType fieldType)
	{
		List<FilterType> types = DataUtils.GetFilterTypesForFieldType(fieldType);

		Assert.Equal(
			new[]
			{
				FilterType.EQ, FilterType.NOT, FilterType.LT, FilterType.LTE,
				FilterType.GT, FilterType.GTE, FilterType.BETWEEN, FilterType.NOTBETWEEN
			},
			types);
	}

	[Theory]
	[InlineData(FieldType.TextField)]
	[InlineData(FieldType.EmailField)]
	[InlineData(FieldType.UrlField)]
	[InlineData(FieldType.MultiLineTextField)]
	public void GetFilterTypes_TextLikeFields_OffersTheTextSearchSet(FieldType fieldType)
	{
		List<FilterType> types = DataUtils.GetFilterTypesForFieldType(fieldType);

		Assert.Equal(
			new[]
			{
				FilterType.STARTSWITH, FilterType.CONTAINS, FilterType.EQ,
				FilterType.NOT, FilterType.REGEX, FilterType.FTS
			},
			types);
	}

	[Fact]
	public void GetFilterTypes_ReturnsAFreshListEachCall()
	{
		List<FilterType> first = DataUtils.GetFilterTypesForFieldType(FieldType.TextField);
		List<FilterType> second = DataUtils.GetFilterTypesForFieldType(FieldType.TextField);

		Assert.NotSame(first, second);
	}

	#endregion

	#region <--- Helpers --->

	private static (object? Value, List<string> Errors) Validate(FieldType? fieldType, object? value)
	{
		DataUtils.ValidateValueToFieldType(fieldType, value!, out dynamic outValue, out List<string> errors);
		return (outValue, errors);
	}

	private enum NestedSampleEnum
	{
		None = 0,
		First = 1,
		Second = 2
	}

	#endregion
}

/// <summary>
/// A top level enum with an <see cref="int"/> underlying type, used to show that
/// <see cref="DataUtils.ValidateValueToFieldType"/> converts it. An enum nested inside a class is
/// converted the same way.
/// </summary>
public enum SampleEnum
{
	None = 0,
	First = 1,
	Second = 2
}

/// <summary>
/// An enum whose underlying type is <see cref="long"/>.
/// </summary>
public enum LongBackedSampleEnum : long
{
	None = 0,
	Twenty = 20
}

/// <summary>
/// An enum whose underlying type is <see cref="byte"/>.
/// </summary>
public enum ByteBackedSampleEnum : byte
{
	None = 0,
	Two = 2
}