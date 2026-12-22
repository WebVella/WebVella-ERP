namespace WebVella.Erp.Tests.Api.Models.Mapping;

/// <summary>
/// The mapping strategy registry is process wide state. Every test that resolves or
/// registers a strategy belongs to this collection so they never run in parallel with
/// each other.
/// </summary>
[CollectionDefinition(Name)]
public sealed class MappingTestCollection
{
	public const string Name = "Mapping strategy registry";
}