using System.Reflection;
using WebVella.Erp.Hooks;

namespace WebVella.Erp.Tests.Hooks;

/// <summary>
/// Base class for hook tests.
///
/// <see cref="HookManager"/> keeps its registrations in a process wide static, so every test starts
/// from an empty registry and leaves it empty afterwards. <see cref="HookManager.ClearHooks"/> is
/// the supported way to do that.
///
/// Injecting an already constructed instance still needs reflection: the library only offers
/// discovery by scanning assemblies, with no public API for registering an instance directly.
/// </summary>
[Collection(HookTestCollection.Name)]
public abstract class HookTestBase : IDisposable
{
	private static readonly FieldInfo HooksDictField =
		typeof(HookManager).GetField("hooksDict", BindingFlags.NonPublic | BindingFlags.Static)
		?? throw new InvalidOperationException("HookManager.hooksDict was not found. The test needs updating.");

	protected HookTestBase()
	{
		HookManager.ClearHooks();
	}

	/// <summary>
	/// The live registry, reached by reflection because the field is private.
	/// </summary>
	protected static Dictionary<Type, List<HookInfo>> Registry => ReadRegistry();

	private static Dictionary<Type, List<HookInfo>> ReadRegistry() =>
		(Dictionary<Type, List<HookInfo>>)HooksDictField.GetValue(null)!;

	/// <summary>
	/// Registers <paramref name="instances"/> for <typeparamref name="THook"/> as if they had been
	/// discovered by <see cref="HookManager.RegisterHooks"/>.
	/// </summary>
	protected static void Seed<THook>(HookAttachmentAttribute attachAttribute, params object[] instances)
		=> Seed(typeof(THook), attachAttribute, instances);

	/// <summary>
	/// The <see cref="Seed{THook}"/> overload for tests that only know the hook interface at run
	/// time, such as the theories that walk every hook interface.
	/// </summary>
	protected static void Seed(Type hookInterface, HookAttachmentAttribute attachAttribute, params object[] instances)
	{
		if (!Registry.TryGetValue(hookInterface, out List<HookInfo>? entries))
		{
			entries = new List<HookInfo>();
			Registry[hookInterface] = entries;
		}

		HookAttribute? hookAttribute = ((HookAttribute[])
			hookInterface.GetCustomAttributes(typeof(HookAttribute), true)).FirstOrDefault();

		foreach (object instance in instances)
		{
			entries.Add(new HookInfo {
				AttachAttribute = attachAttribute,
				HookAttribute = hookAttribute,
				Type = instance.GetType(),
				Instance = instance
			});
		}
	}

	public void Dispose()
	{
		HookManager.ClearHooks();
	}
}