namespace Encurtador.Api.Domain;

public static class CodeRules
{
    public const int MinLength = 4;
    public const int MaxLength = 20;

    // Códigos personalizados: 4–20 caracteres alfanuméricos (RF-3).
    public static bool IsValid(string code) =>
        !string.IsNullOrEmpty(code)
        && code.Length is >= MinLength and <= MaxLength
        && code.All(char.IsAsciiLetterOrDigit);
}
