using Newtonsoft.Json.Linq;
using WebVella.Erp.Api.Models;

namespace WebVella.Erp.Tests.Api.Models.FieldTypes;

public class InputFieldTests
{
	#region <--- ConvertField --->

	[Theory]
	[InlineData(FieldType.AutoNumberField, typeof(InputAutoNumberField))]
	[InlineData(FieldType.CheckboxField, typeof(InputCheckboxField))]
	[InlineData(FieldType.CurrencyField, typeof(InputCurrencyField))]
	[InlineData(FieldType.DateField, typeof(InputDateField))]
	[InlineData(FieldType.DateTimeField, typeof(InputDateTimeField))]
	[InlineData(FieldType.EmailField, typeof(InputEmailField))]
	[InlineData(FieldType.FileField, typeof(InputFileField))]
	[InlineData(FieldType.HtmlField, typeof(InputHtmlField))]
	[InlineData(FieldType.ImageField, typeof(InputImageField))]
	[InlineData(FieldType.MultiLineTextField, typeof(InputMultiLineTextField))]
	[InlineData(FieldType.GeographyField, typeof(InputGeographyField))]
	[InlineData(FieldType.MultiSelectField, typeof(InputMultiSelectField))]
	[InlineData(FieldType.NumberField, typeof(InputNumberField))]
	[InlineData(FieldType.PasswordField, typeof(InputPasswordField))]
	[InlineData(FieldType.PercentField, typeof(InputPercentField))]
	[InlineData(FieldType.PhoneField, typeof(InputPhoneField))]
	[InlineData(FieldType.GuidField, typeof(InputGuidField))]
	[InlineData(FieldType.SelectField, typeof(InputSelectField))]
	[InlineData(FieldType.TextField, typeof(InputTextField))]
	[InlineData(FieldType.UrlField, typeof(InputUrlField))]
	public void ConvertField_ForEverySupportedType_ReturnsTheMatchingInputType(FieldType fieldType, Type expected)
	{
		JObject input = new JObject { ["fieldType"] = (int)fieldType };

		InputField result = InputField.ConvertField(input);

		Assert.IsType(expected, result);
	}

	[Fact]
	public void ConvertField_MapsTheSharedMetadataOntoTheInputField()
	{
		JObject input = new JObject {
			["fieldType"] = (int)FieldType.TextField,
			["name"] = "title",
			["label"] = "Title",
			["required"] = true,
			["unique"] = false,
			["placeholder_text"] = "Type a title"
		};

		InputTextField result = (InputTextField)InputField.ConvertField(input);

		Assert.Equal("title", result.Name);
		Assert.Equal("Title", result.Label);
	}

	[Fact]
	public void ConvertField_MatchesTheFieldTypePropertyNameCaseInsensitively()
	{
		JObject input = new JObject { ["FieldType"] = (int)FieldType.TextField };

		Assert.IsType<InputTextField>(InputField.ConvertField(input));
	}

	[Fact]
	public void ConvertField_WithoutAFieldTypeProperty_ReturnsNull()
	{
		JObject input = new JObject { ["name"] = "title" };

		Assert.Null(InputField.ConvertField(input));
	}

	[Theory]
	[InlineData((int)FieldType.RelationField)]
	[InlineData(999)]
	[InlineData(0)]
	public void ConvertField_ForAnUnmappableFieldType_Throws(int fieldTypeValue)
	{
		JObject input = new JObject { ["fieldType"] = fieldTypeValue };

		Exception exception = Assert.Throws<Exception>(() => InputField.ConvertField(input));

		Assert.Equal("Invalid field type.", exception.Message);
	}

	#endregion

	#region <--- GetFieldType --->

	[Theory]
	[InlineData(FieldType.AutoNumberField, typeof(InputAutoNumberField))]
	[InlineData(FieldType.CheckboxField, typeof(InputCheckboxField))]
	[InlineData(FieldType.CurrencyField, typeof(InputCurrencyField))]
	[InlineData(FieldType.DateField, typeof(InputDateField))]
	[InlineData(FieldType.DateTimeField, typeof(InputDateTimeField))]
	[InlineData(FieldType.EmailField, typeof(InputEmailField))]
	[InlineData(FieldType.FileField, typeof(InputFileField))]
	[InlineData(FieldType.HtmlField, typeof(InputHtmlField))]
	[InlineData(FieldType.ImageField, typeof(InputImageField))]
	[InlineData(FieldType.MultiLineTextField, typeof(InputMultiLineTextField))]
	[InlineData(FieldType.MultiSelectField, typeof(InputMultiSelectField))]
	[InlineData(FieldType.NumberField, typeof(InputNumberField))]
	[InlineData(FieldType.PasswordField, typeof(InputPasswordField))]
	[InlineData(FieldType.PercentField, typeof(InputPercentField))]
	[InlineData(FieldType.PhoneField, typeof(InputPhoneField))]
	[InlineData(FieldType.GuidField, typeof(InputGuidField))]
	[InlineData(FieldType.SelectField, typeof(InputSelectField))]
	[InlineData(FieldType.TextField, typeof(InputTextField))]
	[InlineData(FieldType.UrlField, typeof(InputUrlField))]
	public void GetFieldType_ReturnsTheMatchingInputType(FieldType fieldType, Type expected)
	{
		Assert.Equal(expected, InputField.GetFieldType(fieldType));
	}

	[Fact]
	public void GetFieldType_ForGeographyField_ReturnsTheNonInputGeographyType()
	{
		// BUG: every other branch returns the Input* variant. ConvertField maps
		// GeographyField to InputGeographyField, but this lookup returns the metadata
		// class instead, which does not even derive from InputField.
		Assert.Equal(typeof(GeographyField), InputField.GetFieldType(FieldType.GeographyField));
		Assert.False(typeof(InputField).IsAssignableFrom(typeof(GeographyField)));
	}

	[Theory]
	[InlineData((int)FieldType.RelationField)]
	[InlineData(999)]
	public void GetFieldType_ForAnUnmappableFieldType_Throws(int fieldTypeValue)
	{
		Exception exception = Assert.Throws<Exception>(
			() => InputField.GetFieldType((FieldType)fieldTypeValue));

		Assert.Equal("Invalid field type.", exception.Message);
	}

	#endregion

	#region <--- Constructors --->

	[Fact]
	public void InputField_Constructor_InitializesPermissions()
	{
		InputTextField field = new InputTextField();

		Assert.NotNull(field.Permissions);
		Assert.Null(field.Id);
	}

	[Fact]
	public void InputField_CopyConstructor_CopiesTheSharedMetadata()
	{
		Guid id = Guid.NewGuid();
		InputGuidField source = new InputGuidField {
			Id = id, Name = "title", Label = "Title", PlaceholderText = "ph", Description = "desc",
			HelpText = "help", Required = true, Unique = true, Searchable = true, Auditable = true,
			System = true, EnableSecurity = true
		};

		InputGuidField result = new InputGuidField(source);

		Assert.Equal(id, result.Id);
		Assert.Equal("title", result.Name);
		Assert.Equal("Title", result.Label);
		Assert.Equal("ph", result.PlaceholderText);
		Assert.Equal("desc", result.Description);
		Assert.Equal("help", result.HelpText);
		Assert.Equal(true, result.Required);
		Assert.Equal(true, result.Unique);
		Assert.Equal(true, result.Searchable);
		Assert.Equal(true, result.Auditable);
		Assert.Equal(true, result.System);
		Assert.True(result.EnableSecurity);
	}

	#endregion
}