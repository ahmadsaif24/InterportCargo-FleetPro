using System.Text.RegularExpressions;
using InterportCargo.Application.Utils;
using Microsoft.Extensions.Configuration;

namespace InterportCargoTest;

[TestClass]
public sealed class EmployeeKeyGeneratorTests
{
    private const string ValidSecretA =
        "AQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQE=";

    private const string ValidSecretB =
        "AgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgI=";

    private static readonly Regex KeyPattern = new("^[0-9a-f]{8}$");

    private static IConfiguration BuildConfig(string? secret)
    {
        var data = new Dictionary<string, string?>();
        if (secret is not null)
        {
            data["Security:EmployeeKeySecret"] = secret;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(data)
            .Build();
    }

    private static EmployeeKeyGenerator CreateGenerator(string secret = ValidSecretA)
        => new(BuildConfig(secret));

    [TestMethod]
    public void Constructor_Throws_When_Secret_Missing()
    {
        var ex = Assert.ThrowsException<InvalidOperationException>(
            () => new EmployeeKeyGenerator(BuildConfig(null)));

        StringAssert.Contains(ex.Message, "Security:EmployeeKeySecret");
        StringAssert.Contains(ex.Message, "missing");
    }

    [TestMethod]
    public void Constructor_Throws_When_Secret_Is_Not_Base64()
    {
        var ex = Assert.ThrowsException<InvalidOperationException>(
            () => new EmployeeKeyGenerator(BuildConfig("not-base64-!!!")));

        StringAssert.Contains(ex.Message, "base64");
        Assert.IsInstanceOfType(ex.InnerException, typeof(FormatException));
    }

    [DataTestMethod]
    [DataRow("")]
    [DataRow("AAAA")]
    [DataRow("AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8gIQ==")]
    public void Constructor_Throws_When_Decoded_Key_Is_Wrong_Length(string secret)
    {
        var ex = Assert.ThrowsException<InvalidOperationException>(
            () => new EmployeeKeyGenerator(BuildConfig(secret)));

        StringAssert.Contains(ex.Message, "32 bytes");
    }

    [TestMethod]
    public void Encode_Returns_8_Char_Lowercase_Hex_String()
    {
        var generator = CreateGenerator();

        var key = generator.Encode(42, "alice@example.com");

        Assert.AreEqual(8, key.Length);
        StringAssert.Matches(key, KeyPattern);
    }

    [TestMethod]
    public void Encode_Is_Deterministic_For_Same_Inputs()
    {
        var generator = CreateGenerator();

        var first = generator.Encode(42, "alice@example.com");
        var second = generator.Encode(42, "alice@example.com");

        Assert.AreEqual(first, second);
    }

    [TestMethod]
    public void Encode_Is_Deterministic_Across_Generator_Instances_With_Same_Secret()
    {
        var keyA = CreateGenerator().Encode(42, "alice@example.com");
        var keyB = CreateGenerator().Encode(42, "alice@example.com");

        Assert.AreEqual(keyA, keyB);
    }

    [TestMethod]
    public void Encode_Returns_Different_Keys_For_Different_Employee_Ids()
    {
        var generator = CreateGenerator();

        var first = generator.Encode(1, "alice@example.com");
        var second = generator.Encode(2, "alice@example.com");

        Assert.AreNotEqual(first, second);
    }

    [TestMethod]
    public void Encode_Returns_Different_Keys_For_Different_Emails()
    {
        var generator = CreateGenerator();

        var first = generator.Encode(42, "alice@example.com");
        var second = generator.Encode(42, "bob@example.com");

        Assert.AreNotEqual(first, second);
    }

    [TestMethod]
    public void Encode_Returns_Different_Keys_For_Different_Master_Secrets()
    {
        var keyA = CreateGenerator(ValidSecretA).Encode(42, "alice@example.com");
        var keyB = CreateGenerator(ValidSecretB).Encode(42, "alice@example.com");

        Assert.AreNotEqual(keyA, keyB);
    }

    [DataTestMethod]
    [DataRow("alice@example.com", "ALICE@EXAMPLE.COM")]
    [DataRow("alice@example.com", "Alice@Example.Com")]
    public void Encode_Is_Case_Insensitive_On_Email(string lower, string mixed)
    {
        var generator = CreateGenerator();

        Assert.AreNotEqual(
            generator.Encode(42, lower),
            generator.Encode(42, mixed));
    }
}
