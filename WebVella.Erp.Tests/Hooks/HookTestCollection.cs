namespace WebVella.Erp.Tests.Hooks;

/// <summary>
/// Pins every hook test to one collection. <see cref="WebVella.Erp.Hooks.HookManager"/> keeps its
/// registrations in a private static dictionary that nothing ever clears, and
/// <see cref="WebVella.Erp.Hooks.HookManager.RegisterHooks"/> scans every loaded assembly, so hook
/// tests must not run while another collection is registering or reading hooks.
/// </summary>
[CollectionDefinition(HookTestCollection.Name)]
public sealed class HookTestCollection
{
	public const string Name = "WebVella ERP hooks";
}