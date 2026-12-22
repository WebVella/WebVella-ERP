using System.Reflection;
using System.Runtime.ExceptionServices;
using WebVella.Erp.Api.Models;
using WebVella.Erp.Eql;
using WebVella.Erp.Hooks;

namespace WebVella.Erp.Tests.Hooks;

/// <summary>
/// Covers <c>RecordHookManager</c>: which registrations it considers, how it dispatches to them,
/// and the argument guards each entry point applies.
///
/// The class is <c>internal</c> and the project has no <c>InternalsVisibleTo</c>, so everything goes
/// through reflection. <see cref="RequiredMethod"/> fails loudly if a name stops existing, so a
/// rename in the library shows up as a test failure rather than a silently skipped assertion.
/// </summary>
public class RecordHookManagerTests : HookTestBase
{
	private const string Entity = "unit_test_entity";
	private const string Relation = "unit_test_relation";

	private static readonly Type Manager =
		typeof(HookManager).Assembly.GetType("WebVella.Erp.Hooks.RecordHookManager")
		?? throw new InvalidOperationException(
			"RecordHookManager was not found. The test needs updating.");

	#region <--- ContainsAnyHooksForEntity --->

	[Fact]
	public void ContainsAnyHooksForEntity_WhenNothingIsRegistered_ReturnsFalse()
	{
		Assert.False(ContainsAnyHooksForEntity(Entity));
	}

	[Theory]
	[InlineData(typeof(IErpPreCreateRecordHook), typeof(RecordingPreCreateRecordHook))]
	[InlineData(typeof(IErpPostCreateRecordHook), typeof(RecordingPostCreateRecordHook))]
	[InlineData(typeof(IErpPreUpdateRecordHook), typeof(RecordingPreUpdateRecordHook))]
	[InlineData(typeof(IErpPostUpdateRecordHook), typeof(RecordingPostUpdateRecordHook))]
	[InlineData(typeof(IErpPreDeleteRecordHook), typeof(RecordingPreDeleteRecordHook))]
	[InlineData(typeof(IErpPostDeleteRecordHook), typeof(RecordingPostDeleteRecordHook))]
	[InlineData(typeof(IErpPreSearchRecordHook), typeof(RecordingPreSearchRecordHook))]
	[InlineData(typeof(IErpPostSearchRecordHook), typeof(RecordingPostSearchRecordHook))]
	public void ContainsAnyHooksForEntity_WhenAHookIsRegisteredForThatEntity_ReturnsTrue(
		Type hookInterface, Type fakeType)
	{
		Seed(hookInterface, new HookAttachmentAttribute(Entity), Activator.CreateInstance(fakeType)!);

		Assert.True(ContainsAnyHooksForEntity(Entity));
	}

	[Fact]
	public void ContainsAnyHooksForEntity_CountsHooksThatHaveNoKey()
	{
		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute(), new RecordingPostCreateRecordHook());

		Assert.True(ContainsAnyHooksForEntity(Entity));
	}

	[Fact]
	public void ContainsAnyHooksForEntity_IgnoresHooksForAnotherEntity()
	{
		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute("another_entity"), new RecordingPostCreateRecordHook());

		Assert.False(ContainsAnyHooksForEntity(Entity));
	}

	[Fact]
	public void ContainsAnyHooksForEntity_IgnoresTheManyToManyRelationHooks()
	{
		// ContainsAnyHooksForEntity checks eight record hooks and none of the four relation hooks,
		// so a relation-only registration reads as "no hooks" even though the record manager would
		// still find them if it asked.
		Seed<IErpPreCreateManyToManyRelationHook>(new HookAttachmentAttribute(Entity), new RecordingPreCreateManyToManyRelationHook());
		Seed<IErpPostCreateManyToManyRelationHook>(new HookAttachmentAttribute(Entity), new RecordingPostCreateManyToManyRelationHook());
		Seed<IErpPreDeleteManyToManyRelationHook>(new HookAttachmentAttribute(Entity), new RecordingPreDeleteManyToManyRelationHook());
		Seed<IErpPostDeleteManyToManyRelationHook>(new HookAttachmentAttribute(Entity), new RecordingPostDeleteManyToManyRelationHook());

		Assert.False(ContainsAnyHooksForEntity(Entity));
	}

	#endregion

	#region <--- ContainsAnyHooksForRelation --->

	[Fact]
	public void ContainsAnyHooksForRelation_WhenNothingIsRegistered_ReturnsFalse()
	{
		Assert.False(ContainsAnyHooksForRelation(Relation));
	}

	[Theory]
	[InlineData(typeof(IErpPreCreateManyToManyRelationHook), typeof(RecordingPreCreateManyToManyRelationHook))]
	[InlineData(typeof(IErpPostCreateManyToManyRelationHook), typeof(RecordingPostCreateManyToManyRelationHook))]
	[InlineData(typeof(IErpPreDeleteManyToManyRelationHook), typeof(RecordingPreDeleteManyToManyRelationHook))]
	[InlineData(typeof(IErpPostDeleteManyToManyRelationHook), typeof(RecordingPostDeleteManyToManyRelationHook))]
	public void ContainsAnyHooksForRelation_WhenAHookIsRegisteredForThatRelation_ReturnsTrue(
		Type hookInterface, Type fakeType)
	{
		Seed(hookInterface, new HookAttachmentAttribute(Relation), Activator.CreateInstance(fakeType)!);

		Assert.True(ContainsAnyHooksForRelation(Relation));
	}

	[Fact]
	public void ContainsAnyHooksForRelation_CountsHooksThatHaveNoKey()
	{
		Seed<IErpPreCreateManyToManyRelationHook>(new HookAttachmentAttribute(), new RecordingPreCreateManyToManyRelationHook());

		Assert.True(ContainsAnyHooksForRelation(Relation));
	}

	[Fact]
	public void ContainsAnyHooksForRelation_IgnoresHooksForAnotherRelation()
	{
		Seed<IErpPreCreateManyToManyRelationHook>(new HookAttachmentAttribute("another_relation"), new RecordingPreCreateManyToManyRelationHook());

		Assert.False(ContainsAnyHooksForRelation(Relation));
	}

	[Fact]
	public void ContainsAnyHooksForRelation_IgnoresTheRecordHooks()
	{
		Seed<IErpPreCreateRecordHook>(new HookAttachmentAttribute(Relation), new RecordingPreCreateRecordHook());
		Seed<IErpPostSearchRecordHook>(new HookAttachmentAttribute(Relation), new RecordingPostSearchRecordHook());

		Assert.False(ContainsAnyHooksForRelation(Relation));
	}

	#endregion

	#region <--- Record dispatch --->

	[Fact]
	public void ExecutePreCreateRecordHooks_PassesTheArgumentsToEveryHook()
	{
		RecordingPreCreateRecordHook first = new RecordingPreCreateRecordHook();
		RecordingPreCreateRecordHook second = new RecordingPreCreateRecordHook();
		Seed<IErpPreCreateRecordHook>(new HookAttachmentAttribute(Entity), first, second);

		EntityRecord record = new EntityRecord();
		List<ErrorModel> errors = new List<ErrorModel>();

		Invoke("ExecutePreCreateRecordHooks", Entity, record, errors);

		foreach (RecordingPreCreateRecordHook hook in new[] { first, second })
		{
			Assert.Equal(1, hook.CallCount);
			Assert.Equal(Entity, hook.EntityName);
			Assert.Same(record, hook.Record);
			Assert.Same(errors, hook.Errors);
		}
	}

	[Fact]
	public void ExecutePostCreateRecordHooks_PassesTheArgumentsToEveryHook()
	{
		RecordingPostCreateRecordHook hook = new RecordingPostCreateRecordHook();
		Seed<IErpPostCreateRecordHook>(new HookAttachmentAttribute(Entity), hook);

		EntityRecord record = new EntityRecord();

		Invoke("ExecutePostCreateRecordHooks", Entity, record);

		Assert.Equal(1, hook.CallCount);
		Assert.Equal(Entity, hook.EntityName);
		Assert.Same(record, hook.Record);
	}

	[Fact]
	public void ExecutePreUpdateRecordHooks_PassesTheArgumentsToEveryHook()
	{
		RecordingPreUpdateRecordHook hook = new RecordingPreUpdateRecordHook();
		Seed<IErpPreUpdateRecordHook>(new HookAttachmentAttribute(Entity), hook);

		EntityRecord record = new EntityRecord();
		List<ErrorModel> errors = new List<ErrorModel>();

		Invoke("ExecutePreUpdateRecordHooks", Entity, record, errors);

		Assert.Equal(1, hook.CallCount);
		Assert.Equal(Entity, hook.EntityName);
		Assert.Same(record, hook.Record);
		Assert.Same(errors, hook.Errors);
	}

	[Fact]
	public void ExecutePostUpdateRecordHooks_PassesTheArgumentsToEveryHook()
	{
		RecordingPostUpdateRecordHook hook = new RecordingPostUpdateRecordHook();
		Seed<IErpPostUpdateRecordHook>(new HookAttachmentAttribute(Entity), hook);

		EntityRecord record = new EntityRecord();

		Invoke("ExecutePostUpdateRecordHooks", Entity, record);

		Assert.Equal(1, hook.CallCount);
		Assert.Equal(Entity, hook.EntityName);
		Assert.Same(record, hook.Record);
	}

	[Fact]
	public void ExecutePreDeleteRecordHooks_PassesTheArgumentsToEveryHook()
	{
		RecordingPreDeleteRecordHook hook = new RecordingPreDeleteRecordHook();
		Seed<IErpPreDeleteRecordHook>(new HookAttachmentAttribute(Entity), hook);

		EntityRecord record = new EntityRecord();
		List<ErrorModel> errors = new List<ErrorModel>();

		Invoke("ExecutePreDeleteRecordHooks", Entity, record, errors);

		Assert.Equal(1, hook.CallCount);
		Assert.Equal(Entity, hook.EntityName);
		Assert.Same(record, hook.Record);
		Assert.Same(errors, hook.Errors);
	}

	[Fact]
	public void ExecutePostDeleteRecordHooks_PassesTheArgumentsToEveryHook()
	{
		RecordingPostDeleteRecordHook hook = new RecordingPostDeleteRecordHook();
		Seed<IErpPostDeleteRecordHook>(new HookAttachmentAttribute(Entity), hook);

		EntityRecord record = new EntityRecord();

		Invoke("ExecutePostDeleteRecordHooks", Entity, record);

		Assert.Equal(1, hook.CallCount);
		Assert.Equal(Entity, hook.EntityName);
		Assert.Same(record, hook.Record);
	}

	[Fact]
	public void ExecutePreSearchRecordHooks_PassesTheTreeAndErrorsToEveryHook()
	{
		RecordingPreSearchRecordHook hook = new RecordingPreSearchRecordHook();
		Seed<IErpPreSearchRecordHook>(new HookAttachmentAttribute(Entity), hook);

		EqlSelectNode tree = new EqlSelectNode();
		List<EqlError> errors = new List<EqlError>();

		Invoke("ExecutePreSearchRecordHooks", Entity, tree, errors);

		Assert.Equal(1, hook.CallCount);
		Assert.Equal(Entity, hook.EntityName);
		Assert.Same(tree, hook.Tree);
		Assert.Same(errors, hook.Errors);
	}

	[Fact]
	public void ExecutePostSearchRecordHooks_PassesTheRecordsToEveryHook()
	{
		RecordingPostSearchRecordHook hook = new RecordingPostSearchRecordHook();
		Seed<IErpPostSearchRecordHook>(new HookAttachmentAttribute(Entity), hook);

		List<EntityRecord> records = new List<EntityRecord> { new EntityRecord() };

		Invoke("ExecutePostSearchRecordHooks", Entity, records);

		Assert.Equal(1, hook.CallCount);
		Assert.Equal(Entity, hook.EntityName);
		Assert.Same(records, hook.Records);
	}

	[Fact]
	public void ExecutePreCreateManyToManyRelationHook_PassesTheArgumentsToEveryHook()
	{
		RecordingPreCreateManyToManyRelationHook hook = new RecordingPreCreateManyToManyRelationHook();
		Seed<IErpPreCreateManyToManyRelationHook>(new HookAttachmentAttribute(Relation), hook);

		Guid originId = Guid.NewGuid();
		Guid targetId = Guid.NewGuid();
		List<ErrorModel> errors = new List<ErrorModel>();

		Invoke("ExecutePreCreateManyToManyRelationHook", Relation, originId, targetId, errors);

		Assert.Equal(1, hook.CallCount);
		Assert.Equal(Relation, hook.RelationName);
		Assert.Equal(originId, hook.OriginId);
		Assert.Equal(targetId, hook.TargetId);
		Assert.Same(errors, hook.Errors);
	}

	[Fact]
	public void ExecutePostCreateManyToManyRelationHook_PassesTheArgumentsToEveryHook()
	{
		RecordingPostCreateManyToManyRelationHook hook = new RecordingPostCreateManyToManyRelationHook();
		Seed<IErpPostCreateManyToManyRelationHook>(new HookAttachmentAttribute(Relation), hook);

		Guid originId = Guid.NewGuid();
		Guid targetId = Guid.NewGuid();

		Invoke("ExecutePostCreateManyToManyRelationHook", Relation, originId, targetId);

		Assert.Equal(1, hook.CallCount);
		Assert.Equal(Relation, hook.RelationName);
		Assert.Equal(originId, hook.OriginId);
		Assert.Equal(targetId, hook.TargetId);
	}

	[Fact]
	public void ExecutePreDeleteManyToManyRelationHook_PassesTheNullableIdsToEveryHook()
	{
		RecordingPreDeleteManyToManyRelationHook hook = new RecordingPreDeleteManyToManyRelationHook();
		Seed<IErpPreDeleteManyToManyRelationHook>(new HookAttachmentAttribute(Relation), hook);

		Guid originId = Guid.NewGuid();
		List<ErrorModel> errors = new List<ErrorModel>();

		Invoke("ExecutePreDeleteManyToManyRelationHook", Relation, originId, null, errors);

		Assert.Equal(1, hook.CallCount);
		Assert.Equal(Relation, hook.RelationName);
		Assert.Equal(originId, hook.OriginId);
		Assert.Null(hook.TargetId);
		Assert.Same(errors, hook.Errors);
	}

	[Fact]
	public void ExecutePostDeleteManyToManyRelationHook_PassesTheNullableIdsToEveryHook()
	{
		RecordingPostDeleteManyToManyRelationHook hook = new RecordingPostDeleteManyToManyRelationHook();
		Seed<IErpPostDeleteManyToManyRelationHook>(new HookAttachmentAttribute(Relation), hook);

		Invoke("ExecutePostDeleteManyToManyRelationHook", Relation, null, null);

		Assert.Equal(1, hook.CallCount);
		Assert.Equal(Relation, hook.RelationName);
		Assert.Null(hook.OriginId);
		Assert.Null(hook.TargetId);
	}

	#endregion

	#region <--- Dispatch ordering and failure --->

	[Fact]
	public void ExecutePreCreateRecordHooks_CallsTheHooksInPriorityOrder()
	{
		List<string> trace = new List<string>();
		Seed<IErpPreCreateRecordHook>(new HookAttachmentAttribute(Entity, 10), new TracingPreCreateRecordHook("keyed-low", trace));
		Seed<IErpPreCreateRecordHook>(new HookAttachmentAttribute(Entity, 100), new TracingPreCreateRecordHook("keyed-high", trace));
		Seed<IErpPreCreateRecordHook>(new HookAttachmentAttribute(), new TracingPreCreateRecordHook("keyless", trace));

		Invoke("ExecutePreCreateRecordHooks", Entity, new EntityRecord(), new List<ErrorModel>());

		// Keyless hooks run first, then the keyed ones by descending priority.
		Assert.Equal(new[] { "keyless", "keyed-high", "keyed-low" }, trace);
	}

	[Fact]
	public void ExecutePreCreateRecordHooks_StopsAtTheFirstHookThatThrows()
	{
		// The dispatch loop has no try/catch, so one failing hook both aborts the call and leaves
		// the remaining hooks unrun.
		RecordingPreCreateRecordHook after = new RecordingPreCreateRecordHook();
		Seed<IErpPreCreateRecordHook>(new HookAttachmentAttribute(Entity, 100), new ThrowingPreCreateRecordHook());
		Seed<IErpPreCreateRecordHook>(new HookAttachmentAttribute(Entity, 10), after);

		InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
			() => Invoke("ExecutePreCreateRecordHooks", Entity, new EntityRecord(), new List<ErrorModel>()));

		Assert.Equal("hook failed", exception.Message);
		Assert.Equal(0, after.CallCount);
	}

	[Fact]
	public void ExecutePreCreateRecordHooks_LetsAHookAddErrorsThatTheCallerSees()
	{
		// The errors list is passed by reference, which is how a hook rejects the operation.
		Seed<IErpPreCreateRecordHook>(
			new HookAttachmentAttribute(Entity),
			new RejectingPreCreateRecordHook("name is required"));

		List<ErrorModel> errors = new List<ErrorModel>();

		Invoke("ExecutePreCreateRecordHooks", Entity, new EntityRecord(), errors);

		Assert.Single(errors);
	}

	[Fact]
	public void ExecutePreCreateRecordHooks_WhenNothingIsRegistered_DoesNothing()
	{
		Invoke("ExecutePreCreateRecordHooks", Entity, new EntityRecord(), new List<ErrorModel>());
	}

	[Fact]
	public void ExecutePreSearchRecordHooks_AllowsANullErrorsList()
	{
		// Unlike the create/update/delete guards, the search entry points do not check the errors
		// argument at all.
		RecordingPreSearchRecordHook hook = new RecordingPreSearchRecordHook();
		Seed<IErpPreSearchRecordHook>(new HookAttachmentAttribute(Entity), hook);

		Invoke("ExecutePreSearchRecordHooks", Entity, new EqlSelectNode(), null!);

		Assert.Equal(1, hook.CallCount);
		Assert.Null(hook.Errors);
	}

	#endregion

	#region <--- Argument guards --->

	[Theory]
	[InlineData("ExecutePreCreateRecordHooks", "entityName")]
	[InlineData("ExecutePostCreateRecordHooks", "entityName")]
	[InlineData("ExecutePreUpdateRecordHooks", "entityName")]
	[InlineData("ExecutePostUpdateRecordHooks", "entityName")]
	[InlineData("ExecutePreDeleteRecordHooks", "entityName")]
	[InlineData("ExecutePostDeleteRecordHooks", "entityName")]
	[InlineData("ExecutePreSearchRecordHooks", "entityName")]
	[InlineData("ExecutePostSearchRecordHooks", "entityName")]
	[InlineData("ExecutePreCreateManyToManyRelationHook", "relationName")]
	[InlineData("ExecutePostCreateManyToManyRelationHook", "relationName")]
	[InlineData("ExecutePreDeleteManyToManyRelationHook", "relationName")]
	[InlineData("ExecutePostDeleteManyToManyRelationHook", "relationName")]
	public void ExecuteHooks_WithABlankName_ThrowsArgumentException(string methodName, string parameterName)
	{
		MethodInfo method = RequiredMethod(methodName);

		ArgumentException exception = Assert.Throws<ArgumentException>(
			() => Invoke(method, BuildArguments(method, blankName: true)));

		// The guard names the parameter it rejected, so a caller can tell which argument was blank.
		Assert.Equal(parameterName, exception.ParamName);
	}

	[Theory]
	[InlineData("ExecutePreCreateRecordHooks")]
	[InlineData("ExecutePreUpdateRecordHooks")]
	[InlineData("ExecutePreDeleteRecordHooks")]
	[InlineData("ExecutePreCreateManyToManyRelationHook")]
	[InlineData("ExecutePreDeleteManyToManyRelationHook")]
	public void ExecuteHooks_WithANullErrorsList_ThrowsArgumentNullException(string methodName)
	{
		MethodInfo method = RequiredMethod(methodName);
		object?[] arguments = BuildArguments(method, blankName: false);

		for (int i = 0; i < arguments.Length; i++)
			if (arguments[i] is List<ErrorModel>)
				arguments[i] = null;

		ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
			() => Invoke(method, arguments));

		// Unlike the ArgumentException guards, ArgumentNullException's single string constructor
		// takes the parameter name, so these ones do identify the argument.
		Assert.Equal("errors", exception.ParamName);
	}

	[Theory]
	[InlineData("")]
	[InlineData(" ")]
	[InlineData("\t")]
	public void ExecutePreCreateRecordHooks_WithAWhitespaceName_ThrowsArgumentException(string entityName)
	{
		MethodInfo method = RequiredMethod("ExecutePreCreateRecordHooks");

		Assert.Throws<ArgumentException>(
			() => Invoke(method, entityName, new EntityRecord(), new List<ErrorModel>()));
	}

	#endregion

	#region <--- Reflection helpers --->

	private static MethodInfo RequiredMethod(string name) =>
		Manager.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
		?? throw new InvalidOperationException($"RecordHookManager.{name} was not found. The test needs updating.");

	private static object? RawInvoke(string methodName, params object?[] arguments)
	{
		try
		{
			return RequiredMethod(methodName).Invoke(null, arguments);
		}
		catch (TargetInvocationException exception) when (exception.InnerException != null)
		{
			// Rethrow the real exception so Assert.Throws sees the guard the test is about.
			ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
			return null;
		}
	}

	private static void Invoke(string methodName, params object?[] arguments) => RawInvoke(methodName, arguments);

	private static void Invoke(MethodInfo method, params object?[] arguments)
	{
		try
		{
			method.Invoke(null, arguments);
		}
		catch (TargetInvocationException exception) when (exception.InnerException != null)
		{
			ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
		}
	}

	private static bool ContainsAnyHooksForEntity(string entityName) =>
		(bool)RawInvoke(nameof(ContainsAnyHooksForEntity), entityName)!;

	private static bool ContainsAnyHooksForRelation(string relationName) =>
		(bool)RawInvoke(nameof(ContainsAnyHooksForRelation), relationName)!;

	/// <summary>
	/// Builds plausible arguments for an <c>Execute*</c> method from its signature, so the guard
	/// theories do not have to repeat each method's parameter list.
	/// </summary>
	private static object?[] BuildArguments(MethodInfo method, bool blankName)
	{
		ParameterInfo[] parameters = method.GetParameters();
		object?[] arguments = new object?[parameters.Length];

		for (int i = 0; i < parameters.Length; i++)
		{
			Type type = parameters[i].ParameterType;

			if (type == typeof(string))
				arguments[i] = blankName ? "" : Entity;
			else if (type == typeof(Guid))
				arguments[i] = Guid.NewGuid();
			else if (type == typeof(Guid?))
				arguments[i] = null;
			else if (type == typeof(EqlSelectNode))
				arguments[i] = new EqlSelectNode();
			else if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
				arguments[i] = Activator.CreateInstance(type);
			else
				arguments[i] = null;
		}

		return arguments;
	}

	#endregion

	#region <--- Local fakes --->

	private sealed class TracingPreCreateRecordHook : IErpPreCreateRecordHook
	{
		private readonly string _label;
		private readonly List<string> _trace;

		public TracingPreCreateRecordHook(string label, List<string> trace)
		{
			_label = label;
			_trace = trace;
		}

		public void OnPreCreateRecord(string entityName, EntityRecord record, List<ErrorModel> errors) =>
			_trace.Add(_label);
	}

	private sealed class ThrowingPreCreateRecordHook : IErpPreCreateRecordHook
	{
		public void OnPreCreateRecord(string entityName, EntityRecord record, List<ErrorModel> errors) =>
			throw new InvalidOperationException("hook failed");
	}

	private sealed class RejectingPreCreateRecordHook : IErpPreCreateRecordHook
	{
		private readonly string _message;

		public RejectingPreCreateRecordHook(string message) => _message = message;

		public void OnPreCreateRecord(string entityName, EntityRecord record, List<ErrorModel> errors) =>
			errors.Add(new ErrorModel { Message = _message });
	}

	#endregion
}