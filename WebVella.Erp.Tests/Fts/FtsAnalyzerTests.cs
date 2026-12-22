using WebVella.Erp.Fts;

namespace WebVella.Erp.Tests.Fts;

public class FtsAnalyzerTests
{
	private readonly FtsAnalyzer _analyzer = new FtsAnalyzer();

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void ProcessText_EmptyOrWhitespaceText_ReturnsEmptyString(string text)
	{
		string result = _analyzer.ProcessText(text);

		Assert.Equal(string.Empty, result);
	}

	[Fact]
	public void ProcessText_OnlyStopWord_ReturnsEmptyString()
	{
		string result = _analyzer.ProcessText("а");

		Assert.Equal(string.Empty, result);
	}

	[Fact]
	public void ProcessText_BulgarianWords_ReturnsStems()
	{
		string result = _analyzer.ProcessText("Децата играят");

		Assert.Equal("деца игра", result);
	}

	[Fact]
	public void ProcessText_MultipleWords_JoinsStemsWithSingleSpace()
	{
		string result = _analyzer.ProcessText("хубав човек");

		Assert.Equal("хубав чове", result);
	}

	[Fact]
	public void ProcessText_DropsStopWordsBetweenContentWords()
	{
		string result = _analyzer.ProcessText("Децата на играят");

		Assert.Equal("деца игра", result);
	}

	[Fact]
	public void ProcessText_WordsWithoutBulgarianVowels_AreKeptLowered()
	{
		string result = _analyzer.ProcessText("The Quick Brown");

		Assert.Equal("the quick brown", result);
	}

	[Theory]
	[InlineData("Децата играят")]
	[InlineData("Децата, играят!")]
	[InlineData("Децата - играят")]
	[InlineData("  Децата   играят  ")]
	public void ProcessText_SeparatorsAreIgnored(string text)
	{
		string result = _analyzer.ProcessText(text);

		Assert.Equal("деца игра", result);
	}

	[Fact]
	public void ProcessText_DoesNotLeaveTrailingSpace()
	{
		string result = _analyzer.ProcessText("Децата играят");

		Assert.Equal(result.TrimEnd(), result);
	}

	[Fact]
	public void ProcessText_SameText_Twice_ReturnsSameResult()
	{
		string first = _analyzer.ProcessText("Децата играят");
		string second = _analyzer.ProcessText("Децата играят");

		Assert.Equal(first, second);
	}
}
