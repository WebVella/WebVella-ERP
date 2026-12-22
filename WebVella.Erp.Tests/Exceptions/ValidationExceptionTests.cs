using WebVella.Erp.Exceptions;

namespace WebVella.Erp.Tests.Exceptions;

public class ValidationExceptionTests
{
	[Fact]
	public void Constructor_WithoutArguments_StartsWithNoMessageAndNoErrors()
	{
		ValidationException exception = new ValidationException();

		Assert.True(string.IsNullOrEmpty(exception.Message));
		Assert.NotNull(exception.Errors);
		Assert.Empty(exception.Errors);
	}

	[Fact]
	public void Constructor_WithMessage_KeepsMessageAndStartsWithNoErrors()
	{
		ValidationException exception = new ValidationException("validation failed");

		Assert.Equal("validation failed", exception.Message);
		Assert.Empty(exception.Errors);
	}

	[Fact]
	public void AddError_OnExceptionWithoutMessage_SetsMessageFromFirstError()
	{
		ValidationException exception = new ValidationException();

		exception.AddError("myfield", "first error");

		Assert.Equal("first error", exception.Message);
		Assert.Single(exception.Errors);
	}

	[Fact]
	public void AddError_OnExceptionWithMessage_DoesNotOverwriteMessage()
	{
		ValidationException exception = new ValidationException("existing message");

		exception.AddError("myfield", "first error");

		Assert.Equal("existing message", exception.Message);
	}

	[Fact]
	public void AddError_MapsArgumentsToValidationError()
	{
		ValidationException exception = new ValidationException();

		exception.AddError("MyField", "first error", 3);

		ValidationError error = exception.Errors.Single();
		Assert.Equal("myfield", error.PropertyName);
		Assert.Equal("first error", error.Message);
		Assert.Equal(3, error.Index);
		Assert.False(error.IsSystem);
	}

	[Fact]
	public void AddError_CalledTwice_AccumulatesErrorsInOrder()
	{
		ValidationException exception = new ValidationException();

		exception.AddError("first", "first error");
		exception.AddError("second", "second error");

		Assert.Equal(2, exception.Errors.Count);
		Assert.Equal("first", exception.Errors[0].PropertyName);
		Assert.Equal("second", exception.Errors[1].PropertyName);
	}

	[Fact]
	public void CheckAndThrow_WithoutErrors_DoesNotThrow()
	{
		ValidationException exception = new ValidationException();

		exception.CheckAndThrow();
	}

	[Fact]
	public void CheckAndThrow_WithErrors_ThrowsItself()
	{
		ValidationException exception = new ValidationException();
		exception.AddError("myfield", "first error");

		ValidationException thrown = Assert.Throws<ValidationException>(() => exception.CheckAndThrow());

		Assert.Same(exception, thrown);
	}
}