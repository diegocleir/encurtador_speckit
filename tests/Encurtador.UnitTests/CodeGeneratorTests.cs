using Encurtador.Api.Domain;

namespace Encurtador.UnitTests;

public class CodeGeneratorTests
{
    [Fact]
    public void Generate_ReturnsCodeWith7AlphanumericCharacters()
    {
        var code = CodeGenerator.Generate();

        Assert.Equal(7, code.Length);
        Assert.All(code, character => Assert.True(char.IsAsciiLetterOrDigit(character)));
    }

    [Fact]
    public void Generate_RepeatedCalls_ProduceDistinctCodes()
    {
        var codes = Enumerable.Range(0, 200).Select(_ => CodeGenerator.Generate()).ToList();

        Assert.Equal(codes.Count, codes.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Generate_DoesNotProduceSequentialPattern()
    {
        var codes = Enumerable.Range(0, 50).Select(_ => CodeGenerator.Generate()).ToList();

        var prefixes = codes.Select(code => code[..2]).Distinct().Count();
        Assert.True(prefixes > 1, "códigos gerados não devem repetir prefixos em sequência");
    }
}
