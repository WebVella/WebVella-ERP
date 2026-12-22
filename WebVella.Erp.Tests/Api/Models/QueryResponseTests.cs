using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using WebVella.Erp.Api.Models;

namespace WebVella.Erp.Tests.Api.Models;

public class QueryResponseTests
{
	[Fact]
	public void QueryResponse_Constructor_CreatesAnEmptyQueryResult()
	{
		QueryResponse response = new QueryResponse();

		Assert.NotNull(response.Object);
		Assert.Null(response.Object.FieldsMeta);
		Assert.Null(response.Object.Data);
	}

	[Fact]
	public void QueryResponse_Constructor_InheritsTheBaseDefaults()
	{
		QueryResponse response = new QueryResponse();

		Assert.Null(response.Hash);
		Assert.Empty(response.Errors);
		Assert.Empty(response.AccessWarnings);
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	[Fact]
	public void QueryResponse_SerializesTheResultUnderTheObjectPropertyName()
	{
		QueryResponse response = new QueryResponse();
		response.Object.Data = new List<EntityRecord> { new EntityRecord { ["title"] = "Dune" } };

		JObject json = JObject.Parse(JsonConvert.SerializeObject(response));

		Assert.NotNull(json["object"]["data"]);
		Assert.Single(json["object"]["data"].Children());
	}

	[Fact]
	public void QueryResult_Defaults_ToNullCollections()
	{
		QueryResult result = new QueryResult();

		Assert.Null(result.FieldsMeta);
		Assert.Null(result.Data);
	}

	[Fact]
	public void QueryCountResponse_Defaults_ToACountOfZero()
	{
		QueryCountResponse response = new QueryCountResponse();

		Assert.Equal(0L, response.Object);
		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	[Fact]
	public void QueryCountResponse_SerializesTheCountUnderTheObjectPropertyName()
	{
		QueryCountResponse response = new QueryCountResponse { Object = 42 };

		JObject json = JObject.Parse(JsonConvert.SerializeObject(response));

		Assert.Equal(42, json["object"].Value<long>());
	}
}