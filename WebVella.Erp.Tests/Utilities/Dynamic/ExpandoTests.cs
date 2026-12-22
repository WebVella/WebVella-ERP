using WebVella.Erp.Api.Models;
using WebVella.Erp.Utilities.Dynamic;

namespace WebVella.Erp.Tests.Utilities.Dynamic;

public class ExpandoTests
{
	#region <--- Properties collection --->

	[Fact]
	public void Constructor_CreatesEmptyPropertiesCollection()
	{
		Expando expando = new Expando();

		Assert.NotNull(expando.Properties);
		Assert.Empty(expando.Properties);
	}

	[Fact]
	public void Indexer_SetThenGet_ReturnsStoredValue()
	{
		Expando expando = new Expando();

		expando["name"] = "value";

		Assert.Equal("value", expando["name"]);
	}

	[Fact]
	public void Indexer_SetExistingKey_OverwritesValue()
	{
		Expando expando = new Expando();
		expando["name"] = "first";

		expando["name"] = "second";

		Assert.Equal("second", expando["name"]);
	}

	[Fact]
	public void Indexer_GetMissingKey_ThrowsKeyNotFoundException()
	{
		Expando expando = new Expando();

		Assert.Throws<KeyNotFoundException>(() => expando["missing"]);
	}

	[Fact]
	public void Indexer_SetValueIsVisibleInPropertiesCollection()
	{
		Expando expando = new Expando();

		expando["name"] = "value";

		Assert.True(expando.Properties.ContainsKey("name"));
		Assert.Equal("value", expando.Properties["name"]);
	}

	#endregion

	#region <--- GetProperties / Contains --->

	[Fact]
	public void GetProperties_ReturnsDictionaryEntries()
	{
		Expando expando = new Expando();
		expando["first"] = 1;
		expando["second"] = 2;

		List<KeyValuePair<string, object>> result = expando.GetProperties().ToList();

		Assert.Equal(2, result.Count);
		Assert.Contains(result, p => p.Key == "first" && Equals(1, p.Value));
		Assert.Contains(result, p => p.Key == "second" && Equals(2, p.Value));
	}

	[Fact]
	public void GetProperties_WithInstance_IncludesInstanceProperties()
	{
		SampleInstance instance = new SampleInstance { Name = "instance name", Count = 7 };
		Expando expando = new Expando(instance);
		expando["extra"] = "extra value";

		List<KeyValuePair<string, object>> result = expando.GetProperties(true).ToList();

		Assert.Contains(result, p => p.Key == "Name" && Equals("instance name", p.Value));
		Assert.Contains(result, p => p.Key == "Count" && Equals(7, p.Value));
		Assert.Contains(result, p => p.Key == "extra" && Equals("extra value", p.Value));
	}

	[Fact]
	public void Contains_KnownKey_ReturnsTrue()
	{
		Expando expando = new Expando();
		expando["name"] = "value";

		Assert.True(expando.Contains(new KeyValuePair<string, object>("name", "value")));
	}

	[Fact]
	public void Contains_UnknownKey_ReturnsFalse()
	{
		Expando expando = new Expando();

		Assert.False(expando.Contains(new KeyValuePair<string, object>("missing", null!)));
	}

	#endregion

	#region <--- Dynamic access --->

	[Fact]
	public void Dynamic_SetThenGet_MemberRoundTrips()
	{
		Expando expando = new Expando();
		dynamic dynamicExpando = expando;

		dynamicExpando.name = "value";

		Assert.Equal("value", (string)dynamicExpando.name);
	}

	[Fact]
	public void Dynamic_GetUnknownMember_ThrowsRuntimeBinderException()
	{
		Expando expando = new Expando();
		dynamic dynamicExpando = expando;

		Assert.Throws<Microsoft.CSharp.RuntimeBinder.RuntimeBinderException>(() =>
		{
			string value = dynamicExpando.missing;
		});
	}

	#endregion

	#region <--- Instance wrapping --->

	[Fact]
	public void Indexer_SetMemberMatchingInstanceProperty_IsReadableBackThroughTheIndexer()
	{
		SampleInstance instance = new SampleInstance();
		Expando expando = new Expando(instance);

		expando["Name"] = "instance value";

		Assert.Equal("instance value", expando["Name"]);
	}

	[Fact]
	public void Indexer_GetMemberMatchingInstanceProperty_ReadsFromInstance()
	{
		SampleInstance instance = new SampleInstance { Name = "instance value" };
		Expando expando = new Expando(instance);

		Assert.Equal("instance value", expando["Name"]);
	}

	[Fact]
	public void Indexer_SetMemberNotOnInstance_StoresInProperties()
	{
		SampleInstance instance = new SampleInstance();
		Expando expando = new Expando(instance);

		expando["extra"] = "extra value";

		Assert.Equal("extra value", expando["extra"]);
		Assert.Null(instance.Name);
	}

	#endregion

	#region <--- EntityRecord --->

	[Fact]
	public void EntityRecord_BehavesAsExpando()
	{
		EntityRecord record = new EntityRecord();

		record["id"] = Guid.NewGuid();
		record["name"] = "record name";

		Assert.Equal("record name", record["name"]);
		Assert.True(record.Properties.ContainsKey("id"));
		Assert.True(record.Properties.ContainsKey("name"));
	}

	[Fact]
	public void EntityRecord_GetMissingField_ThrowsKeyNotFoundException()
	{
		EntityRecord record = new EntityRecord();

		Assert.Throws<KeyNotFoundException>(() => record["missing"]);
	}

	#endregion

	private class SampleInstance
	{
		public string? Name { get; set; }
		public int Count { get; set; }
	}
}