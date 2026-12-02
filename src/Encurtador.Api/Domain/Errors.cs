namespace Encurtador.Api.Domain;

public abstract class DomainException(string message) : Exception(message);

public sealed class LinkValidationException(string message) : DomainException(message);

public sealed class CodeInUseException(string code)
    : DomainException($"O código '{code}' já está em uso por outro link.")
{
    public string Code => code;
}

public sealed class LinkNotFoundException(string code)
    : DomainException($"Nenhum link existe com o código '{code}'.")
{
    public string Code => code;
}
