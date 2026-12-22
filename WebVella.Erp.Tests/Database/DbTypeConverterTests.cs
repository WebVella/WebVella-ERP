using NpgsqlTypes;
using WebVella.Erp.Api.Models;
using WebVella.Erp.Database;

namespace WebVella.Erp.Tests.Database;

public class DbTypeConverterTests
{
	[Theory]
	[InlineData(FieldType.AutoNumberField, "serial")]
	[InlineData(FieldType.CheckboxField, "boolean")]
	[InlineData(FieldType.CurrencyField, "numeric")]
	[InlineData(FieldType.DateField, "date")]
	[InlineData(FieldType.DateTimeField, "timestamptz")]
	[InlineData(FieldType.EmailField, "varchar(500)")]
	[InlineData(FieldType.FileField, "varchar(1000)")]
	[InlineData(FieldType.GuidField, "uuid")]
	[InlineData(FieldType.HtmlField, "text")]
	[InlineData(FieldType.ImageField, "varchar(1000)")]
	[InlineData(FieldType.MultiLineTextField, "text")]
	[InlineData(FieldType.GeographyField, "geography")]
	[InlineData(FieldType.MultiSelectField, "text[]")]
	[InlineData(FieldType.NumberField, "numeric")]
	[InlineData(FieldType.PasswordField, "varchar(500)")]
	[InlineData(FieldType.PercentField, "numeric")]
	[InlineData(FieldType.PhoneField, "varchar(100)")]
	[InlineData(FieldType.SelectField, "varchar(200)")]
	[InlineData(FieldType.TextField, "text")]
	[InlineData(FieldType.UrlField, "varchar(1000)")]
	public void ConvertToDatabaseSqlType_SupportedFieldType_ReturnsSqlType(FieldType fieldType, string expected)
	{
		string result = DbTypeConverter.ConvertToDatabaseSqlType(fieldType);

		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(FieldType.AutoNumberField, NpgsqlDbType.Numeric)]
	[InlineData(FieldType.CheckboxField, NpgsqlDbType.Boolean)]
	[InlineData(FieldType.CurrencyField, NpgsqlDbType.Numeric)]
	[InlineData(FieldType.DateField, NpgsqlDbType.Date)]
	[InlineData(FieldType.DateTimeField, NpgsqlDbType.TimestampTz)]
	[InlineData(FieldType.EmailField, NpgsqlDbType.Varchar)]
	[InlineData(FieldType.FileField, NpgsqlDbType.Varchar)]
	[InlineData(FieldType.GuidField, NpgsqlDbType.Uuid)]
	[InlineData(FieldType.HtmlField, NpgsqlDbType.Text)]
	[InlineData(FieldType.ImageField, NpgsqlDbType.Varchar)]
	[InlineData(FieldType.MultiLineTextField, NpgsqlDbType.Text)]
	[InlineData(FieldType.GeographyField, NpgsqlDbType.Geography)]
	[InlineData(FieldType.NumberField, NpgsqlDbType.Numeric)]
	[InlineData(FieldType.PasswordField, NpgsqlDbType.Varchar)]
	[InlineData(FieldType.PercentField, NpgsqlDbType.Numeric)]
	[InlineData(FieldType.PhoneField, NpgsqlDbType.Varchar)]
	[InlineData(FieldType.SelectField, NpgsqlDbType.Varchar)]
	[InlineData(FieldType.TextField, NpgsqlDbType.Text)]
	[InlineData(FieldType.UrlField, NpgsqlDbType.Varchar)]
	public void ConvertToDatabaseType_SupportedFieldType_ReturnsNpgsqlType(FieldType fieldType, NpgsqlDbType expected)
	{
		NpgsqlDbType result = DbTypeConverter.ConvertToDatabaseType(fieldType);

		Assert.Equal(expected, result);
	}

	[Fact]
	public void ConvertToDatabaseType_MultiSelectField_ReturnsTextArray()
	{
		NpgsqlDbType result = DbTypeConverter.ConvertToDatabaseType(FieldType.MultiSelectField);

		Assert.Equal(NpgsqlDbType.Array | NpgsqlDbType.Text, result);
	}

	[Theory]
	[InlineData(FieldType.RelationField)]
	[InlineData((FieldType)0)]
	[InlineData((FieldType)999)]
	public void ConvertToDatabaseSqlType_UnsupportedFieldType_Throws(FieldType fieldType)
	{
		Assert.Throws<Exception>(() => DbTypeConverter.ConvertToDatabaseSqlType(fieldType));
	}

	[Theory]
	[InlineData(FieldType.RelationField)]
	[InlineData((FieldType)0)]
	[InlineData((FieldType)999)]
	public void ConvertToDatabaseType_UnsupportedFieldType_Throws(FieldType fieldType)
	{
		Assert.Throws<Exception>(() => DbTypeConverter.ConvertToDatabaseType(fieldType));
	}

	[Theory]
	[InlineData(FieldType.TextField, NpgsqlDbType.Text)]
	[InlineData(FieldType.GuidField, NpgsqlDbType.Uuid)]
	[InlineData(FieldType.CheckboxField, NpgsqlDbType.Boolean)]
	[InlineData(FieldType.DateTimeField, NpgsqlDbType.TimestampTz)]
	[InlineData(FieldType.GeographyField, NpgsqlDbType.Geography)]
	public void GetDatabaseType_FieldInstance_DelegatesToItsFieldType(FieldType expectedType, NpgsqlDbType expected)
	{
		Field field = CreateField(expectedType);

		NpgsqlDbType result = DbTypeConverter.GetDatabaseType(field);

		Assert.Equal(expected, result);
	}

	[Theory]
	[InlineData(typeof(DbAutoNumberField), NpgsqlDbType.Numeric)]
	[InlineData(typeof(DbCheckboxField), NpgsqlDbType.Boolean)]
	[InlineData(typeof(DbCurrencyField), NpgsqlDbType.Numeric)]
	[InlineData(typeof(DbDateField), NpgsqlDbType.Date)]
	[InlineData(typeof(DbDateTimeField), NpgsqlDbType.TimestampTz)]
	[InlineData(typeof(DbEmailField), NpgsqlDbType.Varchar)]
	[InlineData(typeof(DbFileField), NpgsqlDbType.Varchar)]
	[InlineData(typeof(DbGuidField), NpgsqlDbType.Uuid)]
	[InlineData(typeof(DbHtmlField), NpgsqlDbType.Text)]
	[InlineData(typeof(DbImageField), NpgsqlDbType.Varchar)]
	[InlineData(typeof(DbMultiLineTextField), NpgsqlDbType.Text)]
	[InlineData(typeof(DbNumberField), NpgsqlDbType.Numeric)]
	[InlineData(typeof(DbPasswordField), NpgsqlDbType.Varchar)]
	[InlineData(typeof(DbPercentField), NpgsqlDbType.Numeric)]
	[InlineData(typeof(DbPhoneField), NpgsqlDbType.Varchar)]
	[InlineData(typeof(DbSelectField), NpgsqlDbType.Varchar)]
	[InlineData(typeof(DbTextField), NpgsqlDbType.Text)]
	[InlineData(typeof(DbTreeSelectField), NpgsqlDbType.Array | NpgsqlDbType.Uuid)]
	[InlineData(typeof(DbUrlField), NpgsqlDbType.Varchar)]
	public void GetDatabaseFieldType_DbFieldInstance_ReturnsNpgsqlType(Type fieldType, NpgsqlDbType expected)
	{
		DbBaseField field = (DbBaseField)Activator.CreateInstance(fieldType)!;

		NpgsqlDbType result = DbTypeConverter.GetDatabaseFieldType(field);

		Assert.Equal(expected, result);
	}

	[Fact]
	public void GetDatabaseFieldType_DbMultiSelectField_ReturnsTextArray()
	{
		DbBaseField field = new DbMultiSelectField();

		NpgsqlDbType result = DbTypeConverter.GetDatabaseFieldType(field);

		Assert.Equal(NpgsqlDbType.Array | NpgsqlDbType.Text, result);
	}

	[Fact]
	public void GetDatabaseFieldType_UnrecognizedDbField_Throws()
	{
		DbBaseField field = new UnmappedDbField();

		Assert.Throws<Exception>(() => DbTypeConverter.GetDatabaseFieldType(field));
	}

	private static Field CreateField(FieldType fieldType)
	{
		return fieldType switch
		{
			FieldType.TextField => new TextField(),
			FieldType.GuidField => new GuidField(),
			FieldType.CheckboxField => new CheckboxField(),
			FieldType.DateTimeField => new DateTimeField(),
			FieldType.GeographyField => new GeographyField(),
			_ => throw new ArgumentOutOfRangeException(nameof(fieldType))
		};
	}

	private class UnmappedDbField : DbBaseField
	{
	}
}