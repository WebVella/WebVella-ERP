using WebVella.Erp.Jobs;

namespace WebVella.Erp.Tests.Jobs.Models;

public class SchedulePlanTests
{
	public enum ScheduleDay
	{
		None,
		Sunday,
		Monday,
		Tuesday,
		Wednesday,
		Thursday,
		Friday,
		Saturday
	}

	[Fact]
	public void HasOneSelectedDay_NoDaySelected_ReturnsFalse()
	{
		SchedulePlanDaysOfWeek days = new SchedulePlanDaysOfWeek();

		Assert.False(days.HasOneSelectedDay());
	}

	[Theory]
	[InlineData(ScheduleDay.Sunday)]
	[InlineData(ScheduleDay.Monday)]
	[InlineData(ScheduleDay.Tuesday)]
	[InlineData(ScheduleDay.Wednesday)]
	[InlineData(ScheduleDay.Thursday)]
	[InlineData(ScheduleDay.Friday)]
	[InlineData(ScheduleDay.Saturday)]
	public void HasOneSelectedDay_SingleDaySelected_ReturnsTrue(ScheduleDay day)
	{
		SchedulePlanDaysOfWeek days = CreateDays(day);

		Assert.True(days.HasOneSelectedDay());
	}

	[Fact]
	public void HasOneSelectedDay_MultipleDaysSelected_ReturnsTrue()
	{
		SchedulePlanDaysOfWeek days = new SchedulePlanDaysOfWeek
		{
			ScheduledOnMonday = true,
			ScheduledOnWednesday = true,
			ScheduledOnFriday = true
		};

		Assert.True(days.HasOneSelectedDay());
	}

	private static SchedulePlanDaysOfWeek CreateDays(ScheduleDay day)
	{
		return new SchedulePlanDaysOfWeek
		{
			ScheduledOnSunday = day == ScheduleDay.Sunday,
			ScheduledOnMonday = day == ScheduleDay.Monday,
			ScheduledOnTuesday = day == ScheduleDay.Tuesday,
			ScheduledOnWednesday = day == ScheduleDay.Wednesday,
			ScheduledOnThursday = day == ScheduleDay.Thursday,
			ScheduledOnFriday = day == ScheduleDay.Friday,
			ScheduledOnSaturday = day == ScheduleDay.Saturday
		};
	}
}