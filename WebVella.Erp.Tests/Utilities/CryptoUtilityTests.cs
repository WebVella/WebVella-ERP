using System.Security.Cryptography;
using System.Text;
using WebVella.Erp.Utilities;

namespace WebVella.Erp.Tests.Utilities;

public class CryptoUtilityTests
{
	private const string TestKey = "0123456789abcdef0123456789abcdef";
	private const string OtherKey = "ffffffffffffffffffffffffffffffff";

	#region <--- MD5 hashes --->

	[Fact]
	public void ComputeMD5Hash_KnownInput_ReturnsDashSeparatedUpperCaseHex()
	{
		string result = CryptoUtility.ComputeMD5Hash("abc");

		Assert.Equal("CE-14-73-CF-80-C6-B3-FD-A8-E3-DF-C0-06-AD-C3-15", result);
	}

	[Fact]
	public void ComputeMD5Hash_EmptyString_ReturnsHashOfEmptyByteArray()
	{
		string result = CryptoUtility.ComputeMD5Hash(string.Empty);

		Assert.Equal("D4-1D-8C-D9-8F-00-B2-04-E9-80-09-98-EC-F8-42-7E", result);
	}

	[Fact]
	public void ComputeMD5Hash_SameInput_Twice_ReturnsSameHash()
	{
		string first = CryptoUtility.ComputeMD5Hash("webvella");
		string second = CryptoUtility.ComputeMD5Hash("webvella");

		Assert.Equal(first, second);
	}

	[Fact]
	public void ComputeMD5Hash_DifferentInputs_ReturnsDifferentHashes()
	{
		string first = CryptoUtility.ComputeMD5Hash("webvella");
		string second = CryptoUtility.ComputeMD5Hash("WebVella");

		Assert.NotEqual(first, second);
	}

	[Fact]
	public void ComputeMD5HashBytes_KnownInput_ReturnsSixteenBytes()
	{
		byte[] result = CryptoUtility.ComputeMD5HashBytes("abc");

		Assert.Equal(16, result.Length);
		Assert.Equal("ce1473cf80c6b3fda8e3dfc006adc315", ToHex(result));
	}

	[Fact]
	public void ComputeMD5HashBytes_KnownInput_MatchesStringHash()
	{
		byte[] bytes = CryptoUtility.ComputeMD5HashBytes("abc");
		string hash = CryptoUtility.ComputeMD5Hash("abc");

		Assert.Equal(hash, BitConverter.ToString(bytes));
	}

	[Fact]
	public void ComputeOddMD5Hash_KnownInput_ReturnsLowerCaseHexWithoutSeparators()
	{
		string result = CryptoUtility.ComputeOddMD5Hash("abc");

		Assert.Equal("ce1473cf80c6b3fda8e3dfc006adc315", result);
		Assert.DoesNotContain("-", result);
	}

	[Fact]
	public void ComputePhpLikeMD5Hash_KnownInput_ReturnsLowerCaseHexWithoutSeparators()
	{
		string result = CryptoUtility.ComputePhpLikeMD5Hash("abc");

		Assert.Equal("900150983cd24fb0d6963f7d28e17f72", result);
	}

	[Fact]
	public void ComputePhpLikeMD5Hash_EmptyString_ReturnsHashOfEmptyByteArray()
	{
		string result = CryptoUtility.ComputePhpLikeMD5Hash(string.Empty);

		Assert.Equal("d41d8cd98f00b204e9800998ecf8427e", result);
	}

	#endregion

	#region <--- Text encryption --->

	[Fact]
	public void EncryptText_DecryptText_RoundTripsPlainText()
	{
		string plainText = "sensitive value";

		string encrypted = Encrypt(plainText, TestKey);
		string decrypted = Decrypt(encrypted, TestKey);

		Assert.Equal(plainText, decrypted);
	}

	[Theory]
	[InlineData("")]
	[InlineData("a")]
	[InlineData("text with spaces")]
	[InlineData("tab\tseparated")]
	[InlineData("punctuation: !@#$%^&*()")]
	public void EncryptText_DecryptText_RoundTripsVariousTexts(string plainText)
	{
		string encrypted = Encrypt(plainText, TestKey);
		string decrypted = Decrypt(encrypted, TestKey);

		Assert.Equal(plainText, decrypted);
	}

	[Fact]
	public void EncryptText_DecryptText_RoundTripsNonAsciiText()
	{
		string plainText = "unic" + char.ConvertFromUtf32(0x00fc) + "code text";

		string encrypted = Encrypt(plainText, TestKey);
		string decrypted = Decrypt(encrypted, TestKey);

		Assert.Equal(plainText, decrypted);
	}

	[Fact]
	public void EncryptText_ReturnsValidBase64ThatDiffersFromPlainText()
	{
		string plainText = "sensitive value";

		string encrypted = Encrypt(plainText, TestKey);

		Assert.NotEqual(plainText, encrypted);
		byte[] decodedBytes = Convert.FromBase64String(encrypted);
		Assert.NotEmpty(decodedBytes);
	}

	[Fact]
	public void EncryptText_DifferentKeys_ProduceDifferentCipherText()
	{
		string first = Encrypt("sensitive value", TestKey);
		string second = Encrypt("sensitive value", OtherKey);

		Assert.NotEqual(first, second);
	}

	[Fact]
	public void EncryptText_KeyShorterThanLegalKeySize_IsPaddedAndStillRoundTrips()
	{
		string shortKey = "short";

		string encrypted = Encrypt("sensitive value", shortKey);
		string decrypted = Decrypt(encrypted, shortKey);

		Assert.Equal("sensitive value", decrypted);
	}

	[Fact]
	public void EncryptText_OverloadWithoutKey_RoundTripsWithConfiguredKey()
	{
		string encrypted = CryptoUtility.EncryptText("sensitive value", Aes.Create());
		string decrypted = CryptoUtility.DecryptText(encrypted, Aes.Create());

		Assert.Equal("sensitive value", decrypted);
	}

	#endregion

	#region <--- Data encryption --->

	[Fact]
	public void EncryptData_DecryptData_RoundTripsBytes()
	{
		byte[] plainData = new byte[] { 0, 1, 2, 253, 254, 255, 65, 66, 67 };

		byte[] encrypted = EncryptData(plainData, TestKey);
		byte[] decrypted = DecryptData(encrypted, TestKey);

		Assert.Equal(plainData, decrypted);
	}

	[Fact]
	public void EncryptData_ReturnsDifferentBytesThanInput()
	{
		byte[] plainData = new byte[] { 1, 2, 3, 4, 5 };

		byte[] encrypted = EncryptData(plainData, TestKey);

		Assert.NotEqual(plainData, encrypted);
	}

	[Fact]
	public void EncryptData_DifferentKeys_ProduceDifferentCipherText()
	{
		byte[] plainData = Encoding.UTF8.GetBytes("binary payload");

		byte[] first = EncryptData(plainData, TestKey);
		byte[] second = EncryptData(plainData, OtherKey);

		Assert.NotEqual(first, second);
	}

	[Fact]
	public void EncryptData_OverloadWithoutKey_RoundTripsWithConfiguredKey()
	{
		byte[] plainData = Encoding.UTF8.GetBytes("binary payload");

		byte[] encrypted = CryptoUtility.EncryptData(plainData, Aes.Create());
		byte[] decrypted = CryptoUtility.DecryptData(encrypted, Aes.Create());

		Assert.Equal(plainData, decrypted);
	}

	#endregion

	private static string Encrypt(string plainText, string key)
	{
		return CryptoUtility.EncryptText(plainText, key, Aes.Create());
	}

	private static string Decrypt(string cipherText, string key)
	{
		return CryptoUtility.DecryptText(cipherText, key, Aes.Create());
	}

	private static byte[] EncryptData(byte[] data, string key)
	{
		return CryptoUtility.EncryptData(data, key, Aes.Create());
	}

	private static byte[] DecryptData(byte[] data, string key)
	{
		return CryptoUtility.DecryptData(data, key, Aes.Create());
	}

	private static string ToHex(byte[] bytes)
	{
		StringBuilder builder = new StringBuilder();
		foreach (byte b in bytes)
			builder.Append(b.ToString("x2"));
		return builder.ToString();
	}
}