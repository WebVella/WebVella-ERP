using System.Text;
using WebVella.Erp.Utilities;

namespace WebVella.Erp.Tests.Utilities;

public class TextExtensionsTests
{
	[Fact]
	public void ToBase64_Utf8Text_ReturnsBase64EncodedString()
	{
		string result = Encoding.UTF8.ToBase64("hello");

		Assert.Equal("aGVsbG8=", result);
	}

	[Fact]
	public void ToBase64_NullText_ReturnsNull()
	{
		string result = Encoding.UTF8.ToBase64(null);

		Assert.Null(result);
	}

	[Fact]
	public void TryParseBase64_ValidBase64_ReturnsTrueAndDecodedText()
	{
		bool parsed = Encoding.UTF8.TryParseBase64("aGVsbG8=", out string decoded);

		Assert.True(parsed);
		Assert.Equal("hello", decoded);
	}

	[Fact]
	public void TryParseBase64_NullInput_ReturnsFalseAndNullOutput()
	{
		bool parsed = Encoding.UTF8.TryParseBase64(null, out string decoded);

		Assert.False(parsed);
		Assert.Null(decoded);
	}

	[Fact]
	public void TryParseBase64_InvalidBase64_ReturnsFalseAndNullOutput()
	{
		bool parsed = Encoding.UTF8.TryParseBase64("not-valid-base64!!", out string decoded);

		Assert.False(parsed);
		Assert.Null(decoded);
	}

	[Theory]
	[InlineData("user@example.com", true)]
	[InlineData("user.example.com", false)]
	[InlineData("User Name <user@example.com>", false)]
	[InlineData("", false)]
	[InlineData(null, false)]
	public void IsEmail_ReturnsExpectedResult(string? text, bool expected)
	{
		bool result = text.IsEmail();

		Assert.Equal(expected, result);
	}
}
