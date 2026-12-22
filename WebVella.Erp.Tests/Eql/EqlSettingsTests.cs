using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

public class EqlSettingsTests
{
	[Fact]
	public void Constructor_IncludesTotalByDefault()
	{
		EqlSettings settings = new EqlSettings();

		Assert.True(settings.IncludeTotal);
	}

	[Fact]
	public void Constructor_DistinctIsDisabledByDefault()
	{
		EqlSettings settings = new EqlSettings();

		Assert.False(settings.Distinct);
	}

	[Fact]
	public void Initializer_SetsProperties()
	{
		EqlSettings settings = new EqlSettings { IncludeTotal = false, Distinct = true };

		Assert.False(settings.IncludeTotal);
		Assert.True(settings.Distinct);
	}
}