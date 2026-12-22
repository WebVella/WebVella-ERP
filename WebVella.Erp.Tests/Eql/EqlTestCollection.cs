namespace WebVella.Erp.Tests.Eql;

/// <summary>
/// All EQL builder tests share the process wide metadata cache of the library, so they
/// are pinned to a single xUnit collection and never run in parallel with each other.
/// </summary>
[CollectionDefinition(Name)]
public sealed class EqlTestCollection
{
	public const string Name = "Eql metadata cache";
}