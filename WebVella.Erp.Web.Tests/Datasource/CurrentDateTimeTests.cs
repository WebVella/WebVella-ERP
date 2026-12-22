using WebVella.Erp.Api.Models;
using WebVella.Erp.Web.DataSource;

namespace WebVella.Erp.Web.Tests.Datasource;

/// <summary>
/// Covers <see cref="CurrentDateTime"/>, the code datasource that returns the current date and
/// time, shifted by the parameters it is given.
/// </summary>
public class CurrentDateTimeTests
{
	#region <--- Metadata --->

	[Fact]
	public void Constructor_SetsTheIdentityFields()
	{
		CurrentDateTime source = new();

		Assert.Equal(new Guid("630F9600-EE23-4080-B718-698A9B368EED"), source.Id);
		Assert.Equal("CurrentDateTime", source.Name);
		Assert.Equal("Provides current daytime plus simple calculations", source.Description);
		Assert.Equal("DateTime", source.ResultModel);
		Assert.Equal(DataSourceType.CODE, source.Type);
	}

	[Fact]
	public void Constructor_DeclaresTheSixOffsetParameters()
	{
		CurrentDateTime source = new();

		Assert.Equal(
			new[] { "addYears", "addMonths", "addDays", "addHours", "addMinutes", "addSeconds" },
			source.Parameters.Select(p => p.Name).ToArray());
		Assert.All(source.Parameters, p =>
		{
			Assert.Equal("int", p.Type);
			Assert.Equal("0", p.Value);
		});
	}

	#endregion

	#region <--- Execute with no arguments --->

	[Fact]
	public void Execute_NoArguments_ReturnsTheCurrentDateTime()
	{
		DateTime before = DateTime.Now;
		DateTime result = (DateTime)new CurrentDateTime().Execute(new Dictionary<string, object>());
		DateTime after = DateTime.Now;

		// Unlike CurrentDate this one keeps the time of day, so the result is only bounded by the
		// clock readings around the call.
		Assert.InRange(result, before, after);
	}

	[Fact]
	public void Execute_NoArguments_KeepsTheTimeOfDayThatCurrentDateTruncates()
	{
		// The two datasources share the parameter list but differ here: CurrentDate rebuilds the
		// date from its year, month and day, so it always lands on midnight. This one starts from
		// DateTime.Now and keeps the clock reading.
		DateTime dateResult = (DateTime)new CurrentDate().Execute(new Dictionary<string, object>());
		DateTime dateTimeResult = (DateTime)new CurrentDateTime().Execute(new Dictionary<string, object>());

		Assert.Equal(TimeSpan.Zero, dateResult.TimeOfDay);
		Assert.True(dateTimeResult.TimeOfDay >= dateResult.TimeOfDay);
	}

	#endregion

	#region <--- Execute with offsets --->

	[Fact]
	public void Execute_AddDays_ShiftsTheDay()
	{
		DateTime before = DateTime.Now;
		DateTime result = (DateTime)new CurrentDateTime().Execute(Arguments(("addDays", 10)));

		Assert.InRange(result, before.AddDays(10), DateTime.Now.AddDays(10));
	}

	[Fact]
	public void Execute_AddMinutes_ShiftsTheTime()
	{
		DateTime before = DateTime.Now;
		DateTime result = (DateTime)new CurrentDateTime().Execute(Arguments(("addMinutes", 30)));

		Assert.InRange(result, before.AddMinutes(30), DateTime.Now.AddMinutes(30));
	}

	[Fact]
	public void Execute_UnknownArgument_IsIgnored()
	{
		DateTime before = DateTime.Now;
		DateTime result = (DateTime)new CurrentDateTime().Execute(Arguments(("notAParameter", 99)));

		Assert.InRange(result, before, DateTime.Now);
	}

	#endregion

	#region <--- The hour offset --->

	[Fact]
	public void Execute_AddHours_ShiftsTheTime()
	{
		DateTime before = DateTime.Now;
		DateTime result = (DateTime)new CurrentDateTime().Execute(Arguments(("addHours", 6)));

		Assert.InRange(result, before.AddHours(6), DateTime.Now.AddHours(6));
	}

	[Fact]
	public void Execute_AddHoursWithMinutes_AppliesBoth()
	{
		DateTime before = DateTime.Now;
		DateTime result = (DateTime)new CurrentDateTime().Execute(new Dictionary<string, object>
		{
			["addHours"] = 6,
			["addMinutes"] = 30
		});

		TimeSpan expected = TimeSpan.FromHours(6).Add(TimeSpan.FromMinutes(30));
		Assert.InRange(result, before.Add(expected), DateTime.Now.Add(expected));
	}

	[Fact]
	public void Execute_NegativeAddHours_ShiftsBackwards()
	{
		DateTime before = DateTime.Now;
		DateTime result = (DateTime)new CurrentDateTime().Execute(Arguments(("addHours", -6)));

		Assert.InRange(result, before.AddHours(-6), DateTime.Now.AddHours(-6));
	}

	#endregion

	#region <--- Malformed input --->

	[Fact]
	public void Execute_NonIntegerArgument_ThrowsInvalidCastException()
	{
		Assert.Throws<InvalidCastException>(
			() => new CurrentDateTime().Execute(Arguments(("addDays", "5"))));
	}

	[Fact]
	public void Execute_NullArguments_ThrowsNullReferenceException()
	{
		Assert.Throws<NullReferenceException>(() => new CurrentDateTime().Execute(null!));
	}

	#endregion

	#region <--- Helpers --->

	private static Dictionary<string, object> Arguments(params (string Name, object Value)[] pairs)
	{
		Dictionary<string, object> arguments = new();
		foreach ((string name, object value) in pairs)
			arguments[name] = value;
		return arguments;
	}

	#endregion
}