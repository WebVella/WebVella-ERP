using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WebVella.Erp.Api.Models;

namespace WebVella.Erp.Tests.Api.Models;

public class BaseResponseModelTests
{
	#region <--- Constructor defaults --->

	[Fact]
	public void BaseResponseModel_Constructor_InitializesTheCollectionsAndStatusCode()
	{
		BaseResponseModel model = new BaseResponseModel();

		Assert.Null(model.Hash);
		Assert.NotNull(model.Errors);
		Assert.Empty(model.Errors);
		Assert.NotNull(model.AccessWarnings);
		Assert.Empty(model.AccessWarnings);
		Assert.Equal(HttpStatusCode.OK, model.StatusCode);
	}

	[Fact]
	public void BaseResponseModel_Constructor_LeavesTheUnsetPropertiesAtTheirDefaults()
	{
		BaseResponseModel model = new BaseResponseModel();

		Assert.False(model.Success);
		Assert.Null(model.Message);
		Assert.Equal(default, model.Timestamp);
	}

	[Fact]
	public void ResponseModel_Constructor_InheritsTheBaseDefaults()
	{
		ResponseModel model = new ResponseModel();

		Assert.Null(model.Object);
		Assert.Null(model.Hash);
		Assert.Empty(model.Errors);
		Assert.Equal(HttpStatusCode.OK, model.StatusCode);
	}

	[Fact]
	public void ErrorModel_ParameterlessConstructor_LeavesEveryPropertyNull()
	{
		ErrorModel model = new ErrorModel();

		Assert.Null(model.Key);
		Assert.Null(model.Value);
		Assert.Null(model.Message);
	}

	[Fact]
	public void ErrorModel_FullConstructor_SetsKeyValueAndMessage()
	{
		ErrorModel model = new ErrorModel("title", "Dune", "is required");

		Assert.Equal("title", model.Key);
		Assert.Equal("Dune", model.Value);
		Assert.Equal("is required", model.Message);
	}

	#endregion

	#region <--- Wire format --->

	[Fact]
	public void BaseResponseModel_SerializesWithTheApiPropertyNames()
	{
		BaseResponseModel model = new BaseResponseModel {
			Timestamp = new DateTime(2024, 3, 10, 12, 0, 0, DateTimeKind.Utc),
			Success = true,
			Message = "ok",
			Hash = "abc"
		};

		JObject json = JObject.Parse(JsonConvert.SerializeObject(model));

		Assert.NotNull(json["timestamp"]);
		Assert.Equal(true, json["success"].Value<bool>());
		Assert.Equal("ok", json["message"].Value<string>());
		Assert.Equal("abc", json["hash"].Value<string>());
		Assert.NotNull(json["errors"]);
		Assert.NotNull(json["accessWarnings"]);
	}

	[Fact]
	public void BaseResponseModel_DoesNotSerializeTheStatusCode()
	{
		BaseResponseModel model = new BaseResponseModel();

		string json = JsonConvert.SerializeObject(model);

		Assert.DoesNotContain("statusCode", json, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void ErrorModel_SerializesWithTheApiPropertyNames()
	{
		ErrorModel model = new ErrorModel("title", "Dune", "is required");

		JObject json = JObject.Parse(JsonConvert.SerializeObject(model));

		Assert.Equal("title", json["key"].Value<string>());
		Assert.Equal("Dune", json["value"].Value<string>());
		Assert.Equal("is required", json["message"].Value<string>());
	}

	[Fact]
	public void ResponseModel_SerializesThePayloadUnderTheObjectPropertyName()
	{
		ResponseModel model = new ResponseModel { Object = new { id = 1 } };

		JObject json = JObject.Parse(JsonConvert.SerializeObject(model));

		Assert.NotNull(json["object"]);
	}

	[Fact]
	public void BaseResponseModel_RoundTripsThroughJson()
	{
		BaseResponseModel source = new BaseResponseModel {
			Success = false,
			Message = "boom",
			Errors = new List<ErrorModel> { new ErrorModel("title", null, "is required") }
		};

		BaseResponseModel result = JsonConvert.DeserializeObject<BaseResponseModel>(
			JsonConvert.SerializeObject(source));

		Assert.False(result.Success);
		Assert.Equal("boom", result.Message);
		Assert.Equal("is required", Assert.Single(result.Errors).Message);
	}

	#endregion
}