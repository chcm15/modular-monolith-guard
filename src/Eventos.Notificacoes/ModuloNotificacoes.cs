using Eventos.Compartilhado;
using Eventos.Inscricoes.Contratos;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Eventos.Notificacoes;

/// <summary>Única porta pública do módulo: registra serviços e rotas. Todo o resto é internal.</summary>
public static class ModuloNotificacoes
{
    public static IServiceCollection AdicionarModuloNotificacoes(this IServiceCollection services)
    {
        services.AddSingleton<CaixaDeSaida>();
        services.AddSingleton<AvisosDeInscricao>();
        services.AddSingleton<IAssinante<InscricaoConfirmada>>(sp => sp.GetRequiredService<AvisosDeInscricao>());
        services.AddSingleton<IAssinante<InscricaoCancelada>>(sp => sp.GetRequiredService<AvisosDeInscricao>());
        return services;
    }

    public static IEndpointRouteBuilder MapearModuloNotificacoes(this IEndpointRouteBuilder app)
    {
        app.MapGet("/notificacoes", (string para, CaixaDeSaida caixa) => Results.Ok(caixa.Para(para.Trim().ToLowerInvariant())))
            .WithTags("Notificações");
        return app;
    }
}
