using WebVella.Erp.Api.Models;
using WebVella.Erp.Web.DataSource;

namespace WebVella.Erp.Web.Tests.Datasource;

/// <summary>
/// Covers <see cref="CurrentDate"/>, the code datasource that returns today's date with no time
/// component, shifted by the parameters it is given.
/// </summary>
public class CurrentDateTests
{
	#region <--- Metadata --->

	[Fact]
	public void Constructor_SetsTheIdentityFields()
	{
		CurrentDate source = new();

		Assert.Equal(new Guid("64207638-D75E-4A25-9965-6E35B0AA835A"), source.Id);
		Assert.Equal("CurrentDate", source.Name);
		Assert.Equal("Provides current date plus simple calculations", source.Description);
		Assert.Equal("DateTime", source.ResultModel);
		Assert.Equal(DataSourceType.CODE, source.Type);
	}

	[Fact]
	public void Constructor_DeclaresTheSixOffsetParameters()
	{
		CurrentDate source = new();

		Assert.Equal(
			new[] { "addYears", "addMonths", "addDays", "addHours", "addMinutes", "addSeconds" },
			source.Parameters.Select(p => p.Name).ToArray());
	}

	[Fact]
	public void Constructor_EveryParameterIsAnIntDefaultingToZero()
	{
		CurrentDate source = new();

		Assert.All(source.Parameters, p =>
		{
			Assert.Equal("int", p.Type);
			Assert.Equal("0", p.Value);
		});
	}

	#endregion

	#region <--- Execute with no arguments --->

	[Fact]
	public void Execute_NoArguments_ReturnsTodayAtMidnight()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(new Dictionary<string, object>());

		Assert.Equal(DateTime.Now.Date, result.Date);
		Assert.Equal(TimeSpan.Zero, result.TimeOfDay);
	}

	[Fact]
	public void Execute_NoArguments_ReturnsLocalTimeKind()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(new Dictionary<string, object>());

		Assert.Equal(DateTimeKind.Local, result.Kind);
	}

	#endregion

	#region <--- Execute with offsets --->

	[Fact]
	public void Execute_AddYears_ShiftsTheYear()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(Arguments(("addYears", 2)));

		Assert.Equal(DateTime.Now.Date.AddYears(2), result.Date);
	}

	[Fact]
	public void Execute_AddMonths_ShiftsTheMonth()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(Arguments(("addMonths", 3)));

		Assert.Equal(DateTime.Now.Date.AddMonths(3), result.Date);
	}

	[Fact]
	public void Execute_AddDays_ShiftsTheDay()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(Arguments(("addDays", 10)));

		Assert.Equal(DateTime.Now.Date.AddDays(10), result.Date);
	}

	[Fact]
	public void Execute_AddMinutes_ShiftsTheTime()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(Arguments(("addMinutes", 30)));

		Assert.Equal(TimeSpan.FromMinutes(30), result.TimeOfDay);
	}

	[Fact]
	public void Execute_AddSeconds_ShiftsTheTime()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(Arguments(("addSeconds", 45)));

		Assert.Equal(TimeSpan.FromSeconds(45), result.TimeOfDay);
	}

	[Fact]
	public void Execute_NegativeOffsets_ShiftBackwards()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(Arguments(("addDays", -5)));

		Assert.Equal(DateTime.Now.Date.AddDays(-5), result.Date);
	}

	[Fact]
	public void Execute_AllOffsetsAtOnce_AppliesThemInOrder()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(new Dictionary<string, object>
		{
			["addYears"] = 1,
			["addMonths"] = 2,
			["addDays"] = 3,
			["addHours"] = 6,
			["addMinutes"] = 4,
			["addSeconds"] = 5
		});

		DateTime expected = DateTime.Now.Date.AddYears(1).AddMonths(2).AddDays(3)
			.AddHours(6).AddMinutes(4).AddSeconds(5);

		Assert.Equal(expected, result);
	}

	[Fact]
	public void Execute_UnknownArgument_IsIgnored()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(Arguments(("notAParameter", 99)));

		Assert.Equal(DateTime.Now.Date, result.Date);
		Assert.Equal(TimeSpan.Zero, result.TimeOfDay);
	}

	#endregion

	#region <--- The hour offset --->

	[Fact]
	public void Execute_AddHours_ShiftsTheTime()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(Arguments(("addHours", 6)));

		Assert.Equal(TimeSpan.FromHours(6), result.TimeOfDay);
	}

	[Fact]
	public void Execute_AddHoursTogetherWithAddMinutes_AppliesBoth()
	{
		DateTime result = (DateTime)new CurrentDate().Execute(new Dictionary<string, object>
		{
			["addHours"] = 6,
			["addMinutes"] = 30
		});

		Assert.Equal(TimeSpan.FromHours(6).Add(TimeSpan.FromMinutes(30)), result.TimeOfDay);
	}

	[Fact]
	public void Execute_NegativeAddHours_ShiftsBackwards()
	{
		// Midnight minus six hours lands on the previous day at 18:00, so the date moves back as
		// well as the time. The window is wide enough to survive a read that straddles midnight.
		DateTime before = DateTime.Now.Date.AddHours(-6);
		DateTime result = (DateTime)new CurrentDate().Execute(Arguments(("addHours", -6)));
		DateTime after = DateTime.Now.Date.AddHours(-6);

		Assert.InRange(result, before, after);
	}

	#endregion

	#region <--- Malformed input --->

	[Fact]
	public void Execute_NonIntegerArgument_ThrowsInvalidCastException()
	{
		// The arguments are cast with (int)arguments[name], so a string value from a page form is
		// not parsed, it throws.
		Assert.Throws<InvalidCastException>(
			() => new CurrentDate().Execute(Arguments(("addDays", "5"))));
	}

	[Fact]
	public void Execute_NullArguments_ThrowsNullReferenceException()
	{
		Assert.Throws<NullReferenceException>(() => new CurrentDate().Execute(null!));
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