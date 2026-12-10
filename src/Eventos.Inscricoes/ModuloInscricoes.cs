using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Eventos.Inscricoes;

/// <summary>Única porta pública do módulo: registra serviços e rotas. Todo o resto é internal.</summary>
public static class ModuloInscricoes
{
    public static IServiceCollection AdicionarModuloInscricoes(this IServiceCollection services)
    {
        services.AddSingleton<RepositorioDeInscricoes>();
        services.AddSingleton<ServicoDeInscricoes>();
        return services;
    }

    public static IEndpointRouteBuilder MapearModuloInscricoes(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/inscricoes").WithTags("Inscrições");

        grupo.MapPost("/", async (NovaInscricao nova, ServicoDeInscricoes servico, CancellationToken ct) =>
        {
            var inscricao = await servico.InscreverAsync(nova.EventoId, nova.Nome, nova.Email, ct);
            return Results.Created($"/inscricoes/{inscricao.Id}", inscricao);
        });

        grupo.MapGet("/{id:guid}", (Guid id, ServicoDeInscricoes servico) =>
            servico.Obter(id) is { } inscricao ? Results.Ok(inscricao) : Results.NotFound());

        grupo.MapDelete("/{id:guid}", async (Guid id, ServicoDeInscricoes servico, CancellationToken ct) =>
        {
            await servico.CancelarAsync(id, ct);
            return Results.NoContent();
        });

        return app;
    }

    internal sealed record NovaInscricao(Guid EventoId, string Nome, string Email);
}
