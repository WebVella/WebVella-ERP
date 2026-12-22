using WebVella.Erp.Api.Models.Mapping;

namespace WebVella.Erp.Tests.Api.Models.Mapping;

/// <summary>
/// The library leaves the strategy registry empty until the host application calls
/// <see cref="ErpMappingBootstrapper.Initialize"/>, so every mapping test populates it
/// first. Registration uses TryAdd, making the call idempotent.
/// </summary>
[Collection(MappingTestCollection.Name)]
public abstract class MappingTestBase
{
	protected MappingTestBase()
	{
		ErpMappingBootstrapper.Initialize();
	}
}