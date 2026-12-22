using WebVella.Erp.Api.Models.Mapping;

namespace WebVella.Erp.Tests.Api.Models.Mapping;

[Collection(MappingTestCollection.Name)]
public class PropertyCopyStrategyTests
{
	private class SampleModel
	{
		public string Name { get; set; } = "";
		public int Count { get; set; }
		public List<string> Items { get; set; } = new List<string>();
		public string ReadOnlyValue => "never written";
	}

	private readonly PropertyCopyStrategy<SampleModel> _strategy = PropertyCopyStrategy<SampleModel>.Instance;

	[Fact]
	public void Instance_AlwaysReturnsTheSameSingleton()
	{
		Assert.Same(PropertyCopyStrategy<SampleModel>.Instance, PropertyCopyStrategy<SampleModel>.Instance);
	}

	[Fact]
	public void Map_CopiesEveryReadableAndWritableProperty()
	{
		SampleModel source = new SampleModel { Name = "widget", Count = 7 };
		source.Items.Add("a");

		SampleModel result = _strategy.Map(source);

		Assert.Equal("widget", result.Name);
		Assert.Equal(7, result.Count);
		Assert.Equal(new[] { "a" }, result.Items);
	}

	[Fact]
	public void Map_ReturnsANewInstance()
	{
		SampleModel source = new SampleModel { Name = "widget" };

		SampleModel result = _strategy.Map(source);

		Assert.NotSame(source, result);
	}

	[Fact]
	public void Map_NullSource_ReturnsDefault()
	{
		SampleModel? source = null;

		Assert.Null(_strategy.Map(source!));
	}

	[Fact]
	public void Map_IsAShallowCopy_ReferenceTypePropertiesAreShared()
	{
		SampleModel source = new SampleModel();
		source.Items.Add("shared");

		SampleModel result = _strategy.Map(source);

		Assert.Same(source.Items, result.Items);
	}

	[Fact]
	public void Map_CopiedInstanceIsIndependentForValueTypes()
	{
		SampleModel source = new SampleModel { Count = 1 };

		SampleModel result = _strategy.Map(source);
		result.Count = 99;

		Assert.Equal(1, source.Count);
		Assert.Equal(99, result.Count);
	}
}