using LostieLauncher.Services;

namespace LostieLauncher.Tests.Services;

public class SpecialVersionConfigParserTests
{
    [Fact]
    public void Parse_WithAllRequiredFields_ReturnsPopulatedConfig()
    {
        var content = TestData.SpecialVersionConfigText();

        var config = SpecialVersionConfigParser.Parse(content);

        config.ShouldNotBeNull();
        config.Sha256.ShouldBe("abc");
        config.Tipo.ShouldBe("beta");
        config.JuegoPrincipal.ShouldBe(Guid.Parse(TestData.SpecialVersionGuid));
        config.Version.ShouldBe("1.2.3");
        config.Archivo.ShouldBe("game.zip");
    }

    [Fact]
    public void Parse_AcceptsCarriageReturnsAndExtraWhitespacePerLine()
    {
        var content = "  sha256 = abc  \n tipo=beta\njuego-principal=" + TestData.SpecialVersionGuid + "\nvers=1.0.0\narchivo=g.zip\n";

        var config = SpecialVersionConfigParser.Parse(content);

        config.ShouldNotBeNull();
        config.Sha256.ShouldBe("abc");
        config.Tipo.ShouldBe("beta");
    }

    [Fact]
    public void Parse_KeysAreCaseInsensitive()
    {
        var content = "SHA256=abc\nTipo=beta\nJUEGO-PRINCIPAL=" + TestData.SpecialVersionGuid + "\nVers=2.0.0\nArchivo=g.zip";

        var config = SpecialVersionConfigParser.Parse(content);

        config.ShouldNotBeNull();
        config.Version.ShouldBe("2.0.0");
    }

    [Theory]
    [InlineData("sha256")]
    [InlineData("tipo")]
    [InlineData("juego-principal")]
    [InlineData("vers")]
    [InlineData("archivo")]
    public void Parse_WhenRequiredKeyMissing_ReturnsNull(string missingKey)
    {
        var content = TestData.SpecialVersionConfigText(omitKey: missingKey);

        var config = SpecialVersionConfigParser.Parse(content);

        config.ShouldBeNull();
    }

    [Fact]
    public void Parse_WhenJuegoPrincipalIsNotAGuid_ReturnsNull()
    {
        var content = TestData.SpecialVersionConfigText(overrideKey: "juego-principal", overrideValue: "not-a-guid");

        var config = SpecialVersionConfigParser.Parse(content);

        config.ShouldBeNull();
    }

    [Fact]
    public void Parse_IgnoresLinesWithoutEqualsSignAndEmptyLines()
    {
        var content = $"# this is a comment\n\n{TestData.SpecialVersionConfigText()}\nbroken-line";

        var config = SpecialVersionConfigParser.Parse(content);

        config.ShouldNotBeNull();
    }

    [Fact]
    public void Parse_WhenContentIsEmpty_ReturnsNull()
    {
        var content = string.Empty;

        var config = SpecialVersionConfigParser.Parse(content);

        config.ShouldBeNull();
    }
}
