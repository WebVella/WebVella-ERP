using WebVella.Erp.Utilities.Dynamic;

namespace WebVella.Erp.Tests.Utilities.Dynamic;

public class PropertyBagTests
{
	/// <summary>
	/// The layout the XmlSerializer produces. ReadXml only parses documents that keep
	/// whitespace between the elements, so hand written XML has to be formatted the same way.
	/// </summary>
	private const string PrettyOneItem =
		"<properties>\n" +
		"   <item>\n" +
		"      <key>title</key>\n" +
		"      <value>Dune</value>\n" +
		"   </item>\n" +
		"</properties>";

	#region <--- Dictionary behaviour --->

	[Fact]
	public void PropertyBag_BehavesLikeAStringDictionary()
	{
		PropertyBag bag = new PropertyBag { ["title"] = "Dune", ["price"] = 10 };

		Assert.Equal(2, bag.Count);
		Assert.Equal("Dune", bag["title"]);
		Assert.Equal(10, bag["price"]);
		Assert.True(bag.ContainsKey("title"));
		Assert.False(bag.ContainsKey("author"));
	}

	[Fact]
	public void GetSchema_AlwaysReturnsNull()
	{
		PropertyBag bag = new PropertyBag();

		Assert.Null(bag.GetSchema());
	}

	#endregion

	#region <--- ToXml --->

	[Fact]
	public void ToXml_WithAStringValue_WritesAnItemPerKey()
	{
		PropertyBag bag = new PropertyBag { ["title"] = "Dune" };

		string xml = bag.ToXml();

		Assert.Contains("<properties", xml);
		Assert.Contains("<item>", xml);
		Assert.Contains("<key>title</key>", xml);
	}

	[Fact]
	public void ToXml_WithANonStringValue_WritesATypeAttribute()
	{
		PropertyBag bag = new PropertyBag { ["price"] = 10 };

		string xml = bag.ToXml();

		Assert.Contains("type=\"integer\"", xml);
	}

	[Fact]
	public void ToXml_WithAStringValue_OmitsTheTypeAttribute()
	{
		PropertyBag bag = new PropertyBag { ["title"] = "Dune" };

		string xml = bag.ToXml();

		Assert.DoesNotContain("type=", xml);
	}

	[Fact]
	public void ToXml_WithANullValue_MarksItAsNil()
	{
		PropertyBag bag = new PropertyBag { ["title"] = null };

		string xml = bag.ToXml();

		Assert.Contains("type=\"nil\"", xml);
	}

	#endregion

	#region <--- Round trips --->

	[Theory]
	[InlineData("title", "Dune")]
	[InlineData("price", 10)]
	[InlineData("active", true)]
	public void ToXml_ThenFromXml_PreservesTheValue(string key, object value)
	{
		PropertyBag bag = new PropertyBag { [key] = value };

		bool parsed = bag.FromXml(bag.ToXml());

		Assert.True(parsed);
		Assert.Equal(value, bag[key]);
	}

	[Fact]
	public void ToXml_ThenFromXml_PreservesANullValue()
	{
		PropertyBag bag = new PropertyBag { ["title"] = null };

		bag.FromXml(bag.ToXml());

		Assert.True(bag.ContainsKey("title"));
		Assert.Null(bag["title"]);
	}

	[Fact]
	public void ToXml_ThenFromXml_PreservesEveryEntry()
	{
		PropertyBag bag = new PropertyBag {
			["title"] = "Dune", ["price"] = 10, ["active"] = true, ["author"] = "Herbert"
		};

		bag.FromXml(bag.ToXml());

		Assert.Equal(4, bag.Count);
		Assert.Equal("Dune", bag["title"]);
		Assert.Equal(10, bag["price"]);
	}

	[Fact]
	public void FromXml_ClearsTheBagBeforeReading()
	{
		PropertyBag bag = new PropertyBag { ["stale"] = "value" };

		bag.FromXml(PropertyBag.CreateFromXml(PrettyOneItem).ToXml());

		Assert.False(bag.ContainsKey("stale"));
		Assert.Equal("Dune", bag["title"]);
	}

	[Fact]
	public void FromXml_WithAnEmptyString_ReturnsTrueAndLeavesTheBagEmpty()
	{
		PropertyBag bag = new PropertyBag { ["stale"] = "value" };

		bool result = bag.FromXml(string.Empty);

		Assert.True(result);
		Assert.Empty(bag);
	}

	[Fact]
	public void CreateFromXml_ParsesADocumentWithOneItem()
	{
		PropertyBag bag = PropertyBag.CreateFromXml(PrettyOneItem);

		Assert.Equal("Dune", bag["title"]);
	}

	[Fact]
	public void CreateFromXml_WithACompactDocument_Throws()
	{
		// BUG: ReadXml relies on MoveToContent landing on the value text, which only
		// works when the document keeps whitespace between the elements. The compact
		// form that ToXml never emits is rejected even though it is valid XML.
		Assert.Throws<InvalidOperationException>(
			() => PropertyBag.CreateFromXml("<properties><item><key>title</key><value>Dune</value></item></properties>"));
	}

	[Fact]
	public void CreateFromXml_WithMalformedXml_Throws()
	{
		Assert.Throws<InvalidOperationException>(() => PropertyBag.CreateFromXml("not xml at all"));
	}

	[Fact]
	public void CreateFromXml_WithAnEmptyString_ReturnsAnEmptyBag()
	{
		PropertyBag bag = PropertyBag.CreateFromXml(string.Empty);

		Assert.NotNull(bag);
		Assert.Empty(bag);
	}

	[Fact]
	public void GenericPropertyBag_CreateFromXml_RoundTrips()
	{
		PropertyBag<string> source = new PropertyBag<string> { ["title"] = "Dune" };

		PropertyBag<string> result = PropertyBag<string>.CreateFromXml(source.ToXml());

		Assert.Equal("Dune", result["title"]);
	}

	#endregion
}