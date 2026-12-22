using System.Reflection;
using WebVella.Erp.Api.Models;
using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

/// <summary>
/// Seeds the entity/relation metadata cache of the WebVella.Erp library so that
/// <see cref="EqlBuilder"/> can build SQL from an in-memory model instead of reading
/// it from PostgreSQL.
///
/// The cache lives in the internal <c>WebVella.Erp.Api.Cache</c> class. It is reached
/// through reflection on purpose: the alternative would be adding an
/// <c>InternalsVisibleTo</c> attribute to the shipped library assembly.
///
/// The cache is a process wide static, so every test that seeds it has to run in the
/// same xUnit collection (see <see cref="EqlTestCollection"/>) and has to clear it
/// again when it is done.
/// </summary>
internal static class EqlMetadataCache
{
	private static readonly MethodInfo AddEntitiesMethod = ResolveMethod("AddEntities");
	private static readonly MethodInfo AddRelationsMethod = ResolveMethod("AddRelations");
	private static readonly MethodInfo ClearMethod = ResolveMethod("Clear");

	public static void SetEntities(List<Entity> entities)
	{
		AddEntitiesMethod.Invoke(null, new object[] { entities });
	}

	public static void SetRelations(List<EntityRelation> relations)
	{
		AddRelationsMethod.Invoke(null, new object[] { relations });
	}

	public static void Clear()
	{
		ClearMethod.Invoke(null, null);
	}

	private static MethodInfo ResolveMethod(string name)
	{
		Type? cacheType = typeof(EqlBuilder).Assembly.GetType("WebVella.Erp.Api.Cache");
		MethodInfo? method = cacheType?.GetMethod(name, BindingFlags.Public | BindingFlags.Static);

		if (method == null)
			throw new InvalidOperationException(
				$"Could not resolve internal method 'WebVella.Erp.Api.Cache.{name}'. " +
				"The library layout changed and the EQL SQL tests need to be updated.");

		return method;
	}
}