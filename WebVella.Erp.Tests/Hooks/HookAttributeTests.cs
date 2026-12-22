using System.Reflection;
using WebVella.Erp.Hooks;

namespace WebVella.Erp.Tests.Hooks;

/// <summary>
/// Covers the two hook attributes, the <see cref="HookInfo"/> payload they produce, and the
/// contract that every hook interface in the library is annotated so that
/// <see cref="HookManager.RegisterHooks"/> can find it.
/// </summary>
public class HookAttributeTests : HookTestBase
{
	#region <--- HookAttribute --->

	[Fact]
	public void HookAttribute_WithNoArguments_HasAnEmptyDescription()
	{
		HookAttribute attribute = new HookAttribute();

		Assert.Equal(string.Empty, attribute.Description);
	}

	[Fact]
	public void HookAttribute_WithADescription_KeepsIt()
	{
		HookAttribute attribute = new HookAttribute("Runs before a record is created.");

		Assert.Equal("Runs before a record is created.", attribute.Description);
	}

	[Fact]
	public void HookAttribute_Description_CanOnlyBeSetFromInsideTheType()
	{
		PropertyInfo description = typeof(HookAttribute).GetProperty(nameof(HookAttribute.Description))!;

		// The property is { get; private set; }, so the constructor is the only place a description
		// can be assigned and callers cannot rewrite it afterwards.
		Assert.NotNull(description.SetMethod);
		Assert.True(description.SetMethod!.IsPrivate);
	}

	[Fact]
	public void HookAttribute_IsRestrictedToInterfaces()
	{
		AttributeUsageAttribute usage = SingleAttributeUsage(typeof(HookAttribute));

		Assert.Equal(AttributeTargets.Interface, usage.ValidOn);
		Assert.False(usage.AllowMultiple);
	}

	#endregion

	#region <--- HookAttachmentAttribute --->

	[Fact]
	public void HookAttachmentAttribute_WithNoArguments_HasTheDocumentedDefaults()
	{
		HookAttachmentAttribute attribute = new HookAttachmentAttribute();

		Assert.Equal(string.Empty, attribute.Key);
		Assert.Equal(10, attribute.Priority);
	}

	[Fact]
	public void HookAttachmentAttribute_WithArguments_KeepsThem()
	{
		HookAttachmentAttribute attribute = new HookAttachmentAttribute("book", 100);

		Assert.Equal("book", attribute.Key);
		Assert.Equal(100, attribute.Priority);
	}

	[Fact]
	public void HookAttachmentAttribute_KeyAndPriority_CanOnlyBeSetFromInsideTheType()
	{
		// Both are { get; private set; }, so the constructor is the only place they can be assigned.
		PropertyInfo key = typeof(HookAttachmentAttribute).GetProperty(nameof(HookAttachmentAttribute.Key))!;
		PropertyInfo priority = typeof(HookAttachmentAttribute).GetProperty(nameof(HookAttachmentAttribute.Priority))!;

		foreach (PropertyInfo property in new[] { key, priority })
		{
			Assert.NotNull(property.SetMethod);
			Assert.True(property.SetMethod!.IsPrivate);
		}
	}

	[Fact]
	public void HookAttachmentAttribute_IsRestrictedToClasses()
	{
		AttributeUsageAttribute usage = SingleAttributeUsage(typeof(HookAttachmentAttribute));

		Assert.Equal(AttributeTargets.Class, usage.ValidOn);
		Assert.False(usage.AllowMultiple);
	}

	#endregion

	#region <--- HookInfo --->

	[Fact]
	public void HookInfo_WhenNew_EverythingIsNull()
	{
		HookInfo info = new HookInfo();

		Assert.Null(info.AttachAttribute);
		Assert.Null(info.HookAttribute);
		Assert.Null(info.Type);
		Assert.Null(info.Instance);
	}

	[Fact]
	public void HookInfo_KeepsEveryAssignedValue()
	{
		HookAttachmentAttribute attach = new HookAttachmentAttribute("book", 5);
		HookAttribute hook = new HookAttribute("a hook");
		RecordingPostCreateRecordHook instance = new RecordingPostCreateRecordHook();

		HookInfo info = new HookInfo {
			AttachAttribute = attach,
			HookAttribute = hook,
			Type = typeof(RecordingPostCreateRecordHook),
			Instance = instance
		};

		Assert.Same(attach, info.AttachAttribute);
		Assert.Same(hook, info.HookAttribute);
		Assert.Equal(typeof(RecordingPostCreateRecordHook), info.Type);
		Assert.Same(instance, info.Instance);
	}

	#endregion

	#region <--- Hook interface contract --->

	[Fact]
	public void EveryHookInterface_IsAnnotatedWithExactlyOneHookAttribute()
	{
		List<Type> hookInterfaces = HookInterfaceTypes();

		// Guards the registry contract: RegisterHooks only registers a class when the interface it
		// implements carries exactly one HookAttribute.
		Assert.Equal(12, hookInterfaces.Count);

		foreach (Type hookInterface in hookInterfaces)
		{
			HookAttribute[] attributes = (HookAttribute[])
				hookInterface.GetCustomAttributes(typeof(HookAttribute), true);

			Assert.Single(attributes);
			Assert.False(string.IsNullOrWhiteSpace(attributes[0].Description), hookInterface.Name);
		}
	}

	[Theory]
	[InlineData(typeof(IErpPreCreateRecordHook))]
	[InlineData(typeof(IErpPostCreateRecordHook))]
	[InlineData(typeof(IErpPreUpdateRecordHook))]
	[InlineData(typeof(IErpPostUpdateRecordHook))]
	[InlineData(typeof(IErpPreDeleteRecordHook))]
	[InlineData(typeof(IErpPostDeleteRecordHook))]
	[InlineData(typeof(IErpPreSearchRecordHook))]
	[InlineData(typeof(IErpPostSearchRecordHook))]
	[InlineData(typeof(IErpPreCreateManyToManyRelationHook))]
	[InlineData(typeof(IErpPostCreateManyToManyRelationHook))]
	[InlineData(typeof(IErpPreDeleteManyToManyRelationHook))]
	[InlineData(typeof(IErpPostDeleteManyToManyRelationHook))]
	public void HookInterface_DescribesWhatItHooks(Type hookInterface)
	{
		HookAttribute[] attributes = (HookAttribute[])
			hookInterface.GetCustomAttributes(typeof(HookAttribute), true);

		Assert.False(string.IsNullOrWhiteSpace(Assert.Single(attributes).Description));
	}

	#endregion

	#region <--- Helpers --->

	private static AttributeUsageAttribute SingleAttributeUsage(Type attributeType)
	{
		AttributeUsageAttribute[] attributes = (AttributeUsageAttribute[])
			attributeType.GetCustomAttributes(typeof(AttributeUsageAttribute), false);

		return Assert.Single(attributes);
	}

	private static List<Type> HookInterfaceTypes() =>
		typeof(HookManager).Assembly.GetTypes()
			.Where(x => x.IsInterface)
			.Where(x => x.GetCustomAttributes(typeof(HookAttribute), true).Length > 0)
			.OrderBy(x => x.FullName)
			.ToList();

	#endregion
}