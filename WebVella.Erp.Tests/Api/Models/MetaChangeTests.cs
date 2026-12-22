using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WebVella.Erp.Api.Models;

namespace WebVella.Erp.Tests.Api.Models;

public class MetaChangeTests
{
	#region <--- MetaChangeResponseModel --->

	[Fact]
	public void MetaChangeResponseModel_Constructor_ReportsSuccessWithAnEmptyChangeList()
	{
		MetaChangeResponseModel model = new MetaChangeResponseModel();

		Assert.Equal("", model.Code);
		Assert.Equal("", model.Message);
		Assert.True(model.Success);
		Assert.NotNull(model.Changes);
		Assert.Empty(model.Changes);
	}

	[Fact]
	public void MetaChangeResponseModel_SerializesWithTheApiPropertyNames()
	{
		MetaChangeResponseModel model = new MetaChangeResponseModel { Code = "c1", Message = "m1" };

		JObject json = JObject.Parse(JsonConvert.SerializeObject(model));

		Assert.Equal("c1", json["code"].Value<string>());
		Assert.Equal("m1", json["message"].Value<string>());
		Assert.Equal(true, json["success"].Value<bool>());
		Assert.NotNull(json["changes"]);
	}

	#endregion

	#region <--- MetaChangeModel --->

	[Fact]
	public void MetaChangeModel_Defaults_ToANullableStringsAndAnEmptyChangeList()
	{
		MetaChangeModel model = new MetaChangeModel();

		Assert.Null(model.Element);
		Assert.Null(model.Type);
		Assert.Null(model.Name);
		Assert.NotNull(model.ChangeList);
		Assert.Empty(model.ChangeList);
	}

	[Fact]
	public void MetaChangeModel_SerializesTheChangeListUnderSnakeCase()
	{
		MetaChangeModel model = new MetaChangeModel {
			Element = "field", Type = "entity", Name = "title", ChangeList = new List<string> { "added" }
		};

		JObject json = JObject.Parse(JsonConvert.SerializeObject(model));

		Assert.Equal("field", json["element"].Value<string>());
		Assert.Equal("entity", json["type"].Value<string>());
		Assert.Equal("title", json["name"].Value<string>());
		Assert.Equal(new[] { "added" }, json["change_list"].Values<string>());
	}

	#endregion

	#region <--- UpdateCheckResponse --->

	[Fact]
	public void UpdateCheckResponse_Constructor_ReportsNoUpdate()
	{
		UpdateCheckResponse model = new UpdateCheckResponse();

		Assert.False(model.HasUpdate);
		Assert.Equal(string.Empty, model.Code);
		Assert.NotNull(model.ChangeList);
		Assert.Empty(model.ChangeList);
	}

	[Fact]
	public void UpdateCheckResponse_SerializesWithTheApiPropertyNames()
	{
		UpdateCheckResponse model = new UpdateCheckResponse {
			HasUpdate = true, Code = "c1", ChangeList = new List<string> { "a", "b" }
		};

		JObject json = JObject.Parse(JsonConvert.SerializeObject(model));

		Assert.Equal(true, json["hasUpdate"].Value<bool>());
		Assert.Equal("c1", json["code"].Value<string>());
		Assert.Equal(new[] { "a", "b" }, json["change_list"].Values<string>());
	}

	#endregion
}