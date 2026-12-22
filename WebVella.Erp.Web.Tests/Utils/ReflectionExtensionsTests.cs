using System.Reflection;
using WebVella.Erp.Web.Models;
using WebVella.Erp.Web.Utils;

namespace WebVella.Erp.Web.Tests.Utils;

/// <summary>
/// Covers <see cref="ReflectionExtensions"/>, the two reflection helpers the page components use to
/// read a value out of an arbitrary object by name and to describe an object as a node tree.
/// </summary>
public class ReflectionExtensionsTests
{
	#region <--- GetPropValue --->

	[Fact]
	public void GetPropValue_NullObject_ReturnsNull()
	{
		Assert.Null(((object)null!).GetPropValue("Simple"));
	}

	[Fact]
	public void GetPropValue_SimpleProperty_ReturnsItsValue()
	{
		Assert.Equal("simple", new SampleOuter().GetPropValue("Simple"));
	}

	[Fact]
	public void GetPropValue_MissingProperty_ReturnsNull()
	{
		Assert.Null(new SampleOuter().GetPropValue("NoSuchProperty"));
	}

	[Fact]
	public void GetPropValue_PrivateProperty_ReturnsNull()
	{
		// GetProperty is called without binding flags, so only public properties are visible.
		Assert.Null(new SampleOuter().GetPropValue("Private"));
	}

	[Fact]
	public void GetPropValue_IndexerProperty_ThrowsTargetParameterCountException()
	{
		// GetProperty("Item") finds the indexer, and GetValue is then called with no index
		// arguments. The caller gets an exception instead of a value or a null.
		Assert.Throws<TargetParameterCountException>(() => new SampleOuter().GetPropValue("Item"));
	}

	[Fact]
	public void GetPropValue_DottedPath_ReturnsTheNestedValue()
	{
		Assert.Equal("inner-name", new SampleOuter().GetPropValue("Nested.Name"));
		Assert.Equal(7, new SampleOuter().GetPropValue("Nested.Count"));
	}

	[Fact]
	public void GetPropValue_DottedPathThroughANullProperty_ReturnsNull()
	{
		Assert.Null(new SampleOuter().GetPropValue("NullNested.Name"));
	}

	[Fact]
	public void GetPropValue_DottedPathWithAMissingSegment_ReturnsNull()
	{
		Assert.Null(new SampleOuter().GetPropValue("Nope.Name"));
	}

	[Fact]
	public void GetPropValue_DottedPathWalksIntoBuiltInPropertiesToo()
	{
		// The traversal does not stop at the declared model, so "Simple.Length" reads the length of
		// the string rather than a model property.
		Assert.Equal(6, new SampleOuter().GetPropValue("Simple.Length"));
	}

	[Fact]
	public void GetPropValue_DottedPathWithATrailingDot_ReturnsNull()
	{
		// The empty last segment finds no property.
		Assert.Null(new SampleOuter().GetPropValue("Nested."));
	}

	[Fact]
	public void GetPropValue_EmptyPropertyName_ReturnsNull()
	{
		Assert.Null(new SampleOuter().GetPropValue(""));
	}

	[Fact]
	public void GetPropValue_PathIntoACollection_ReadsItsCount()
	{
		Assert.Equal(3, new SampleOuter().GetPropValue("Numbers.Count"));
	}

	#endregion

	#region <--- GetPropertyTree --->

	[Fact]
	public void GetPropertyTree_NullObject_ReturnsANullDataTypeNode()
	{
		ModelNode node = ((object)null!).GetPropertyTree("propName", null);

		Assert.Equal("propName", node.PageDataSourceName);
		Assert.Equal("null", node.DataType);
		Assert.Empty(node.Nodes);
	}

	[Fact]
	public void GetPropertyTree_Object_UsesThePropNameAndTheTypeAsDataType()
	{
		ModelNode node = new SampleInner().GetPropertyTree("inner", null);

		Assert.Equal("inner", node.PageDataSourceName);
		Assert.Equal("SampleInner", node.DataType);
	}

	[Fact]
	public void GetPropertyTree_Object_AddsAChildNodePerPublicProperty()
	{
		ModelNode node = new SampleInner().GetPropertyTree("inner", null);

		Assert.Equal(new[] { "Name", "Count" }, node.Nodes.Select(n => n.PageDataSourceName).ToArray());
	}

	[Fact]
	public void GetPropertyTree_NestedObject_RecursesIntoIt()
	{
		ModelNode node = new SampleOuter().GetPropertyTree("outer", null);
		ModelNode nested = node.Nodes.Single(n => n.PageDataSourceName == "Nested");

		Assert.Equal("SampleInner", nested.DataType);
		Assert.Equal(new[] { "Name", "Count" }, nested.Nodes.Select(n => n.PageDataSourceName).ToArray());
	}

	[Fact]
	public void GetPropertyTree_NullPropertyValue_BecomesANullDataTypeChild()
	{
		ModelNode node = new SampleOuter().GetPropertyTree("outer", null);
		ModelNode nullChild = node.Nodes.Single(n => n.PageDataSourceName == "NullNested");

		Assert.Equal("null", nullChild.DataType);
	}

	[Fact]
	public void GetPropertyTree_IndexerProperty_BecomesAnIndexedChild()
	{
		// Indexer properties are not read, they are reported with the literal DataType "Indexed".
		ModelNode node = new SampleOuter().GetPropertyTree("outer", null);

		Assert.Contains(node.Nodes, n => n.PageDataSourceName == "Item" && n.DataType == "Indexed");
	}

	[Fact]
	public void GetPropertyTree_ValueType_HasNoChildren()
	{
		ModelNode node = 5.GetPropertyTree("num", null);

		Assert.Equal("Int32", node.DataType);
		Assert.Empty(node.Nodes);
	}

	[Fact]
	public void GetPropertyTree_String_WalksItsBuiltInProperties()
	{
		// A string is walked like any other object, so its Chars indexer and Length show up as
		// children. Nothing marks the walk as having left the model behind.
		ModelNode node = "abc".GetPropertyTree("text", null);

		Assert.Equal("String", node.DataType);
		Assert.Contains(node.Nodes, n => n.PageDataSourceName == "Chars" && n.DataType == "Indexed");
		Assert.Contains(node.Nodes, n => n.PageDataSourceName == "Length" && n.DataType == "Int32");
	}

	[Fact]
	public void GetPropertyTree_Collection_WalksItsBuiltInProperties()
	{
		ModelNode node = new List<int> { 1, 2 }.GetPropertyTree("list", null);

		Assert.Equal("List`1", node.DataType);
		Assert.Contains(node.Nodes, n => n.PageDataSourceName == "Count" && n.DataType == "Int32");
		Assert.Contains(node.Nodes, n => n.PageDataSourceName == "Item" && n.DataType == "Indexed");
	}

	[Fact]
	public void GetPropertyTree_ResultArgument_IsNeverRead()
	{
		// The parameter is passed down on every recursive call but never used. The tree is always
		// built from scratch and the argument is left untouched.
		ModelNode sentinel = new() { PageDataSourceName = "SENTINEL", DataType = "SENTINEL" };

		ModelNode node = new SampleInner().GetPropertyTree("inner", sentinel);

		Assert.NotSame(sentinel, node);
		Assert.Equal("SENTINEL", sentinel.PageDataSourceName);
		Assert.Equal("SENTINEL", sentinel.DataType);
	}

	[Fact]
	public void GetPropertyTree_Array_TerminatesAndMarksTheBackReferenceAsACycle()
	{
		// System.Array exposes a SyncRoot property that returns the array itself. Without a cycle
		// guard, walking any array recursed array -> SyncRoot -> array forever and ended in a
		// StackOverflowException, which is not catchable and takes the process down.
		ModelNode node = new[] { "a", "b" }.GetPropertyTree("list", null);

		Assert.Equal("String[]", node.DataType);
		Assert.Contains(node.Nodes, n => n.PageDataSourceName == "SyncRoot" && n.DataType == "cycle");
	}

	[Fact]
	public void GetPropertyTree_Array_StillWalksItsOtherProperties()
	{
		// The cycle guard stops the back reference only, the rest of the array is described as usual.
		ModelNode node = new[] { "a", "b" }.GetPropertyTree("list", null);

		Assert.Contains(node.Nodes, n => n.PageDataSourceName == "Length" && n.DataType == "Int32");
		Assert.Contains(node.Nodes, n => n.PageDataSourceName == "Rank" && n.DataType == "Int32");
	}

	[Fact]
	public void GetPropertyTree_SelfReferencingObject_TerminatesWithACycleNode()
	{
		SampleCyclic cyclic = new();
		cyclic.Self = cyclic;

		ModelNode node = cyclic.GetPropertyTree("cyclic", null);

		Assert.Equal("SampleCyclic", node.DataType);
		Assert.Contains(node.Nodes, n => n.PageDataSourceName == "Self" && n.DataType == "cycle");
	}

	[Fact]
	public void GetPropertyTree_MutuallyReferencingObjects_Terminate()
	{
		SampleCyclic a = new();
		SampleCyclic b = new() { Self = a };
		a.Self = b;

		ModelNode node = a.GetPropertyTree("a", null);

		// a -> b -> a, so the second visit to a is the one that stops.
		Assert.Contains(node.Nodes, n => n.PageDataSourceName == "Self" && n.DataType == "SampleCyclic");
		Assert.Equal(
			"cycle",
			node.Nodes.Single(n => n.PageDataSourceName == "Self")
				.Nodes.Single(n => n.PageDataSourceName == "Self").DataType);
	}

	[Fact]
	public void GetPropertyTree_SameObjectUnderTwoParents_IsWalkedTwice()
	{
		// The guard is per path, not per walk, so an object that appears under two different parents
		// is described under both. Only a reference that is an ancestor of itself is a cycle.
		SampleShared shared = new();
		SampleDiamond root = new()
		{
			Left = new SampleBranch { Item = shared },
			Right = new SampleBranch { Item = shared }
		};

		ModelNode node = root.GetPropertyTree("root", null);

		ModelNode left = node.Nodes.Single(n => n.PageDataSourceName == "Left");
		ModelNode right = node.Nodes.Single(n => n.PageDataSourceName == "Right");

		Assert.Equal("SampleShared", left.Nodes.Single(n => n.PageDataSourceName == "Item").DataType);
		Assert.Equal("SampleShared", right.Nodes.Single(n => n.PageDataSourceName == "Item").DataType);
	}

	#endregion

	#region <--- Helpers --->

	public class SampleInner
	{
		public string Name { get; set; } = "inner-name";
		public int Count { get; set; } = 7;
	}

	public class SampleOuter
	{
		public string Simple { get; set; } = "simple";
		public SampleInner Nested { get; set; } = new();
		public SampleInner NullNested { get; set; } = null!;
		public List<int> Numbers { get; set; } = new() { 1, 2, 3 };
		public string this[int index] => "indexed";
		private string Private { get; set; } = "private-value";
	}

	public class SampleCyclic
	{
		public string Name { get; set; } = "cyclic";
		public SampleCyclic? Self { get; set; }
	}

	public class SampleShared
	{
		public string Value { get; set; } = "shared";
	}

	public class SampleBranch
	{
		public SampleShared Item { get; set; } = new();
	}

	public class SampleDiamond
	{
		public SampleBranch Left { get; set; } = new();
		public SampleBranch Right { get; set; } = new();
	}

	#endregion
}