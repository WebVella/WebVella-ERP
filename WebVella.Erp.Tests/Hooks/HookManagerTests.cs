using WebVella.Erp.Api.Models;
using WebVella.Erp.Hooks;

namespace WebVella.Erp.Tests.Hooks;

/// <summary>
/// Covers <see cref="HookManager"/>: how registrations are selected by key and ordered by
/// priority, and what the assembly scan in <see cref="HookManager.RegisterHooks"/> discovers.
/// </summary>
public class HookManagerTests : HookTestBase
{
	#region <--- Selection with an empty registry --->

	[Fact]
	public void GetHookedInstances_WhenNothingIsRegistered_ReturnsAnEmptyList()
	{
		List<IErpPostCreateRecordHook> hooks = HookManager.GetHookedInstances<IErpPostCreateRecordHook>();

		Assert.NotNull(hooks);
		Assert.Empty(hooks);
	}

	[Fact]
	public void GetHookedInstances_WhenNothingIsRegistered_ReturnsANewListEachCall()
	{
		List<IErpPostCreateRecordHook> first = HookManager.GetHookedInstances<IErpPostCreateRecordHook>();
		List<IErpPostCreateRecordHook> second = HookManager.GetHookedInstances<IErpPostCreateRecordHook>();

		Assert.NotSame(first, second);
	}

	[Fact]
	public void GetHookedInstances_ForAnInterfaceThatWasNeverRegistered_ReturnsAnEmptyList()
	{
		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute(), new RecordingPostCreateRecordHook());

		List<IErpPreSearchRecordHook> hooks = HookManager.GetHookedInstances<IErpPreSearchRecordHook>();

		Assert.Empty(hooks);
	}

	#endregion

	#region <--- Key selection --->

	[Fact]
	public void GetHookedInstances_WithoutAKey_ReturnsOnlyTheHooksThatHaveNoKey()
	{
		RecordingPostCreateRecordHook keyless = new RecordingPostCreateRecordHook();
		RecordingPostCreateRecordHook keyed = new RecordingPostCreateRecordHook();

		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute(), keyless);
		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute("book"), keyed);

		List<IErpPostCreateRecordHook> hooks = HookManager.GetHookedInstances<IErpPostCreateRecordHook>();

		Assert.Same(keyless, Assert.Single(hooks));
	}

	[Fact]
	public void GetHookedInstances_WithAKey_ReturnsTheKeylessHooksAndTheMatchingOnes()
	{
		RecordingPostCreateRecordHook keyless = new RecordingPostCreateRecordHook();
		RecordingPostCreateRecordHook book = new RecordingPostCreateRecordHook();
		RecordingPostCreateRecordHook author = new RecordingPostCreateRecordHook();

		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute(), keyless);
		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute("book"), book);
		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute("author"), author);

		List<IErpPostCreateRecordHook> hooks = HookManager.GetHookedInstances<IErpPostCreateRecordHook>("book");

		Assert.Equal(2, hooks.Count);
		Assert.Same(keyless, hooks[0]);
		Assert.Same(book, hooks[1]);
	}

	[Fact]
	public void GetHookedInstances_WithAKey_ExcludesHooksThatHaveAnotherKey()
	{
		RecordingPostCreateRecordHook author = new RecordingPostCreateRecordHook();

		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute("author"), author);

		List<IErpPostCreateRecordHook> hooks = HookManager.GetHookedInstances<IErpPostCreateRecordHook>("book");

		Assert.Empty(hooks);
	}

	[Fact]
	public void GetHookedInstances_MatchesTheKeyExactly()
	{
		RecordingPostCreateRecordHook hook = new RecordingPostCreateRecordHook();

		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute("Book"), hook);

		Assert.Empty(HookManager.GetHookedInstances<IErpPostCreateRecordHook>("book"));
		Assert.Same(hook, Assert.Single(HookManager.GetHookedInstances<IErpPostCreateRecordHook>("Book")));
	}

	#endregion

	#region <--- Priority ordering --->

	[Fact]
	public void GetHookedInstances_OrdersByPriorityDescending()
	{
		RecordingPostCreateRecordHook low = new RecordingPostCreateRecordHook();
		RecordingPostCreateRecordHook middle = new RecordingPostCreateRecordHook();
		RecordingPostCreateRecordHook high = new RecordingPostCreateRecordHook();

		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute(priority: 10), low);
		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute(priority: 100), high);
		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute(priority: 50), middle);

		List<IErpPostCreateRecordHook> hooks = HookManager.GetHookedInstances<IErpPostCreateRecordHook>();

		Assert.Equal(3, hooks.Count);
		Assert.Same(high, hooks[0]);
		Assert.Same(middle, hooks[1]);
		Assert.Same(low, hooks[2]);
	}

	[Fact]
	public void GetHookedInstances_ReturnsTheKeylessHooksBeforeTheKeyedOnes_EvenWhenTheKeyedOneHasHigherPriority()
	{
		RecordingPostCreateRecordHook keyless = new RecordingPostCreateRecordHook();
		RecordingPostCreateRecordHook keyed = new RecordingPostCreateRecordHook();

		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute(), keyless);
		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute("book", 1000), keyed);

		List<IErpPostCreateRecordHook> hooks = HookManager.GetHookedInstances<IErpPostCreateRecordHook>("book");

		Assert.Equal(2, hooks.Count);
		Assert.Same(keyless, hooks[0]);
		Assert.Same(keyed, hooks[1]);
	}

	[Fact]
	public void GetHookedInstances_KeepsTheRegistrationOrderForEqualPriorities()
	{
		RecordingPostCreateRecordHook first = new RecordingPostCreateRecordHook();
		RecordingPostCreateRecordHook second = new RecordingPostCreateRecordHook();

		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute(priority: 10), first);
		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute(priority: 10), second);

		List<IErpPostCreateRecordHook> hooks = HookManager.GetHookedInstances<IErpPostCreateRecordHook>();

		Assert.Same(first, hooks[0]);
		Assert.Same(second, hooks[1]);
	}

	#endregion

	#region <--- RegisterHooks --->

	[Fact]
	public void RegisterHooks_DiscoversTheAnnotatedClassesInTheTestAssembly()
	{
		HookManager.RegisterHooks(new ErpService());

		List<IErpPostCreateRecordHook> hooks =
			HookManager.GetHookedInstances<IErpPostCreateRecordHook>(ProbeKey);

		Assert.Contains(hooks, x => x is ProbeHighPriorityPostCreateHook);
		Assert.Contains(hooks, x => x is ProbeLowPriorityPostCreateHook);
	}

	[Fact]
	public void RegisterHooks_OrdersTheDiscoveredHooksByPriorityDescending()
	{
		HookManager.RegisterHooks(new ErpService());

		List<IErpPostCreateRecordHook> hooks =
			HookManager.GetHookedInstances<IErpPostCreateRecordHook>(ProbeKey);

		Assert.Equal(2, hooks.Count);
		Assert.IsType<ProbeHighPriorityPostCreateHook>(hooks[0]);
		Assert.IsType<ProbeLowPriorityPostCreateHook>(hooks[1]);
	}

	[Fact]
	public void RegisterHooks_DoesNotDiscoverTheUnannotatedRecordingHooks()
	{
		HookManager.RegisterHooks(new ErpService());

		// The recording hooks are seeded by tests and deliberately carry no attachment attribute,
		// so the assembly scan must not pick them up.
		List<IErpPostCreateRecordHook> hooks = HookManager.GetHookedInstances<IErpPostCreateRecordHook>();

		Assert.Empty(hooks);
	}

	[Fact]
	public void RegisterHooks_CalledTwice_RegistersEveryHookOnce()
	{
		// RegisterHooks clears the registry first, so a second call replaces the registrations
		// instead of duplicating them.
		ErpService service = new ErpService();

		HookManager.RegisterHooks(service);
		HookManager.RegisterHooks(service);

		List<IErpPostCreateRecordHook> hooks =
			HookManager.GetHookedInstances<IErpPostCreateRecordHook>(ProbeKey);

		Assert.Equal(2, hooks.Count);
	}

	[Fact]
	public void RegisterHooks_IgnoresTheServiceItIsGiven()
	{
		// The parameter is never read, so null behaves exactly like a real service.
		HookManager.RegisterHooks(null!);

		List<IErpPostCreateRecordHook> hooks =
			HookManager.GetHookedInstances<IErpPostCreateRecordHook>(ProbeKey);

		Assert.Equal(2, hooks.Count);
	}

	[Fact]
	public void ClearHooks_RemovesEveryRegistration()
	{
		HookManager.RegisterHooks(new ErpService());
		Assert.NotEmpty(HookManager.GetHookedInstances<IErpPostCreateRecordHook>(ProbeKey));

		HookManager.ClearHooks();

		Assert.Empty(HookManager.GetHookedInstances<IErpPostCreateRecordHook>(ProbeKey));
	}

	#endregion

	#region <--- Skipped hook types --->

	[Fact]
	public void RegisterHooks_ReportsTheHookTypesItCouldNotInstantiate()
	{
		List<Type> skipped = HookManager.RegisterHooks(new ErpService());

		Assert.Contains(typeof(ProbeAbstractPostCreateHook), skipped);
		Assert.Contains(typeof(ProbeNoParameterlessCtorHook), skipped);
	}

	[Fact]
	public void RegisterHooks_DoesNotRegisterTheHookTypesItCouldNotInstantiate()
	{
		HookManager.RegisterHooks(new ErpService());

		// Only the two concrete probes are registered. The abstract one and the one without a
		// parameterless constructor were skipped rather than aborting the scan.
		List<IErpPostCreateRecordHook> hooks =
			HookManager.GetHookedInstances<IErpPostCreateRecordHook>(ProbeKey);

		Assert.Equal(2, hooks.Count);
	}

	[Fact]
	public void RegisterHooks_ReportsEachSkippedTypeOnlyOnce()
	{
		// ProbeNoParameterlessCtorHook implements one interface, so a single failure must not be
		// recorded more than once.
		List<Type> skipped = HookManager.RegisterHooks(new ErpService());

		Assert.Equal(1, skipped.Count(x => x == typeof(ProbeAbstractPostCreateHook)));
		Assert.Equal(1, skipped.Count(x => x == typeof(ProbeNoParameterlessCtorHook)));
	}

	[Fact]
	public void RegisterHooks_DoesNotReportTheHookTypesItDidRegister()
	{
		List<Type> skipped = HookManager.RegisterHooks(new ErpService());

		Assert.DoesNotContain(typeof(ProbeHighPriorityPostCreateHook), skipped);
		Assert.DoesNotContain(typeof(ProbeLowPriorityPostCreateHook), skipped);
	}

	#endregion

	#region <--- Instance sharing across interfaces --->

	[Fact]
	public void RegisterHooks_GivesAMultiInterfaceHookClassASeparateInstancePerInterface()
	{
		// This pins the behaviour RegisterHooks has always had: the instance is created inside the
		// interface loop, so a class implementing several hook interfaces gets a separate instance
		// for each and cannot share state between them. Deliberately preserved - changing it would
		// alter what existing multi-interface hook classes observe.
		HookManager.RegisterHooks(new ErpService());

		List<IErpPreCreateRecordHook> pre =
			HookManager.GetHookedInstances<IErpPreCreateRecordHook>(ProbeMultiKey);
		List<IErpPostCreateRecordHook> post =
			HookManager.GetHookedInstances<IErpPostCreateRecordHook>(ProbeMultiKey);

		Assert.Single(pre);
		Assert.Single(post);
		Assert.NotSame(pre[0], post[0]);
	}

	#endregion

	#region <--- Probes --->

	private const string ProbeKey = "hook_manager_probe";
	private const string ProbeMultiKey = "hook_manager_probe_multi";

	[HookAttachment(ProbeKey, 20)]
	public sealed class ProbeHighPriorityPostCreateHook : IErpPostCreateRecordHook
	{
		public void OnPostCreateRecord(string entityName, EntityRecord record)
		{
		}
	}

	[HookAttachment(ProbeKey, 5)]
	public sealed class ProbeLowPriorityPostCreateHook : IErpPostCreateRecordHook
	{
		public void OnPostCreateRecord(string entityName, EntityRecord record)
		{
		}
	}

	/// <summary>
	/// A hook class that cannot be instantiated because it is abstract. RegisterHooks must skip and
	/// report it rather than throwing, which would abort the scan for every assembly after it.
	/// </summary>
	[HookAttachment(ProbeKey)]
	public abstract class ProbeAbstractPostCreateHook : IErpPostCreateRecordHook
	{
		public abstract void OnPostCreateRecord(string entityName, EntityRecord record);
	}

	/// <summary>
	/// A hook class that cannot be instantiated because it has no parameterless constructor.
	/// </summary>
	[HookAttachment(ProbeKey)]
	public sealed class ProbeNoParameterlessCtorHook : IErpPostCreateRecordHook
	{
		public ProbeNoParameterlessCtorHook(int required)
		{
		}

		public void OnPostCreateRecord(string entityName, EntityRecord record)
		{
		}
	}

	/// <summary>
	/// Implements two hook interfaces, so the per-interface instantiation behaviour is observable.
	/// Kept on its own key so it does not perturb the priority probes above.
	/// </summary>
	[HookAttachment(ProbeMultiKey)]
	public sealed class ProbeMultiInterfaceHook : IErpPreCreateRecordHook, IErpPostCreateRecordHook
	{
		public void OnPreCreateRecord(string entityName, EntityRecord record, List<ErrorModel> errors)
		{
		}

		public void OnPostCreateRecord(string entityName, EntityRecord record)
		{
		}
	}

	#endregion
}