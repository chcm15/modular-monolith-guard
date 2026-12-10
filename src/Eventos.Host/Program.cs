using Eventos.Catalogo;
using Eventos.Compartilhado;
using Eventos.Host;
using Eventos.Inscricoes;
using Eventos.Notificacoes;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IBarramento, BarramentoEmProcesso>();

// O host é a raiz de composição: o único projeto que conhece a implementação de todos os módulos.
builder.Services
    .AdicionarModuloCatalogo()
    .AdicionarModuloInscricoes()
    .AdicionarModuloNotificacoes();

var app = builder.Build();

app.UseExceptionHandler(erro => erro.Run(async contexto =>
{
    var excecao = contexto.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    if (excecao is RegraVioladaException regra)
    {
        contexto.Response.StatusCode = regra.Status;
        await Results.Problem(regra.Message, statusCode: regra.Status, extensions: new Dictionary<string, object?> { ["code"] = regra.Codigo })
            .ExecuteAsync(contexto);
        return;
    }

    contexto.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await Results.Problem("Erro inesperado.", statusCode: 500).ExecuteAsync(contexto);
}));

app.MapOpenApi();
app.MapearModuloCatalogo();
app.MapearModuloInscricoes();
app.MapearModuloNotificacoes();

app.Run();

public partial class Program;
