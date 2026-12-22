using WebVella.Erp.Api.Models;
using WebVella.Erp.Api.Models.Mapping;

namespace WebVella.Erp.Tests.Api.Models.Mapping;

[Collection(MappingTestCollection.Name)]
public class StrategyRegistryTests : MappingTestBase
{
	// Registration uses TryAdd, so the first instance registered for a pair wins for the
	// lifetime of the process. Each test therefore gets its own type pair.

	private class AnimalBase
	{
		public string Name { get; set; } = "";
	}

	private class Dog : AnimalBase
	{
		public bool GoodBoy { get; set; }
	}

	private class PetName
	{
		public string Text { get; set; } = "";
	}

	private class AnimalBaseToPetNameStrategy : IMapStrategy<AnimalBase, PetName>
	{
		public PetName Map(AnimalBase source) => new PetName { Text = source.Name };
	}

	private class VehicleBase
	{
		public string Name { get; set; } = "";
	}

	private class Car : VehicleBase
	{
		public int Doors { get; set; }
	}

	private class VehicleName
	{
		public string Text { get; set; } = "";
	}

	private class VehicleBaseToVehicleNameStrategy : IMapStrategy<VehicleBase, VehicleName>
	{
		public VehicleName Map(VehicleBase source) => new VehicleName { Text = source.Name };
	}

	private class Bird
	{
		public string Name { get; set; } = "";
	}

	private class BirdName
	{
		public string Text { get; set; } = "";
	}

	private class BirdToBirdNameStrategy : IMapStrategy<Bird, BirdName>
	{
		public BirdName Map(Bird source) => new BirdName { Text = source.Name };
	}

	private class Unrelated
	{
	}

	private class EntityRecordToPetNameStrategy : IMapStrategy<EntityRecord, PetName>
	{
		public PetName Map(EntityRecord source) => new PetName { Text = source["name"] as string ?? "" };
	}

	#region <--- GetStrategy --->

	[Fact]
	public void GetStrategy_ForUnregisteredPair_ThrowsInvalidOperationException()
	{
		InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
			() => StrategyRegistry.GetStrategy<Unrelated, PetName>());

		Assert.Contains("No mapping strategy is registered for: Unrelated -> PetName.", exception.Message);
	}

	[Fact]
	public void GetStrategy_ByType_ForUnregisteredPair_ThrowsInvalidOperationException()
	{
		InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
			() => StrategyRegistry.GetStrategy(typeof(Unrelated), typeof(PetName)));

		Assert.Contains("No mapping strategy is registered for: Unrelated -> PetName.", exception.Message);
	}

	[Fact]
	public void GetStrategy_ForSameTypePair_ReturnsPropertyCopyStrategyWithoutRegistration()
	{
		object strategy = StrategyRegistry.GetStrategy(typeof(AnimalBase), typeof(AnimalBase));

		Assert.IsType<PropertyCopyStrategy<AnimalBase>>(strategy);
	}

	[Fact]
	public void GetStrategy_ReturnsTheExactInstanceThatWasRegistered()
	{
		BirdToBirdNameStrategy expected = new BirdToBirdNameStrategy();
		StrategyRegistry.Register(expected);

		Assert.Same(expected, StrategyRegistry.GetStrategy<Bird, BirdName>());
	}

	[Fact]
	public void GetStrategy_ByType_FallsBackToARegisteredBaseTypeStrategy()
	{
		VehicleBaseToVehicleNameStrategy expected = new VehicleBaseToVehicleNameStrategy();
		StrategyRegistry.Register(expected);

		object strategy = StrategyRegistry.GetStrategy(typeof(Car), typeof(VehicleName));

		Assert.Same(expected, strategy);
	}

	[Fact]
	public void MapTo_DerivedType_FallsBackToARegisteredBaseTypeStrategy()
	{
		StrategyRegistry.Register(new AnimalBaseToPetNameStrategy());
		Dog source = new Dog { Name = "Rex", GoodBoy = true };

		PetName result = source.MapTo<PetName>();

		Assert.Equal("Rex", result.Text);
	}

	#endregion

	#region <--- Register --->

	[Fact]
	public void Register_WithNullStrategy_ThrowsArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(
			() => StrategyRegistry.Register<Unrelated, BirdName>(null!));
	}

	#endregion

	#region <--- MapTo --->

	[Fact]
	public void MapTo_NullSource_ReturnsDefault()
	{
		AnimalBase? source = null;

		Assert.Null(source.MapTo<PetName>());
	}

	[Fact]
	public void MapTo_UnregisteredPair_ThrowsInvalidOperationException()
	{
		Unrelated source = new Unrelated();

		Assert.Throws<InvalidOperationException>(() => source.MapTo<PetName>());
	}

	[Fact]
	public void MapTo_RegisteredPair_MapsThroughTheStrategy()
	{
		StrategyRegistry.Register(new AnimalBaseToPetNameStrategy());
		AnimalBase source = new AnimalBase { Name = "Rex" };

		PetName result = source.MapTo<PetName>();

		Assert.Equal("Rex", result.Text);
		Assert.NotSame(source, result);
	}

	[Fact]
	public void MapTo_CollectionOfObjects_MapsEveryItem()
	{
		StrategyRegistry.Register(new AnimalBaseToPetNameStrategy());
		List<object> source = new List<object> {
			new AnimalBase { Name = "Rex" },
			new AnimalBase { Name = "Bobby" }
		};

		List<PetName> result = source.MapTo<PetName>();

		Assert.Equal(new[] { "Rex", "Bobby" }, result.Select(x => x.Text));
	}

	[Fact]
	public void MapTo_CollectionOfObjects_SkipsNullItems()
	{
		StrategyRegistry.Register(new AnimalBaseToPetNameStrategy());
		List<object> source = new List<object> { new AnimalBase { Name = "Rex" }, null!, null! };

		List<PetName> result = source.MapTo<PetName>();

		Assert.Equal(new[] { "Rex" }, result.Select(x => x.Text));
	}

	[Fact]
	public void MapTo_NullCollection_ReturnsEmptyList()
	{
		List<object>? source = null;

		Assert.Empty(source.MapTo<PetName>());
	}

	[Fact]
	public void MapTo_CollectionOfEntityRecords_MapsEveryItem()
	{
		StrategyRegistry.Register<EntityRecord, PetName>(new EntityRecordToPetNameStrategy());
		List<EntityRecord> source = new List<EntityRecord> {
			new EntityRecord { ["name"] = "Rex" },
			new EntityRecord { ["name"] = "Bobby" }
		};

		List<PetName> result = source.MapTo<PetName>();

		Assert.Equal(new[] { "Rex", "Bobby" }, result.Select(x => x.Text));
	}

	#endregion

	#region <--- MapToSingleObject --->

	[Fact]
	public void MapToSingleObject_NullSource_ReturnsDefault()
	{
		System.Collections.IEnumerable? source = null;

		Assert.Null(source.MapToSingleObject<PetName>());
	}

	[Fact]
	public void MapToSingleObject_UnregisteredPair_ThrowsInvalidOperationException()
	{
		List<Unrelated> source = new List<Unrelated>();

		Assert.Throws<InvalidOperationException>(() => source.MapToSingleObject<PetName>());
	}

	#endregion
}