using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;

namespace WebVella.Erp.Hooks
{
	public static class HookManager
	{
		private static Dictionary<Type, List<HookInfo>> hooksDict = new Dictionary<Type, List<HookInfo>>();

		/// <summary>
		/// Removes every registered hook.
		/// </summary>
		public static void ClearHooks()
		{
			hooksDict.Clear();
		}

		/// <summary>
		/// Scans the loaded assemblies for hook classes and registers them.
		/// </summary>
		/// <remarks>
		/// <para>
		/// Any existing registrations are cleared first, so calling this more than once is safe and
		/// does not duplicate hooks.
		/// </para>
		/// <para>
		/// A hook class registered with an empty <see cref="HookAttachmentAttribute.Key"/> applies to
		/// every entity and relation. Because <c>RecordManager</c> uses hook presence to decide
		/// whether to open a database transaction, a single keyless record hook causes every record
		/// write to open one.
		/// </para>
		/// <para>
		/// Hook types that cannot be instantiated are skipped instead of aborting the scan, and an
		/// assembly whose types cannot all be loaded is scanned for the types that did load. Both
		/// cases are written to the debug output.
		/// </para>
		/// </remarks>
		/// <returns>
		/// The hook types that were skipped because they could not be instantiated. The reason for
		/// each skip is written to the debug output but is not part of the returned list.
		/// </returns>
		public static List<Type> RegisterHooks()
		{
			hooksDict.Clear();
			List<Type> skippedTypes = new List<Type>();

			var assemblies = AppDomain.CurrentDomain.GetAssemblies()
							.Where(a => !(a.FullName.ToLowerInvariant().StartsWith("microsoft.")
								|| a.FullName.ToLowerInvariant().StartsWith("system.")));

			foreach (var assembly in assemblies)
			{
				// A single assembly that cannot be scanned must not stop the others from registering.
				try
				{
					foreach (Type type in LoadScanTypes(assembly))
						RegisterHookType(type, skippedTypes);
				}
				catch (Exception ex)
				{
					Debug.WriteLine($"HookManager.RegisterHooks: skipping assembly '{assembly.FullName}': {ex.Message}");
				}
			}

			return skippedTypes;
		}

		/// <summary>
		/// Scans the loaded assemblies for hook classes and registers them.
		/// </summary>
		/// <param name="service">
		/// Not used. Kept so existing callers keep compiling; the hook instances are created by
		/// <see cref="Activator.CreateInstance"/> and never receive the service.
		/// </param>
		/// <returns>
		/// The hook types that were skipped because they could not be instantiated.
		/// </returns>
		public static List<Type> RegisterHooks(ErpService service) => RegisterHooks();

		/// <summary>
		/// Returns the types registered for <typeparamref name="T"/>, keyless hooks first and then
		/// the hooks whose key matches, each group ordered by descending priority.
		/// </summary>
		public static List<T> GetHookedInstances<T>(string key = "")
		{
			var result = new List<T>();
			if (hooksDict.ContainsKey(typeof(T)))
			{
				List<HookInfo> hookObjs;
				if (hooksDict.TryGetValue(typeof(T), out hookObjs))
				{
					//1. First add all without hook keys
					foreach (var obj in hookObjs.Where(x => String.IsNullOrWhiteSpace(x.AttachAttribute.Key)).OrderByDescending(x => x.AttachAttribute.Priority))
						result.Add((T)obj.Instance);
					//2. Add all with matching keys
					if (!String.IsNullOrWhiteSpace(key))
					{
						foreach (var obj in hookObjs.Where(x => x.AttachAttribute.Key == key).OrderByDescending(x => x.AttachAttribute.Priority))
							result.Add((T)obj.Instance);
					}
				}
			}

			return result;
		}

		/// <summary>
		/// Returns the types to scan in <paramref name="assembly"/>. When some types cannot be
		/// loaded the ones that did load are still scanned, so a single broken type does not cost
		/// the whole assembly.
		/// </summary>
		private static IEnumerable<Type> LoadScanTypes(Assembly assembly)
		{
			try
			{
				return assembly.GetTypes();
			}
			catch (ReflectionTypeLoadException ex)
			{
				foreach (Exception loaderException in ex.LoaderExceptions)
					Debug.WriteLine($"HookManager.RegisterHooks: '{assembly.FullName}' could not load a type: {loaderException.Message}");

				return ex.Types.Where(t => t != null).ToArray();
			}
		}

		private static void RegisterHookType(Type type, List<Type> skippedTypes)
		{
			var attachAttributes = type.GetCustomAttributes(typeof(HookAttachmentAttribute), true);
			if (attachAttributes.Length != 1 || !type.IsClass)
				return;

			HookAttachmentAttribute attachAttribute = (HookAttachmentAttribute)attachAttributes[0];

			string instantiationProblem = GetInstantiationProblem(type);
			if (instantiationProblem != null)
			{
				Skip(type, instantiationProblem, skippedTypes);
				return;
			}

			foreach (var typeInterface in type.GetInterfaces())
			{
				var hookAttributes = typeInterface.GetCustomAttributes(typeof(HookAttribute), true);
				if (hookAttributes.Length != 1)
					continue;

				HookAttribute hookAttribute = (HookAttribute)hookAttributes[0];

				// The instance is created per interface on purpose. That is the behaviour this method
				// has always had, and changing it would alter what a hook class implementing several
				// interfaces observes: as written, such a class gets a separate instance for each
				// interface and cannot share state between them.
				object instance;
				try
				{
					instance = Activator.CreateInstance(type);
				}
				catch (Exception ex)
				{
					Skip(type, ex.Message, skippedTypes);
					return;
				}

				if (!hooksDict.ContainsKey(typeInterface))
					hooksDict[typeInterface] = new List<HookInfo>();

				hooksDict[typeInterface].Add(new HookInfo
				{
					Type = type,
					AttachAttribute = attachAttribute,
					HookAttribute = hookAttribute,
					Instance = instance
				});
			}
		}

		/// <summary>
		/// Returns why <see cref="Activator.CreateInstance"/> would fail for <paramref name="type"/>,
		/// or <c>null</c> when it would succeed.
		/// </summary>
		private static string GetInstantiationProblem(Type type)
		{
			if (type.IsAbstract)
				return "the class is abstract";

			// Both public and non public are searched so the check matches what
			// Activator.CreateInstance accepts. Internal hook classes are common in plugins.
			ConstructorInfo parameterlessConstructor = type.GetConstructor(
				BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
				binder: null,
				types: Type.EmptyTypes,
				modifiers: null);

			if (parameterlessConstructor == null)
				return "the class has no parameterless constructor";

			return null;
		}

		private static void Skip(Type type, string reason, List<Type> skippedTypes)
		{
			Debug.WriteLine($"HookManager.RegisterHooks: skipping hook '{type.FullName}': {reason}");

			if (!skippedTypes.Contains(type))
				skippedTypes.Add(type);
		}
	}
}