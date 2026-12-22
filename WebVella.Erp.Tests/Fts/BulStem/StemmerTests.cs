using WebVella.Erp.Fts.BulStem;

namespace WebVella.Erp.Tests.Fts.BulStem;

public class StemmerTests
{
	[Theory]
	[InlineData(StemmingLevel.Low)]
	[InlineData(StemmingLevel.Medium)]
	[InlineData(StemmingLevel.High)]
	public void Constructor_WithLevel_ExposesThatLevel(StemmingLevel level)
	{
		Stemmer stemmer = new Stemmer(level);

		Assert.Equal(level, stemmer.Level);
	}

	[Fact]
	public void Constructor_WithoutLevel_DefaultsToLow()
	{
		Stemmer stemmer = new Stemmer();

		Assert.Equal(StemmingLevel.Low, stemmer.Level);
	}

	[Theory]
	[InlineData("ABC", "abc")]
	[InlineData("AbC", "abc")]
	public void Stem_WordWithoutBulgarianVowels_ReturnsLoweredWord(string word, string expected)
	{
		Stemmer stemmer = new Stemmer(StemmingLevel.Low);

		Assert.Equal(expected, stemmer.Stem(word));
	}

	[Fact]
	public void Stem_EmptyWord_ReturnsEmptyString()
	{
		Stemmer stemmer = new Stemmer(StemmingLevel.Low);

		Assert.Equal(string.Empty, stemmer.Stem(string.Empty));
	}

	[Theory]
	[InlineData("децата", "деца")]
	[InlineData("играят", "игра")]
	[InlineData("човек", "чове")]
	[InlineData("черно", "черн")]
	public void Stem_LowLevel_StemsWordWithBulgarianSuffix(string word, string expected)
	{
		Stemmer stemmer = new Stemmer(StemmingLevel.Low);

		Assert.Equal(expected, stemmer.Stem(word));
	}

	[Theory]
	[InlineData("децата", "децат")]
	[InlineData("играят", "игра")]
	[InlineData("човек", "човек")]
	public void Stem_MediumLevel_UsesMediumRules(string word, string expected)
	{
		Stemmer stemmer = new Stemmer(StemmingLevel.Medium);

		Assert.Equal(expected, stemmer.Stem(word));
	}

	[Theory]
	[InlineData("децата", "децата")]
	[InlineData("играят", "играят")]
	[InlineData("човек", "човек")]
	public void Stem_HighLevel_LeavesWordUnchanged(string word, string expected)
	{
		Stemmer stemmer = new Stemmer(StemmingLevel.High);

		Assert.Equal(expected, stemmer.Stem(word));
	}

	[Fact]
	public void Stem_SameWord_Twice_ReturnsSameResult()
	{
		Stemmer stemmer = new Stemmer(StemmingLevel.Low);

		Assert.Equal(stemmer.Stem("децата"), stemmer.Stem("децата"));
	}

	[Fact]
	public void SetLevel_ReloadsRules_SoStemmingChanges()
	{
		Stemmer stemmer = new Stemmer(StemmingLevel.Low);
		Assert.Equal("деца", stemmer.Stem("децата"));

		stemmer.SetLevel(StemmingLevel.High);

		Assert.Equal("децата", stemmer.Stem("децата"));
	}

	[Fact]
	public void StemText_EmptyText_ReturnsEmptyString()
	{
		Stemmer stemmer = new Stemmer(StemmingLevel.Low);

		Assert.Equal(string.Empty, stemmer.StemText(string.Empty));
	}

	[Fact]
	public void StemText_SplitsOnSeparatorsAndJoinsStemsWithSingleSpace()
	{
		Stemmer stemmer = new Stemmer(StemmingLevel.Low);

		string result = stemmer.StemText("Децата, играят!");

		Assert.Equal("деца игра", result);
	}

	[Fact]
	public void StemText_WordsWithoutBulgarianVowels_AreReturnedLoweredAndUnchanged()
	{
		Stemmer stemmer = new Stemmer(StemmingLevel.Low);

		string result = stemmer.StemText("One Two Three");

		Assert.Equal("one two three", result);
	}

	[Fact]
	public void StemText_DoesNotLeaveTrailingSpace()
	{
		Stemmer stemmer = new Stemmer(StemmingLevel.Low);

		string result = stemmer.StemText("децата");

		Assert.Equal(result.TrimEnd(), result);
	}
}
