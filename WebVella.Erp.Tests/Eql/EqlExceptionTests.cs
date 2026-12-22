using WebVella.Erp.Eql;

namespace WebVella.Erp.Tests.Eql;

public class EqlExceptionTests
{
	private const string DefaultMessage = "One or more Eql errors occurred.";

	[Fact]
	public void Constructor_WithMessage_UsesItAsExceptionMessage()
	{
		EqlException exception = new EqlException("query is invalid");

		Assert.Equal("query is invalid", exception.Message);
	}

	[Fact]
	public void Constructor_WithMessage_AddsSingleError()
	{
		EqlException exception = new EqlException("query is invalid");

		EqlError error = Assert.Single(exception.Errors);
		Assert.Equal("query is invalid", error.Message);
	}

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void Constructor_WithBlankMessage_UsesDefaultMessage(string message)
	{
		EqlException exception = new EqlException(message);

		Assert.Equal(DefaultMessage, exception.Message);
		Assert.Single(exception.Errors);
	}

	[Fact]
	public void Constructor_WithEqlError_UsesError_messageAndKeepsError()
	{
		EqlError error = new EqlError { Message = "syntax error", Line = 3, Column = 7 };

		EqlException exception = new EqlException(error);

		Assert.Equal("syntax error", exception.Message);
		Assert.Same(error, Assert.Single(exception.Errors));
	}

	[Fact]
	public void Constructor_WithErrorList_KeepsAllErrorsAndUsesDefaultMessage()
	{
		List<EqlError> errors = new List<EqlError>
		{
			new EqlError { Message = "first" },
			new EqlError { Message = "second" }
		};

		EqlException exception = new EqlException(errors);

		Assert.Equal(DefaultMessage, exception.Message);
		Assert.Equal(2, exception.Errors.Count);
		Assert.Equal("first", exception.Errors[0].Message);
		Assert.Equal("second", exception.Errors[1].Message);
	}

	[Fact]
	public void Constructor_WithNullErrorList_StartsWithDefaultMessageAndNoErrors()
	{
		EqlException exception = new EqlException((List<EqlError>)null!);

		Assert.Equal(DefaultMessage, exception.Message);
		Assert.Empty(exception.Errors);
	}

	[Fact]
	public void Constructor_WithNullSingleError_AddsNullEntry()
	{
		EqlException exception = new EqlException((EqlError)null!);

		Assert.Equal(DefaultMessage, exception.Message);
		Assert.Single(exception.Errors);
		Assert.Null(exception.Errors[0]);
	}
}