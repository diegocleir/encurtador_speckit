using Encurtador.Api.Application;
using Encurtador.Api.Domain;
using Encurtador.Api.Endpoints;
using Encurtador.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.Configure<ShortenerOptions>(
    builder.Configuration.GetSection(ShortenerOptions.SectionName));
builder.Services.AddScoped<ILinkStore, EfLinkStore>();
builder.Services.AddScoped<LinkService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Func<string>>(CodeGenerator.Generate);

var app = builder.Build();

// Erros de domínio viram ProblemDetails com mensagem em português (constituição III/V).
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (DomainException exception)
    {
        var (status, title, type) = exception switch
        {
            LinkValidationException => (
                StatusCodes.Status400BadRequest,
                "Erro de validação",
                "https://tools.ietf.org/html/rfc9110#section-15.5.1"),
            CodeInUseException => (
                StatusCodes.Status409Conflict,
                "Código em uso",
                "https://tools.ietf.org/html/rfc9110#section-15.5.10"),
            LinkNotFoundException => (
                StatusCodes.Status404NotFound,
                "Link não encontrado",
                "https://tools.ietf.org/html/rfc9110#section-15.5.5"),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Erro interno",
                "https://tools.ietf.org/html/rfc9110#section-15.5.1"),
        };

        await Results.Problem(detail: exception.Message, statusCode: status, title: title, type: type)
            .ExecuteAsync(context);
    }
    catch (BadHttpRequestException)
    {
        await Results.Problem(
                detail: "O corpo da requisição está mal formatado ou ausente.",
                statusCode: StatusCodes.Status400BadRequest,
                title: "Erro de validação",
                type: "https://tools.ietf.org/html/rfc9110#section-15.5.1")
            .ExecuteAsync(context);
    }
});

app.MapLinkEndpoints();
app.MapRedirectEndpoints();

app.Run();

public partial class Program;
