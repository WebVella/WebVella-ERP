using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

public class EqlBuildResultTests
{
	[Fact]
	public void Constructor_InitializesAllCollectionsAsEmpty()
	{
		EqlBuildResult result = new EqlBuildResult();

		Assert.NotNull(result.Errors);
		Assert.NotNull(result.Meta);
		Assert.NotNull(result.Parameters);
		Assert.NotNull(result.ExpectedParameters);
		Assert.Empty(result.Errors);
		Assert.Empty(result.Meta);
		Assert.Empty(result.Parameters);
		Assert.Empty(result.ExpectedParameters);
	}

	[Fact]
	public void Constructor_LeavesEntityAndSqlUnset()
	{
		EqlBuildResult result = new EqlBuildResult();

		Assert.Null(result.FromEntity);
		Assert.Null(result.Sql);
	}
}