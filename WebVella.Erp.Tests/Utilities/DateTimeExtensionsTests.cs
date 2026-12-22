using WebVella.Erp;

namespace WebVella.Erp.Tests.Utilities;

public class DateTimeExtensionsTests
{
	private const string UtcZoneName = "UTC";
	private const string NonUtcZoneName = "FLE Standard Time";

	#region <--- ClearKind --->

	[Theory]
	[InlineData(DateTimeKind.Utc)]
	[InlineData(DateTimeKind.Local)]
	[InlineData(DateTimeKind.Unspecified)]
	public void ClearKind_DateTimeWithAnyKind_ReturnsSameTicksWithUnspecifiedKind(DateTimeKind kind)
	{
		DateTime source = new DateTime(2024, 3, 10, 12, 30, 45, kind);

		DateTime result = source.ClearKind();

		Assert.Equal(source.Ticks, result.Ticks);
		Assert.Equal(DateTimeKind.Unspecified, result.Kind);
	}

	[Fact]
	public void ClearKind_NullableWithValue_ReturnsUnspecifiedKind()
	{
		DateTime? source = new DateTime(2024, 3, 10, 12, 30, 45, DateTimeKind.Utc);

		DateTime? result = source.ClearKind();

		Assert.NotNull(result);
		Assert.Equal(DateTimeKind.Unspecified, result.Value.Kind);
		Assert.Equal(source.Value.Ticks, result.Value.Ticks);
	}

	[Fact]
	public void ClearKind_NullableWithoutValue_ReturnsNull()
	{
		DateTime? source = null;

		DateTime? result = source.ClearKind();

		Assert.Null(result);
	}

	#endregion

	#region <--- ConvertToAppDate --->

	[Fact]
	public void ConvertToAppDate_UnspecifiedKind_ReturnsSameValueWithoutConversion()
	{
		DateTime source = new DateTime(2024, 3, 10, 12, 30, 45, DateTimeKind.Unspecified);

		DateTime result = source.ConvertToAppDate();

		Assert.Equal(source, result);
	}

	[Fact]
	public void ConvertToAppDate_UtcKind_ConvertsToConfiguredApplicationZone()
	{
		DateTime source = new DateTime(2024, 3, 10, 12, 30, 45, DateTimeKind.Utc);
		TimeZoneInfo appZone = TimeZoneInfo.FindSystemTimeZoneById(NonUtcZoneName);
		DateTime expected = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(source, appZone.Id);

		ErpSettings.TimeZoneName = NonUtcZoneName;
		DateTime result = source.ConvertToAppDate();

		Assert.Equal(expected, result);
	}

	[Fact]
	public void ConvertToAppDate_LocalKind_ConvertsToConfiguredApplicationZone()
	{
		DateTime source = new DateTime(2024, 3, 10, 12, 30, 45, DateTimeKind.Local);
		TimeZoneInfo appZone = TimeZoneInfo.FindSystemTimeZoneById(NonUtcZoneName);
		DateTime expected = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(source, appZone.Id);

		ErpSettings.TimeZoneName = NonUtcZoneName;
		DateTime result = source.ConvertToAppDate();

		Assert.Equal(expected, result);
	}

	[Fact]
	public void ConvertToAppDate_NullableWithoutValue_ReturnsNull()
	{
		DateTime? source = null;

		DateTime? result = source.ConvertToAppDate();

		Assert.Null(result);
	}

	#endregion

	#region <--- ConvertAppDateToUtc --->

	[Fact]
	public void ConvertAppDateToUtc_UtcKind_ReturnsValueUnchanged()
	{
		// the configured zone is resolved before the kind is inspected, so it has to be set
		ErpSettings.TimeZoneName = UtcZoneName;
		DateTime source = new DateTime(2024, 3, 10, 12, 30, 45, DateTimeKind.Utc);

		DateTime result = source.ConvertAppDateToUtc();

		Assert.Equal(source, result);
		Assert.Equal(DateTimeKind.Utc, result.Kind);
	}

	[Fact]
	public void ConvertAppDateToUtc_UnspecifiedKind_InterpretedInConfiguredApplicationZone()
	{
		ErpSettings.TimeZoneName = UtcZoneName;
		DateTime source = new DateTime(2024, 3, 10, 12, 30, 45, DateTimeKind.Unspecified);
		DateTime expected = TimeZoneInfo.ConvertTimeToUtc(source, TimeZoneInfo.FindSystemTimeZoneById(UtcZoneName));

		DateTime result = source.ConvertAppDateToUtc();

		Assert.Equal(expected, result);
		Assert.Equal(DateTimeKind.Utc, result.Kind);
	}

	[Fact]
	public void ConvertAppDateToUtc_UnspecifiedKindInNonUtcZone_SubtractsZoneOffset()
	{
		TimeZoneInfo appZone = TimeZoneInfo.FindSystemTimeZoneById(NonUtcZoneName);
		DateTime source = new DateTime(2024, 3, 10, 12, 30, 45, DateTimeKind.Unspecified);
		DateTime expected = TimeZoneInfo.ConvertTimeToUtc(source, appZone);

		ErpSettings.TimeZoneName = NonUtcZoneName;
		DateTime result = source.ConvertAppDateToUtc();

		Assert.Equal(expected, result);
		Assert.NotEqual(source, result);
		Assert.Equal(DateTimeKind.Utc, result.Kind);
	}

	[Fact]
	public void ConvertAppDateToUtc_LocalKind_ReturnsMatchingUtcInstant()
	{
		ErpSettings.TimeZoneName = NonUtcZoneName;
		DateTime source = new DateTime(2024, 3, 10, 12, 30, 45, DateTimeKind.Local);
		DateTime expected = TimeZoneInfo.ConvertTimeToUtc(source, TimeZoneInfo.Local);

		DateTime result = source.ConvertAppDateToUtc();

		Assert.Equal(expected, result);
		Assert.Equal(DateTimeKind.Utc, result.Kind);
	}

	[Fact]
	public void ConvertAppDateToUtc_NullableWithoutValue_ReturnsNull()
	{
		DateTime? source = null;

		DateTime? result = source.ConvertAppDateToUtc();

		Assert.Null(result);
	}

	#endregion
}