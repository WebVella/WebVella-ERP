using WebVella.Erp.Api.Models;

namespace WebVella.Erp.Tests.Api.Models.FieldTypes;

public class FieldTests
{
	#region <--- GetFieldType --->

	[Theory]
	[InlineData(FieldType.AutoNumberField)]
	[InlineData(FieldType.CheckboxField)]
	[InlineData(FieldType.CurrencyField)]
	[InlineData(FieldType.DateField)]
	[InlineData(FieldType.DateTimeField)]
	[InlineData(FieldType.EmailField)]
	[InlineData(FieldType.FileField)]
	[InlineData(FieldType.HtmlField)]
	[InlineData(FieldType.ImageField)]
	[InlineData(FieldType.MultiLineTextField)]
	[InlineData(FieldType.GeographyField)]
	[InlineData(FieldType.MultiSelectField)]
	[InlineData(FieldType.NumberField)]
	[InlineData(FieldType.PasswordField)]
	[InlineData(FieldType.PercentField)]
	[InlineData(FieldType.PhoneField)]
	[InlineData(FieldType.GuidField)]
	[InlineData(FieldType.SelectField)]
	[InlineData(FieldType.TextField)]
	[InlineData(FieldType.UrlField)]
	public void GetFieldType_ReturnsTheMatchingFieldType(FieldType fieldType)
	{
		Field field = CreateField(fieldType);

		Assert.Equal(fieldType, field.GetFieldType());
	}

	[Theory]
	[InlineData(FieldType.AutoNumberField)]
	[InlineData(FieldType.CheckboxField)]
	[InlineData(FieldType.CurrencyField)]
	[InlineData(FieldType.DateField)]
	[InlineData(FieldType.DateTimeField)]
	[InlineData(FieldType.EmailField)]
	[InlineData(FieldType.FileField)]
	[InlineData(FieldType.HtmlField)]
	[InlineData(FieldType.ImageField)]
	[InlineData(FieldType.MultiLineTextField)]
	[InlineData(FieldType.GeographyField)]
	[InlineData(FieldType.MultiSelectField)]
	[InlineData(FieldType.NumberField)]
	[InlineData(FieldType.PasswordField)]
	[InlineData(FieldType.PercentField)]
	[InlineData(FieldType.PhoneField)]
	[InlineData(FieldType.GuidField)]
	[InlineData(FieldType.SelectField)]
	[InlineData(FieldType.TextField)]
	[InlineData(FieldType.UrlField)]
	public void StaticFieldType_ReturnsTheMatchingFieldType(FieldType fieldType)
	{
		Field field = CreateField(fieldType);

		Assert.Equal(fieldType, field.GetType().GetProperty("FieldType",
			System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly)!
			.GetValue(null));
	}

	private static Field CreateField(FieldType fieldType) => fieldType switch
	{
		FieldType.AutoNumberField => new AutoNumberField(),
		FieldType.CheckboxField => new CheckboxField(),
		FieldType.CurrencyField => new CurrencyField(),
		FieldType.DateField => new DateField(),
		FieldType.DateTimeField => new DateTimeField(),
		FieldType.EmailField => new EmailField(),
		FieldType.FileField => new FileField(),
		FieldType.HtmlField => new HtmlField(),
		FieldType.ImageField => new ImageField(),
		FieldType.MultiLineTextField => new MultiLineTextField(),
		FieldType.GeographyField => new GeographyField(),
		FieldType.MultiSelectField => new MultiSelectField(),
		FieldType.NumberField => new NumberField(),
		FieldType.PasswordField => new PasswordField(),
		FieldType.PercentField => new PercentField(),
		FieldType.PhoneField => new PhoneField(),
		FieldType.GuidField => new GuidField(),
		FieldType.SelectField => new SelectField(),
		FieldType.TextField => new TextField(),
		FieldType.UrlField => new UrlField(),
		_ => throw new ArgumentOutOfRangeException(nameof(fieldType), fieldType, "No field type under test.")
	};

	#endregion

	#region <--- GetFieldDefaultValue --->

	[Theory]
	[InlineData(FieldType.EmailField, "someone@example.com")]
	[InlineData(FieldType.FileField, "file.pdf")]
	[InlineData(FieldType.HtmlField, "<p>hi</p>")]
	[InlineData(FieldType.ImageField, "image.png")]
	[InlineData(FieldType.MultiLineTextField, "line one")]
	[InlineData(FieldType.GeographyField, "POINT(1 2)")]
	[InlineData(FieldType.PhoneField, "+359888111222")]
	[InlineData(FieldType.SelectField, "option-a")]
	[InlineData(FieldType.TextField, "Dune")]
	[InlineData(FieldType.UrlField, "https://example.com")]
	public void GetFieldDefaultValue_StringBackedField_ReturnsTheDefaultValue(FieldType fieldType, string value)
	{
		Field field = CreateField(fieldType);
		SetDefaultValue(field, value);

		Assert.Equal(value, field.GetFieldDefaultValue());
	}

	[Theory]
	[InlineData(FieldType.NumberField, 12.5)]
	[InlineData(FieldType.CurrencyField, 99.99)]
	[InlineData(FieldType.PercentField, 42.0)]
	[InlineData(FieldType.AutoNumberField, 7.0)]
	public void GetFieldDefaultValue_DecimalBackedField_ReturnsTheDefaultValue(FieldType fieldType, decimal value)
	{
		Field field = CreateField(fieldType);
		SetDefaultValue(field, value);

		Assert.Equal(value, field.GetFieldDefaultValue());
	}

	[Fact]
	public void GetFieldDefaultValue_CheckboxField_ReturnsTheBoolean()
	{
		CheckboxField field = new CheckboxField { DefaultValue = true };

		Assert.Equal(true, field.GetFieldDefaultValue());
	}

	[Fact]
	public void GetFieldDefaultValue_MultiSelectField_ReturnsTheSelectedValues()
	{
		MultiSelectField field = new MultiSelectField { DefaultValue = new List<string> { "a", "b" } };

		Assert.Equal(new[] { "a", "b" }, Assert.IsAssignableFrom<IEnumerable<string>>(field.GetFieldDefaultValue()));
	}

	[Fact]
	public void GetFieldDefaultValue_PasswordField_AlwaysReturnsNull()
	{
		// PasswordField has no DefaultValue property at all.
		PasswordField field = new PasswordField { MaxLength = 20 };

		Assert.Null(field.GetFieldDefaultValue());
	}

	[Fact]
	public void GetFieldDefaultValue_WithoutADefaultValue_ReturnsNull()
	{
		TextField field = new TextField();

		Assert.Null(field.GetFieldDefaultValue());
	}

	[Fact]
	public void GetFieldDefaultValue_GuidFieldNamedId_ReturnsNull()
	{
		GuidField field = new GuidField { Name = "id", GenerateNewId = true, DefaultValue = Guid.NewGuid() };

		Assert.Null(field.GetFieldDefaultValue());
	}

	[Fact]
	public void GetFieldDefaultValue_GuidFieldWithGenerateNewId_ReturnsAFreshGuid()
	{
		Guid defaultValue = Guid.NewGuid();
		GuidField field = new GuidField { Name = "author_id", GenerateNewId = true, DefaultValue = defaultValue };

		object result = field.GetFieldDefaultValue();

		Assert.IsType<Guid>(result);
		Assert.NotEqual(defaultValue, result);
	}

	[Fact]
	public void GetFieldDefaultValue_GuidFieldWithoutGenerateNewId_ReturnsTheDefaultValue()
	{
		Guid defaultValue = Guid.NewGuid();
		GuidField field = new GuidField { Name = "author_id", GenerateNewId = false, DefaultValue = defaultValue };

		Assert.Equal(defaultValue, field.GetFieldDefaultValue());
	}

	[Fact]
	public void GetFieldDefaultValue_DateFieldWithCurrentTime_ReturnsTodayWithoutTheTimePart()
	{
		DateField field = new DateField { UseCurrentTimeAsDefaultValue = true, DefaultValue = new DateTime(2000, 1, 1) };

		DateTime result = (DateTime)field.GetFieldDefaultValue();

		Assert.Equal(DateTime.Today.Date, result.Date);
	}

	[Fact]
	public void GetFieldDefaultValue_DateFieldWithoutCurrentTime_ReturnsTheDefaultValue()
	{
		DateTime defaultValue = new DateTime(2020, 5, 6, 0, 0, 0, DateTimeKind.Utc);
		DateField field = new DateField { UseCurrentTimeAsDefaultValue = false, DefaultValue = defaultValue };

		Assert.Equal(defaultValue, field.GetFieldDefaultValue());
	}

	[Fact]
	public void GetFieldDefaultValue_DateTimeFieldWithCurrentTime_ReturnsNow()
	{
		DateTime before = DateTime.Now.AddSeconds(-1);
		DateTimeField field = new DateTimeField { UseCurrentTimeAsDefaultValue = true };
		DateTime after = DateTime.Now.AddSeconds(1);

		DateTime result = (DateTime)field.GetFieldDefaultValue();

		Assert.InRange(result, before, after);
	}

	[Fact]
	public void GetFieldDefaultValue_DateTimeFieldWithoutCurrentTime_ReturnsTheDefaultValue()
	{
		DateTime defaultValue = new DateTime(2020, 5, 6, 7, 8, 9, DateTimeKind.Utc);
		DateTimeField field = new DateTimeField { UseCurrentTimeAsDefaultValue = false, DefaultValue = defaultValue };

		Assert.Equal(defaultValue, field.GetFieldDefaultValue());
	}

	[Fact]
	public void GetFieldDefaultValue_DateFieldWithoutTheCurrentTimeFlag_Throws()
	{
		// BUG: the getter dereferences UseCurrentTimeAsDefaultValue.Value without
		// checking HasValue, so a field that never sets the flag blows up.
		DateField field = new DateField { DefaultValue = new DateTime(2020, 1, 1) };

		Assert.Throws<InvalidOperationException>(() => field.GetFieldDefaultValue());
	}

	[Fact]
	public void GetFieldDefaultValue_DateTimeFieldWithoutTheCurrentTimeFlag_Throws()
	{
		// BUG: same unguarded .Value dereference as on DateField.
		DateTimeField field = new DateTimeField { DefaultValue = new DateTime(2020, 1, 1) };

		Assert.Throws<InvalidOperationException>(() => field.GetFieldDefaultValue());
	}

	private static void SetDefaultValue(Field field, object value)
	{
		switch (field)
		{
			case EmailField f: f.DefaultValue = (string)value; break;
			case FileField f: f.DefaultValue = (string)value; break;
			case HtmlField f: f.DefaultValue = (string)value; break;
			case ImageField f: f.DefaultValue = (string)value; break;
			case MultiLineTextField f: f.DefaultValue = (string)value; break;
			case GeographyField f: f.DefaultValue = (string)value; break;
			case PhoneField f: f.DefaultValue = (string)value; break;
			case SelectField f: f.DefaultValue = (string)value; break;
			case TextField f: f.DefaultValue = (string)value; break;
			case UrlField f: f.DefaultValue = (string)value; break;
			case NumberField f: f.DefaultValue = (decimal)value; break;
			case CurrencyField f: f.DefaultValue = (decimal)value; break;
			case PercentField f: f.DefaultValue = (decimal)value; break;
			case AutoNumberField f: f.DefaultValue = (decimal)value; break;
			default: throw new ArgumentException($"Unsupported field type '{field.GetType().Name}'.", nameof(field));
		}
	}

	#endregion

	#region <--- Constructors --->

	[Fact]
	public void Field_Constructor_InitializesTheBooleanFlagsAndPermissions()
	{
		TextField field = new TextField();

		Assert.False(field.Required);
		Assert.False(field.Unique);
		Assert.False(field.Searchable);
		Assert.False(field.Auditable);
		Assert.False(field.System);
		Assert.False(field.EnableSecurity);
		Assert.NotNull(field.Permissions);
	}

	[Fact]
	public void Field_CopyConstructor_CopiesTheSharedMetadata()
	{
		Guid id = Guid.NewGuid();
		GuidField source = new GuidField {
			Id = id, Name = "title", Label = "Title", PlaceholderText = "ph", Description = "desc",
			HelpText = "help", Required = true, Unique = true, Searchable = true, Auditable = true,
			System = true, EnableSecurity = true, EntityName = "book"
		};

		GuidField result = new GuidField(source);

		Assert.Equal(id, result.Id);
		Assert.Equal("title", result.Name);
		Assert.Equal("Title", result.Label);
		Assert.Equal("ph", result.PlaceholderText);
		Assert.Equal("desc", result.Description);
		Assert.Equal("help", result.HelpText);
		Assert.True(result.Required);
		Assert.True(result.Unique);
		Assert.True(result.Searchable);
		Assert.True(result.Auditable);
		Assert.True(result.System);
		Assert.True(result.EnableSecurity);
		Assert.Equal("book", result.EntityName);
	}

	[Fact]
	public void Field_CopyConstructor_SharesThePermissionsInstance()
	{
		GuidField source = new GuidField();

		GuidField result = new GuidField(source);

		Assert.Same(source.Permissions, result.Permissions);
	}

	[Fact]
	public void Field_CopyConstructor_DoesNotCopyTheSubclassProperties()
	{
		Guid defaultValue = Guid.NewGuid();
		GuidField source = new GuidField { DefaultValue = defaultValue, GenerateNewId = true };

		GuidField result = new GuidField(source);

		Assert.Null(result.DefaultValue);
		Assert.Null(result.GenerateNewId);
	}

	[Fact]
	public void FieldPermissions_Constructor_InitializesBothRoleLists()
	{
		FieldPermissions permissions = new FieldPermissions();

		Assert.NotNull(permissions.CanRead);
		Assert.NotNull(permissions.CanUpdate);
		Assert.Empty(permissions.CanRead);
		Assert.Empty(permissions.CanUpdate);
	}

	[Fact]
	public void FieldList_Constructor_InitializesTheFieldList()
	{
		FieldList list = new FieldList();

		Assert.NotNull(list.Fields);
		Assert.Empty(list.Fields);
	}

	#endregion

	#region <--- SelectOption --->

	[Fact]
	public void SelectOption_Constructor_InitializesEveryPropertyWithAnEmptyString()
	{
		SelectOption option = new SelectOption();

		Assert.Equal("", option.Value);
		Assert.Equal("", option.Label);
		Assert.Equal("", option.IconClass);
		Assert.Equal("", option.Color);
	}

	[Fact]
	public void SelectOption_ValueAndLabelConstructor_SetsThoseTwoOnly()
	{
		SelectOption option = new SelectOption("a", "Option A");

		Assert.Equal("a", option.Value);
		Assert.Equal("Option A", option.Label);
		Assert.Equal("", option.IconClass);
		Assert.Equal("", option.Color);
	}

	[Fact]
	public void SelectOption_FullConstructor_SetsEveryProperty()
	{
		SelectOption option = new SelectOption("a", "Option A", "fa fa-star", "red");

		Assert.Equal("a", option.Value);
		Assert.Equal("Option A", option.Label);
		Assert.Equal("fa fa-star", option.IconClass);
		Assert.Equal("red", option.Color);
	}

	[Fact]
	public void SelectOption_CopyConstructor_DropsTheIconAndColor()
	{
		// BUG: the copy constructor delegates to the two argument overload, so the icon
		// and the color of the copied option are lost.
		SelectOption source = new SelectOption("a", "Option A", "fa fa-star", "red");

		SelectOption copy = new SelectOption(source);

		Assert.Equal("a", copy.Value);
		Assert.Equal("Option A", copy.Label);
		Assert.Equal("", copy.IconClass);
		Assert.Equal("", copy.Color);
	}

	#endregion
}