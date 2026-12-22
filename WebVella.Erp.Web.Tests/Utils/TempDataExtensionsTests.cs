using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Newtonsoft.Json;
using WebVella.Erp.Web.Utils;

namespace WebVella.Erp.Web.Tests.Utils;

/// <summary>
/// Covers <see cref="TempDataExtensions"/>, the JSON round trip the page models use to carry a
/// typed object through TempData.
/// </summary>
public class TempDataExtensionsTests
{
	#region <--- Put and Get --->

	[Fact]
	public void Put_StoresTheJsonValueAsAString()
	{
		FakeTempData tempData = new();

		tempData.Dictionary.Put("key", new Sample { Name = "n", Count = 3 });

		Assert.Equal("{\"Name\":\"n\",\"Count\":3}", tempData.Dictionary["key"]);
	}

	[Fact]
	public void Put_ThenGet_ReturnsAnEquivalentObject()
	{
		FakeTempData tempData = new();
		tempData.Dictionary.Put("key", new Sample { Name = "n", Count = 3 });

		Sample? result = tempData.Dictionary.Get<Sample>("key");

		Assert.NotNull(result);
		Assert.Equal("n", result.Name);
		Assert.Equal(3, result.Count);
	}

	[Fact]
	public void Get_MissingKey_ReturnsNull()
	{
		FakeTempData tempData = new();

		Assert.Null(tempData.Dictionary.Get<Sample>("missing"));
	}

	[Fact]
	public void Peek_MissingKey_ReturnsNull()
	{
		FakeTempData tempData = new();

		Assert.Null(tempData.Dictionary.Peek<Sample>("missing"));
	}

	[Fact]
	public void Put_ThenPeek_ReturnsAnEquivalentObject()
	{
		FakeTempData tempData = new();
		tempData.Dictionary.Put("key", new Sample { Name = "n", Count = 3 });

		Sample? result = tempData.Dictionary.Peek<Sample>("key");

		Assert.NotNull(result);
		Assert.Equal("n", result.Name);
	}

	[Fact]
	public void Put_NullValue_StoresTheNullLiteralAndReadsBackAsNull()
	{
		FakeTempData tempData = new();

		tempData.Dictionary.Put<Sample>("key", null!);

		Assert.Equal("null", tempData.Dictionary["key"]);
		Assert.Null(tempData.Dictionary.Get<Sample>("key"));
	}

	[Fact]
	public void Get_StoredNullLiteral_ReturnsNull()
	{
		FakeTempData tempData = new();
		tempData.Dictionary["key"] = "null";

		Assert.Null(tempData.Dictionary.Get<Sample>("key"));
	}

	[Fact]
	public void Get_StoredEmptyString_ReturnsNull()
	{
		// JsonConvert.DeserializeObject returns null for an empty string rather than throwing.
		FakeTempData tempData = new();
		tempData.Dictionary["key"] = "";

		Assert.Null(tempData.Dictionary.Get<Sample>("key"));
	}

	#endregion

	#region <--- Malformed stored values --->

	[Fact]
	public void Get_StoredValueThatIsNotAString_ThrowsInvalidCastException()
	{
		// The value is cast with (string)o before it is deserialized, so anything already in the
		// dictionary that is not a string fails the cast rather than being reported.
		FakeTempData tempData = new();
		tempData.Dictionary["key"] = 42;

		Assert.Throws<InvalidCastException>(() => tempData.Dictionary.Get<Sample>("key"));
	}

	[Fact]
	public void Peek_StoredValueThatIsNotAString_ThrowsInvalidCastException()
	{
		FakeTempData tempData = new();
		tempData.Dictionary["key"] = 42;

		Assert.Throws<InvalidCastException>(() => tempData.Dictionary.Peek<Sample>("key"));
	}

	[Fact]
	public void Get_StoredMalformedJson_ThrowsJsonReaderException()
	{
		FakeTempData tempData = new();
		tempData.Dictionary["key"] = "not json";

		Assert.Throws<JsonReaderException>(() => tempData.Dictionary.Get<Sample>("key"));
	}

	[Fact]
	public void Get_StoredJsonOfADifferentShape_ReturnsAnObjectWithDefaultValues()
	{
		// Unknown members are ignored and missing ones keep their default, so the caller gets an
		// object that looks valid but carries no data.
		FakeTempData tempData = new();
		tempData.Dictionary["key"] = "{\"Different\":true}";

		Sample? result = tempData.Dictionary.Get<Sample>("key");

		Assert.NotNull(result);
		Assert.Equal("", result.Name);
		Assert.Equal(0, result.Count);
	}

	#endregion

	#region <--- Helpers --->

	public class Sample
	{
		public string Name { get; set; } = "";
		public int Count { get; set; }
	}

	private class FakeTempData
	{
		public ITempDataDictionary Dictionary { get; } =
			new TempDataDictionary(new DefaultHttpContext(), new FakeProvider());
	}

	private class FakeProvider : ITempDataProvider
	{
		public IDictionary<string, object> LoadTempData(HttpContext httpContext) => new Dictionary<string, object>();

		public void SaveTempData(HttpContext httpContext, IDictionary<string, object> values)
		{
		}
	}

	#endregion
}