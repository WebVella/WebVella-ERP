using WebVella.Erp.Exceptions;

namespace WebVella.Erp.Tests.Exceptions;

public class ValidationErrorTests
{
	[Fact]
	public void Constructor_SetsPropertiesFromArguments()
	{
		ValidationError result = new ValidationError("MyField", "message text", true, 7);

		Assert.Equal("myfield", result.PropertyName);
		Assert.Equal("message text", result.Message);
		Assert.True(result.IsSystem);
		Assert.Equal(7, result.Index);
	}

	[Fact]
	public void Constructor_OptionalArgumentsDefaultToNonSystemAndZeroIndex()
	{
		ValidationError result = new ValidationError("myfield", "message text");

		Assert.False(result.IsSystem);
		Assert.Equal(0, result.Index);
	}

	[Theory]
	[InlineData("MiXeDcAsE")]
	[InlineData("UPPERCASE")]
	[InlineData("already_lower")]
	public void Constructor_PropertyNameIsLowerInvariant(string fieldName)
	{
		ValidationError result = new ValidationError(fieldName, "message text");

		Assert.Equal(fieldName.ToLowerInvariant(), result.PropertyName);
	}

	[Fact]
	public void Constructor_NullFieldName_SetsPropertyNameToNull()
	{
		ValidationError result = new ValidationError(null, "message text");

		Assert.Null(result.PropertyName);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void Constructor_NullOrWhiteSpaceMessage_ThrowsArgumentException(string message)
	{
		Assert.Throws<ArgumentException>(() => new ValidationError("myfield", message));
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(long.MinValue)]
	public void Constructor_NegativeIndex_ThrowsArgumentException(long index)
	{
		Assert.Throws<ArgumentException>(() => new ValidationError("myfield", "message text", false, index));
	}

	[Fact]
	public void Constructor_ZeroIndex_IsAllowed()
	{
		ValidationError result = new ValidationError("myfield", "message text", false, 0);

		Assert.Equal(0, result.Index);
	}
}