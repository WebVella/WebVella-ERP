using System.Reflection;
using Microsoft.Extensions.Configuration;
using WebVella.Erp;

namespace WebVella.Erp.Tests;

/// <summary>
/// ErpSettings is process wide static state with private setters, so every test here
/// snapshots the backing fields before it runs and puts them back afterwards. Without
/// that, initializing the settings would leak into unrelated tests.
/// </summary>
public class ErpSettingsTests : IDisposable
{
	private static readonly Dictionary<string, FieldInfo> BackingFields =
		typeof(ErpSettings)
			.GetProperties(BindingFlags.Public | BindingFlags.Static)
			.Select(property => new {
				Name = property.Name,
				Field = typeof(ErpSettings).GetField(
					$"<{property.Name}>k__BackingField",
					BindingFlags.NonPublic | BindingFlags.Static)
			})
			.Where(x => x.Field != null)
			.ToDictionary(x => x.Name, x => x.Field!);

	private readonly Dictionary<string, object?> _snapshot = Snapshot();

	public void Dispose() => Restore(_snapshot);

	#region <--- Defaults for an empty configuration --->

	[Theory]
	[InlineData("Lang", "en")]
	[InlineData("Locale", "en-US")]
	[InlineData("TimeZoneName", "FLE Standard Time")]
	[InlineData("JsonDateTimeFormat", "yyyy-MM-ddTHH:mm:ss.fff")]
	[InlineData("FileSystemStorageFolder", @"c:\erp-files")]
	[InlineData("DevelopmentTestEntityName", "test")]
	[InlineData("DevelopmentTestRecordViewName", "test")]
	[InlineData("DevelopmentTestRecordListName", "test")]
	[InlineData("ApiUrlTemplateFieldInlineEdit", "/api/v3/en_US/record/{entityName}/{recordId}")]
	[InlineData("JwtIssuer", "webvella-erp")]
	[InlineData("JwtAudience", "webvella-erp")]
	public void Initialize_WithAnEmptyConfiguration_AppliesTheDefault(string propertyName, string expected)
	{
		Initialize();

		Assert.Equal(expected, ReadString(propertyName));
	}

	[Theory]
	[InlineData("EnableFileSystemStorage", false)]
	[InlineData("EnableCloudBlobStorage", false)]
	[InlineData("EmailEnabled", false)]
	[InlineData("DevelopmentMode", false)]
	[InlineData("ShowAccounting", false)]
	[InlineData("EnableBackgroundJobs", true)]
	public void Initialize_WithAnEmptyConfiguration_AppliesTheBooleanDefault(string propertyName, bool expected)
	{
		Initialize();

		Assert.Equal(expected, ReadBool(propertyName));
	}

	[Fact]
	public void Initialize_WithAnEmptyConfiguration_UsesTheDefaultSmtpPort()
	{
		Initialize();

		Assert.Equal(25, ErpSettings.EmailSMTPPort);
	}

	[Fact]
	public void Initialize_WithAnEmptyConfiguration_UsesTheDefaultDevelopmentRecordId()
	{
		Initialize();

		Assert.Equal(Guid.Parse("001ea36f-fd2e-4d1b-b8ee-25d32d4e396c"), ErpSettings.DevelopmentTestRecordId);
	}

	[Fact]
	public void Initialize_WithAnEmptyConfiguration_KeysTheCacheByToday()
	{
		Initialize();

		Assert.Equal(DateTime.Now.ToString("yyyyMMdd"), ErpSettings.CacheKey);
	}

	[Fact]
	public void Initialize_MarksTheSettingsAsInitialized()
	{
		Initialize();

		Assert.True(ErpSettings.IsInitialized);
	}

	[Fact]
	public void Initialize_StoresTheConfigurationInstance()
	{
		IConfiguration configuration = BuildConfiguration();

		ErpSettings.Initialize(configuration);

		Assert.Same(configuration, ErpSettings.Configuration);
	}

	[Fact]
	public void Initialize_WithoutAnEncryptionKey_LeavesItNull()
	{
		Initialize();

		Assert.Null(ErpSettings.EncryptionKey);
	}

	#endregion

	#region <--- Configured values --->

	[Fact]
	public void Initialize_ReadsTheSettingsSection()
	{
		Initialize(("Settings:Lang", "bg"), ("Settings:Locale", "bg-BG"), ("Settings:TimeZoneName", "UTC"));

		Assert.Equal("bg", ErpSettings.Lang);
		Assert.Equal("bg-BG", ErpSettings.Locale);
		Assert.Equal("UTC", ErpSettings.TimeZoneName);
	}

	[Fact]
	public void Initialize_ReadsTheBooleanFlags()
	{
		Initialize(
			("Settings:EnableFileSystemStorage", "true"),
			("Settings:EnableBackgroundJobs", "false"),
			("Settings:EmailEnabled", "true"),
			("Settings:DevelopmentMode", "true"),
			("Settings:ShowAccounting", "true"));

		Assert.True(ErpSettings.EnableFileSystemStorage);
		Assert.False(ErpSettings.EnableBackgroundJobs);
		Assert.True(ErpSettings.EmailEnabled);
		Assert.True(ErpSettings.DevelopmentMode);
		Assert.True(ErpSettings.ShowAccounting);
	}

	[Fact]
	public void Initialize_ReadsTheSmtpPort()
	{
		Initialize(("Settings:EmailSMTPPort", "587"));

		Assert.Equal(587, ErpSettings.EmailSMTPPort);
	}

	[Fact]
	public void Initialize_ReadsTheEncryptionKey()
	{
		Initialize(("Settings:EncryptionKey", "test-only-key"));

		Assert.Equal("test-only-key", ErpSettings.EncryptionKey);
	}

	[Fact]
	public void Initialize_FallsBackToTheMisspelledEncryptionKey()
	{
		Initialize(("Settings:EncriptionKey", "legacy-test-only-key"));

		Assert.Equal("legacy-test-only-key", ErpSettings.EncryptionKey);
	}

	[Fact]
	public void Initialize_PrefersTheCorrectlySpelledEncryptionKey()
	{
		Initialize(
			("Settings:EncryptionKey", "current-test-only-key"),
			("Settings:EncriptionKey", "legacy-test-only-key"));

		Assert.Equal("current-test-only-key", ErpSettings.EncryptionKey);
	}

	[Fact]
	public void Initialize_FallsBackToTheMisspelledBackgroundJobsFlag()
	{
		Initialize(("Settings:EnableBackgroungJobs", "false"));

		Assert.False(ErpSettings.EnableBackgroundJobs);
	}

	[Fact]
	public void Initialize_PrefersTheCorrectlySpelledBackgroundJobsFlag()
	{
		Initialize(
			("Settings:EnableBackgroundJobs", "true"),
			("Settings:EnableBackgroungJobs", "false"));

		Assert.True(ErpSettings.EnableBackgroundJobs);
	}

	[Fact]
	public void Initialize_ReadsTheDevelopmentSection()
	{
		Initialize(("Development:TestEntityName", "widget"));

		Assert.Equal("widget", ErpSettings.DevelopmentTestEntityName);
	}

	[Fact]
	public void Initialize_ParsesTheDevelopmentTestRecordId()
	{
		Guid expected = Guid.Parse("11111111-2222-3333-4444-555555555555");

		Initialize(("Development:TestRecordId", expected.ToString()));

		Assert.Equal(expected, ErpSettings.DevelopmentTestRecordId);
	}

	[Fact]
	public void Initialize_WithAnUnparsableTestRecordId_KeepsTheDefault()
	{
		Initialize(("Development:TestRecordId", "not-a-guid"));

		Assert.Equal(Guid.Parse("001ea36f-fd2e-4d1b-b8ee-25d32d4e396c"), ErpSettings.DevelopmentTestRecordId);
	}

	[Fact]
	public void Initialize_ReadsTheApiUrlTemplatesSection()
	{
		Initialize(("ApiUrlTemplates:FieldInlineEdit", "/custom/{entityName}"));

		Assert.Equal("/custom/{entityName}", ErpSettings.ApiUrlTemplateFieldInlineEdit);
	}

	[Fact]
	public void Initialize_ReadsTheJwtSection()
	{
		Initialize(("Settings:Jwt:Issuer", "my-issuer"), ("Settings:Jwt:Audience", "my-audience"));

		Assert.Equal("my-issuer", ErpSettings.JwtIssuer);
		Assert.Equal("my-audience", ErpSettings.JwtAudience);
	}

	[Fact]
	public void Initialize_ReadsTheCacheKey()
	{
		Initialize(("Settings:CacheKey", "fixed-key"));

		Assert.Equal("fixed-key", ErpSettings.CacheKey);
	}

	[Fact]
	public void Initialize_ReadsTheConnectionString()
	{
		Initialize(("Settings:ConnectionString", "host=localhost;db=erp"));

		Assert.Equal("host=localhost;db=erp", ErpSettings.ConnectionString);
	}

	#endregion

	#region <--- Malformed values --->

	[Theory]
	[InlineData("Settings:EnableFileSystemStorage")]
	[InlineData("Settings:EnableBackgroundJobs")]
	[InlineData("Settings:EmailEnabled")]
	[InlineData("Settings:DevelopmentMode")]
	[InlineData("Settings:ShowAccounting")]
	public void Initialize_WithANonBooleanFlag_ThrowsFormatException(string key)
	{
		// The flags are read with bool.Parse, so a typo in the configuration fails loudly
		// at startup instead of being ignored.
		Assert.Throws<FormatException>(() => Initialize((key, "yes-please")));
	}

	[Fact]
	public void Initialize_WithANonNumericSmtpPort_ThrowsFormatException()
	{
		Assert.Throws<FormatException>(() => Initialize(("Settings:EmailSMTPPort", "smtp")));
	}

	#endregion

	#region <--- Helpers --->

	private static void Initialize(params (string Key, string Value)[] values)
	{
		ErpSettings.Initialize(BuildConfiguration(values));
	}

	private static IConfigurationRoot BuildConfiguration(params (string Key, string Value)[] values)
	{
		Dictionary<string, string?> settings = values.ToDictionary(x => x.Key, x => x.Value);
		return new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
	}

	private static string? ReadString(string propertyName) =>
		(string?)BackingFields[propertyName].GetValue(null);

	private static bool ReadBool(string propertyName) =>
		(bool)BackingFields[propertyName].GetValue(null)!;

	private static Dictionary<string, object?> Snapshot() =>
		BackingFields.ToDictionary(x => x.Key, x => x.Value.GetValue(null));

	private void Restore(Dictionary<string, object?> snapshot)
	{
		foreach (KeyValuePair<string, object?> entry in snapshot)
			BackingFields[entry.Key].SetValue(null, entry.Value);
	}

	#endregion
}