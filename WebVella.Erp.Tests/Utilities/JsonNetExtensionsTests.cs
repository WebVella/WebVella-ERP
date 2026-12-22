using Newtonsoft.Json.Linq;

namespace WebVella.Erp.Tests.Utilities;

public class JsonNetExtensionsTests
{
	[Fact]
	public void IsNullOrEmpty_NullToken_ReturnsTrue()
	{
		JToken token = null!;

		Assert.True(token.IsNullOrEmpty());
	}

	[Fact]
	public void IsNullOrEmpty_EmptyStringToken_ReturnsTrue()
	{
		JToken token = JToken.Parse("{\"empty\":\"\"}")["empty"]!;

		Assert.True(token.IsNullOrEmpty());
	}

	[Fact]
	public void IsNullOrEmpty_JValueCreatedFromNull_ReturnsTrue()
	{
		JToken token = JValue.CreateNull();

		Assert.True(token.IsNullOrEmpty());
	}

	[Fact]
	public void IsNullOrEmpty_NullPropertyValueToken_ReturnsTrue()
	{
		JToken token = JObject.Parse("{\"name\":null}")["name"]!;

		Assert.Equal(JTokenType.Null, token.Type);
		Assert.True(token.IsNullOrEmpty());
	}

	[Fact]
	public void IsNullOrEmpty_NonEmptyStringToken_ReturnsFalse()
	{
		JToken token = JValue.CreateString("value");

		Assert.False(token.IsNullOrEmpty());
	}

	[Theory]
	[InlineData("0")]
	[InlineData("false")]
	public void IsNullOrEmpty_NonStringScalarToken_ReturnsFalse(string json)
	{
		JToken token = JToken.Parse(json);

		Assert.False(token.IsNullOrEmpty());
	}

	[Fact]
	public void IsNullOrEmpty_EmptyArray_ReturnsTrue()
	{
		JToken token = new JArray();

		Assert.True(token.IsNullOrEmpty());
	}

	[Fact]
	public void IsNullOrEmpty_ArrayWithValues_ReturnsFalse()
	{
		JToken token = new JArray(new JValue(1));

		Assert.False(token.IsNullOrEmpty());
	}

	[Fact]
	public void IsNullOrEmpty_EmptyObject_ReturnsTrue()
	{
		JToken token = new JObject();

		Assert.True(token.IsNullOrEmpty());
	}

	[Fact]
	public void IsNullOrEmpty_ObjectWithProperties_ReturnsFalse()
	{
		JToken token = JObject.Parse("{\"name\":\"value\"}");

		Assert.False(token.IsNullOrEmpty());
	}

	[Fact]
	public void IsNullOrEmpty_ObjectWithNullPropertyValue_ReturnsFalse()
	{
		JToken token = JObject.Parse("{\"name\":null}");

		Assert.False(token.IsNullOrEmpty());
	}
}