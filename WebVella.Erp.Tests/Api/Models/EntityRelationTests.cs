using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WebVella.Erp.Api.Models;

namespace WebVella.Erp.Tests.Api.Models;

public class EntityRelationTests
{
	#region <--- EntityRelationType --->

	[Theory]
	[InlineData(EntityRelationType.OneToOne, 1)]
	[InlineData(EntityRelationType.OneToMany, 2)]
	[InlineData(EntityRelationType.ManyToMany, 3)]
	public void EntityRelationType_HasTheDocumentedNumericValue(EntityRelationType type, int expected)
	{
		Assert.Equal(expected, (int)type);
	}

	[Theory]
	[InlineData(EntityRelationType.OneToOne, "(1:1) One to One")]
	[InlineData(EntityRelationType.OneToMany, "(1:N) One to Many")]
	[InlineData(EntityRelationType.ManyToMany, "(N:N) Many to Many")]
	public void EntityRelationType_CarriesItsSelectOptionLabel(EntityRelationType type, string expected)
	{
		SelectOptionAttribute[] attributes = (SelectOptionAttribute[])
			type.GetType().GetField(type.ToString())!
				.GetCustomAttributes(typeof(SelectOptionAttribute), false);

		Assert.Equal(expected, Assert.Single(attributes).Label);
	}

	#endregion

	#region <--- EntityRelation --->

	[Fact]
	public void EntityRelation_ToString_DescribesBothEndsOfTheRelation()
	{
		EntityRelation relation = new EntityRelation {
			Name = "book_author",
			OriginEntityName = "author",
			OriginFieldName = "id",
			TargetEntityName = "book",
			TargetFieldName = "author_id"
		};

		Assert.Equal("book_author org:author.id  tar:book.author_id", relation.ToString());
	}

	[Fact]
	public void EntityRelation_ToString_WithUnsetNames_StillFormats()
	{
		Assert.Equal(" org:.  tar:.", new EntityRelation().ToString());
	}

	[Fact]
	public void EntityRelation_Defaults_ToAnEmptyRelation()
	{
		EntityRelation relation = new EntityRelation();

		Assert.Equal(Guid.Empty, relation.Id);
		Assert.Null(relation.Name);
		Assert.Null(relation.Label);
		Assert.Null(relation.Description);
		Assert.False(relation.System);
		Assert.Equal(Guid.Empty, relation.OriginEntityId);
		Assert.Equal(Guid.Empty, relation.OriginFieldId);
		Assert.Equal(Guid.Empty, relation.TargetEntityId);
		Assert.Equal(Guid.Empty, relation.TargetFieldId);
	}

	[Fact]
	public void EntityRelation_SerializesWithTheApiPropertyNames()
	{
		Guid id = Guid.NewGuid();
		EntityRelation relation = new EntityRelation { Id = id, Name = "book_author", System = true };

		JObject json = JObject.Parse(JsonConvert.SerializeObject(relation));

		Assert.Equal(id.ToString(), json["id"].Value<string>());
		Assert.Equal("book_author", json["name"].Value<string>());
		Assert.Equal(true, json["system"].Value<bool>());
		Assert.NotNull(json["relationType"]);
		Assert.NotNull(json["originEntityId"]);
		Assert.NotNull(json["targetFieldName"]);
	}

	#endregion

	#region <--- Related models --->

	[Fact]
	public void EntityRelationOptionsItem_ItemTypeIsConstant()
	{
		Assert.Equal("relationOptions", EntityRelationOptionsItem.ItemType);
	}

	[Fact]
	public void EntityRelationOptionsItem_Defaults_ToNoRelation()
	{
		EntityRelationOptionsItem item = new EntityRelationOptionsItem();

		Assert.Null(item.RelationId);
		Assert.Null(item.RelationName);
		Assert.Null(item.Direction);
	}

	[Fact]
	public void EntityRelationOptions_Defaults_ToNoRelation()
	{
		EntityRelationOptions options = new EntityRelationOptions();

		Assert.Null(options.RelationId);
		Assert.Null(options.RelationName);
		Assert.Null(options.Direction);
	}

	[Fact]
	public void InputEntityRelationRecordUpdateModel_Defaults_ToNoRecordIds()
	{
		InputEntityRelationRecordUpdateModel model = new InputEntityRelationRecordUpdateModel();

		Assert.Null(model.RelationName);
		Assert.Equal(Guid.Empty, model.OriginFieldRecordId);
		Assert.Null(model.AttachTargetFieldRecordIds);
		Assert.Null(model.DetachTargetFieldRecordIds);
	}

	[Fact]
	public void InputEntityRelationRecordReverseUpdateModel_Defaults_ToNoRecordIds()
	{
		InputEntityRelationRecordReverseUpdateModel model = new InputEntityRelationRecordReverseUpdateModel();

		Assert.Null(model.RelationName);
		Assert.Equal(Guid.Empty, model.TargetFieldRecordId);
		Assert.Null(model.AttachOriginFieldRecordIds);
		Assert.Null(model.DetachOriginFieldRecordIds);
	}

	[Fact]
	public void EntityRelationResponse_InheritsTheBaseDefaults()
	{
		EntityRelationResponse response = new EntityRelationResponse();

		Assert.Null(response.Object);
		Assert.Empty(response.Errors);
	}

	[Fact]
	public void EntityRelationListResponse_InheritsTheBaseDefaults()
	{
		EntityRelationListResponse response = new EntityRelationListResponse();

		Assert.Null(response.Object);
		Assert.Empty(response.Errors);
	}

	#endregion
}