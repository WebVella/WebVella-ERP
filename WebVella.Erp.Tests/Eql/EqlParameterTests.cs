using System.Reflection;
using Npgsql;
using NpgsqlTypes;
using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

public class EqlParameterTests
{
	private static readonly MethodInfo ToNpgsqlParameterMethod =
		typeof(EqlParameter).GetMethod("ToNpgsqlParameter", BindingFlags.Instance | BindingFlags.NonPublic)!;

	private static NpgsqlParameter ToNpgsql(EqlParameter parameter) =>
		(NpgsqlParameter)ToNpgsqlParameterMethod.Invoke(parameter, null)!;

	#region <--- Constructor --->

	[Theory]
	[InlineData("q", "@q")]
	[InlineData("@q", "@q")]
	[InlineData("book_id", "@book_id")]
	public void Constructor_NormalizesTheNameWithAnAtSignPrefix(string name, string expected)
	{
		EqlParameter parameter = new EqlParameter(name, "value");

		Assert.Equal(expected, parameter.ParameterName);
	}

	[Fact]
	public void Constructor_StoresTheValue()
	{
		EqlParameter parameter = new EqlParameter("q", "Dune");

		Assert.Equal("Dune", parameter.Value);
	}

	[Fact]
	public void Constructor_WithoutAType_LeavesTheTypeNull()
	{
		EqlParameter parameter = new EqlParameter("q", "Dune");

		Assert.Null(parameter.Type);
	}

	[Fact]
	public void Constructor_WithAType_StoresIt()
	{
		EqlParameter parameter = new EqlParameter("q", "Dune", "text");

		Assert.Equal("text", parameter.Type);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void Constructor_WithABlankName_ThrowsArgumentException(string name)
	{
		ArgumentException exception = Assert.Throws<ArgumentException>(
			() => new EqlParameter(name!, "value"));

		// BUG: the constructor passes nameof(name) as the message, so ParamName stays null.
		Assert.Equal("name", exception.Message);
		Assert.Null(exception.ParamName);
	}

	#endregion

	#region <--- ToNpgsqlParameter --->

	[Fact]
	public void ToNpgsqlParameter_UtcDateTime_UsesTheTimestampTzType()
	{
		DateTime value = new DateTime(2024, 3, 10, 12, 30, 45, DateTimeKind.Utc);
		EqlParameter parameter = new EqlParameter("published_on", value);

		NpgsqlParameter result = ToNpgsql(parameter);

		Assert.Equal(NpgsqlDbType.TimestampTz, result.NpgsqlDbType);
		Assert.Equal(value, result.Value);
	}

	[Theory]
	[InlineData(DateTimeKind.Local)]
	[InlineData(DateTimeKind.Unspecified)]
	public void ToNpgsqlParameter_NonUtcDateTime_KeepsTheValueAsIs(DateTimeKind kind)
	{
		DateTime value = new DateTime(2024, 3, 10, 12, 30, 45, kind);
		EqlParameter parameter = new EqlParameter("published_on", value);

		NpgsqlParameter result = ToNpgsql(parameter);

		Assert.Equal(value, result.Value);
		Assert.NotEqual(NpgsqlDbType.TimestampTz, result.NpgsqlDbType);
	}

	[Fact]
	public void ToNpgsqlParameter_NonNullValue_KeepsTheValue()
	{
		EqlParameter parameter = new EqlParameter("q", "Dune");

		NpgsqlParameter result = ToNpgsql(parameter);

		Assert.Equal("@q", result.ParameterName);
		Assert.Equal("Dune", result.Value);
	}

	[Theory]
	[InlineData("text", NpgsqlDbType.Text)]
	[InlineData("bool", NpgsqlDbType.Boolean)]
	[InlineData("date", NpgsqlDbType.TimestampTz)]
	[InlineData("int", NpgsqlDbType.Integer)]
	[InlineData("decimal", NpgsqlDbType.Numeric)]
	[InlineData("guid", NpgsqlDbType.Uuid)]
	public void ToNpgsqlParameter_NullValue_MapsTheDeclaredType(string type, NpgsqlDbType expected)
	{
		EqlParameter parameter = new EqlParameter("q", null!, type);

		NpgsqlParameter result = ToNpgsql(parameter);

		Assert.Equal(expected, result.NpgsqlDbType);
		Assert.Equal(DBNull.Value, result.Value);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("unknown")]
	public void ToNpgsqlParameter_NullValueWithAnUnknownType_FallsBackToText(string type)
	{
		EqlParameter parameter = new EqlParameter("q", null!, type);

		NpgsqlParameter result = ToNpgsql(parameter);

		Assert.Equal(NpgsqlDbType.Text, result.NpgsqlDbType);
		Assert.Equal(DBNull.Value, result.Value);
	}

	#endregion
}