using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Reflection;
using System.Text;
using WebVella.Erp.Api.Models;
using WebVella.Erp.Web.Models;

namespace WebVella.Erp.Web.Utils
{
	public static class ReflectionExtensions
	{
		public static Object GetPropValue(this Object obj, String propName)
		{
			if (obj == null) {
				return null;
			}
			string[] nameParts = propName.Split('.');
			if (nameParts.Length == 1)
			{
				var objType = obj.GetType();
				if (objType == null) return null;
				var property = objType.GetProperty(propName);
				if (property == null) return null;

				return property.GetValue(obj, null);
			}

			foreach (String part in nameParts)
			{
				if (obj == null) { return null; }

				Type type = obj.GetType();
				PropertyInfo info = null;
				if (obj is ViewDataDictionary)
				{
					var propertyValues = (ViewDataDictionary)obj;
					info = obj.GetType().GetProperty(part, typeof(PageModel));
				}
				else
				{
					info = type.GetProperty(part);
				}
				if (info == null) { return null; }
				obj = info.GetValue(obj, null);
			}
			return obj;
		}

		public static ModelNode GetPropertyTree(this Object obj, String propName, ModelNode result)
		{
			return GetPropertyTree(obj, propName, result, new HashSet<object>(ReferenceEqualityComparer.Instance));
		}

		private static ModelNode GetPropertyTree(Object obj, String propName, ModelNode result, HashSet<object> visited)
		{
			if (obj == null)
			{
				return new ModelNode()
				{
					PageDataSourceName = propName,
					DataType = "null"
				};
			}

			// Only reference types that are not strings are tracked. Value types are boxed fresh on
			// every read and strings are immutable, so neither can take part in a cycle, and tracking
			// them would add false positives because interned string literals share a reference.
			bool trackCycle = obj is not String and not ValueType;
			if (trackCycle && !visited.Add(obj))
			{
				return new ModelNode()
				{
					PageDataSourceName = propName,
					DataType = "cycle"
				};
			}

			Type objType = obj.GetType();
			PropertyInfo[] properties = objType.GetProperties();
			var modelNode = new ModelNode()
			{
				PageDataSourceName = propName,
				DataType = objType.Name
			};

			foreach (var property in properties)
			{
				if (property.GetIndexParameters().Length == 0)
				{
					var node = GetPropertyTree(property.GetValue(obj), property.Name, result, visited);
					if (node == null)
					{
						modelNode.Nodes.Add(new ModelNode()
						{
							PageDataSourceName = propName,
							DataType = "null"
						});
					}
					else
					{
						modelNode.Nodes.Add(node);

					}
				}
				else
				{
					modelNode.Nodes.Add(new ModelNode()
					{
						PageDataSourceName = property.Name,
						DataType = "Indexed"
					});
				}
			}

			// Removed on the way out, so the same object can still appear under a different parent.
			if (trackCycle)
				visited.Remove(obj);

			return modelNode;
		}
	}
}
