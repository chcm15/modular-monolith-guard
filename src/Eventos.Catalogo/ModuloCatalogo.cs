using Eventos.Catalogo.Contratos;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Eventos.Catalogo;

/// <summary>Única porta pública do módulo: registra serviços e rotas. Todo o resto é internal.</summary>
public static class ModuloCatalogo
{
    public static IServiceCollection AdicionarModuloCatalogo(this IServiceCollection services)
    {
        services.AddSingleton<RepositorioDeEventos>();
        services.AddSingleton<ServicoDeCatalogo>();
        services.AddSingleton<IConsultaDeCatalogo>(sp => sp.GetRequiredService<ServicoDeCatalogo>());
        services.AddSingleton<IReservaDeVagas>(sp => sp.GetRequiredService<ServicoDeCatalogo>());
        return services;
    }

    public static IEndpointRouteBuilder MapearModuloCatalogo(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/catalogo/eventos").WithTags("Catálogo");

        grupo.MapPost("/", (NovoEvento novo, ServicoDeCatalogo catalogo) =>
        {
            var evento = catalogo.Criar(novo.Titulo, novo.Data, novo.Vagas);
            return Results.Created($"/catalogo/eventos/{evento.Id}", evento);
        });

        grupo.MapGet("/{id:guid}", async (Guid id, IConsultaDeCatalogo catalogo, CancellationToken ct) =>
            await catalogo.ObterAsync(id, ct) is { } evento ? Results.Ok(evento) : Results.NotFound());

        return app;
    }

    internal sealed record NovoEvento(string Titulo, DateOnly Data, int Vagas);
}
