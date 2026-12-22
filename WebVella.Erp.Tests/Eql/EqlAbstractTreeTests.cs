using WebVella.Erp.Api.Models;
using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

public class EqlAbstractTreeTests
{
	#region <--- Node types --->

	[Fact]
	public void EqlNodeType_KeepsTheDeclaredOrder()
	{
		Assert.Equal(
			new[] {
				EqlNodeType.Keyword, EqlNodeType.NumberValue, EqlNodeType.TextValue, EqlNodeType.ArgumentValue,
				EqlNodeType.Select, EqlNodeType.Field, EqlNodeType.RelationField, EqlNodeType.RelationWildcardField,
				EqlNodeType.WildcardField, EqlNodeType.From, EqlNodeType.Where, EqlNodeType.BinaryExpression,
				EqlNodeType.OrderBy, EqlNodeType.OrderByField, EqlNodeType.Page, EqlNodeType.PageSize
			},
			Enum.GetValues<EqlNodeType>());
	}

	[Fact]
	public void EqlKeywordNode_ReportsTheKeywordNodeType()
	{
		Assert.Equal(EqlNodeType.Keyword, new EqlKeywordNode().Type);
	}

	[Fact]
	public void EqlNumberValueNode_ReportsTheNumberValueNodeType()
	{
		Assert.Equal(EqlNodeType.NumberValue, new EqlNumberValueNode { Number = 10 }.Type);
	}

	[Fact]
	public void EqlTextValueNode_ReportsTheTextValueNodeType()
	{
		Assert.Equal(EqlNodeType.TextValue, new EqlTextValueNode { Text = "Dune" }.Type);
	}

	[Fact]
	public void EqlArgumentValueNode_ReportsTheArgumentValueNodeType()
	{
		Assert.Equal(EqlNodeType.ArgumentValue, new EqlArgumentValueNode { ArgumentName = "q" }.Type);
	}

	[Fact]
	public void EqlFieldNode_ReportsTheFieldNodeType()
	{
		Assert.Equal(EqlNodeType.Field, new EqlFieldNode { FieldName = "title" }.Type);
	}

	[Fact]
	public void EqlWildcardFieldNode_ReportsTheWildcardNodeType()
	{
		Assert.Equal(EqlNodeType.WildcardField, new EqlWildcardFieldNode().Type);
	}

	[Fact]
	public void EqlRelationFieldNode_ReportsTheRelationFieldNodeType()
	{
		Assert.Equal(EqlNodeType.RelationField, new EqlRelationFieldNode().Type);
	}

	[Fact]
	public void EqlRelationWildcardFieldNode_ReportsTheRelationWildcardNodeType()
	{
		Assert.Equal(EqlNodeType.RelationWildcardField, new EqlRelationWildcardFieldNode().Type);
	}

	[Fact]
	public void EqlFromNode_ReportsTheFromNodeType()
	{
		Assert.Equal(EqlNodeType.From, new EqlFromNode { EntityName = "book" }.Type);
	}

	[Fact]
	public void EqlWhereNode_ReportsTheWhereNodeType()
	{
		Assert.Equal(EqlNodeType.Where, new EqlWhereNode().Type);
	}

	[Fact]
	public void EqlBinaryExpressionNode_ReportsTheBinaryExpressionNodeType()
	{
		Assert.Equal(EqlNodeType.BinaryExpression, new EqlBinaryExpressionNode().Type);
	}

	[Fact]
	public void EqlOrderByNode_ReportsTheOrderByNodeType()
	{
		Assert.Equal(EqlNodeType.OrderBy, new EqlOrderByNode().Type);
	}

	[Fact]
	public void EqlOrderByFieldNode_ReportsTheOrderByFieldNodeType()
	{
		Assert.Equal(EqlNodeType.OrderByField, new EqlOrderByFieldNode().Type);
	}

	[Fact]
	public void EqlPageNode_ReportsThePageNodeType()
	{
		Assert.Equal(EqlNodeType.Page, new EqlPageNode().Type);
	}

	[Fact]
	public void EqlPageSizeNode_ReportsThePageSizeNodeType()
	{
		Assert.Equal(EqlNodeType.PageSize, new EqlPageSizeNode().Type);
	}

	[Fact]
	public void EqlSelectNode_ReportsTheSelectNodeType()
	{
		Assert.Equal(EqlNodeType.Select, new EqlSelectNode().Type);
	}

	#endregion

	#region <--- Node defaults --->

	[Fact]
	public void EqlAbstractTree_Defaults_ToNoRootNode()
	{
		Assert.Null(new EqlAbstractTree().RootNode);
	}

	[Fact]
	public void EqlSelectNode_Defaults_ToAnEmptyFieldListAndNoClauses()
	{
		EqlSelectNode node = new EqlSelectNode();

		Assert.NotNull(node.Fields);
		Assert.Empty(node.Fields);
		Assert.Null(node.From);
		Assert.Null(node.Where);
		Assert.Null(node.OrderBy);
		Assert.Null(node.Page);
		Assert.Null(node.PageSize);
	}

	[Fact]
	public void EqlOrderByNode_Defaults_ToAnEmptyFieldList()
	{
		Assert.Empty(new EqlOrderByNode().Fields);
	}

	[Fact]
	public void EqlOrderByFieldNode_Defaults_ToNoFieldNameAndNoDirection()
	{
		EqlOrderByFieldNode node = new EqlOrderByFieldNode();

		Assert.Null(node.FieldName);
		Assert.Null(node.Direction);
	}

	[Fact]
	public void EqlPageNode_Defaults_ToNoNumber()
	{
		Assert.Null(new EqlPageNode().Number);
	}

	[Fact]
	public void EqlPageSizeNode_Defaults_ToNoNumber()
	{
		Assert.Null(new EqlPageSizeNode().Number);
	}

	[Fact]
	public void EqlRelationFieldNode_Defaults_ToAnEmptyRelationList()
	{
		Assert.Empty(new EqlRelationFieldNode().Relations);
	}

	[Fact]
	public void EqlBinaryExpressionNode_Defaults_ToNoOperatorAndNoOperands()
	{
		EqlBinaryExpressionNode node = new EqlBinaryExpressionNode();

		Assert.Null(node.Operator);
		Assert.Null(node.FirstOperand);
		Assert.Null(node.SecondOperand);
	}

	[Fact]
	public void EqlWhereNode_Defaults_ToNoRootExpression()
	{
		Assert.Null(new EqlWhereNode().RootExpressionNode);
	}

	[Fact]
	public void EqlRelationInfo_StoresTheNameAndDirection()
	{
		EqlRelationInfo info = new EqlRelationInfo {
			Name = "book_author",
			Direction = EqlRelationDirectionType.OriginTarget
		};

		Assert.Equal("book_author", info.Name);
		Assert.Equal(EqlRelationDirectionType.OriginTarget, info.Direction);
	}

	[Fact]
	public void EqlRelationDirectionType_HasBothDirections()
	{
		Assert.Equal(2, Enum.GetValues<EqlRelationDirectionType>().Length);
	}

	#endregion

	#region <--- EqlFieldMeta --->

	[Fact]
	public void EqlFieldMeta_Defaults_ToNoFieldNoRelationAndNoChildren()
	{
		EqlFieldMeta meta = new EqlFieldMeta();

		Assert.Null(meta.Name);
		Assert.Null(meta.Field);
		Assert.Null(meta.Relation);
		Assert.NotNull(meta.Children);
		Assert.Empty(meta.Children);
	}

	[Fact]
	public void EqlFieldMeta_ToString_ReturnsTheName()
	{
		EqlFieldMeta meta = new EqlFieldMeta { Name = "title", Field = new TextField() };

		Assert.Equal("title", meta.ToString());
	}

	[Fact]
	public void EqlFieldMeta_HoldsARelationMetadata()
	{
		EntityRelation relation = new EntityRelation { Name = "book_author" };
		EqlFieldMeta meta = new EqlFieldMeta { Name = "book_author", Relation = relation };

		Assert.Same(relation, meta.Relation);
		Assert.Null(meta.Field);
	}

	#endregion
}