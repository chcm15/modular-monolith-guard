using Eventos.Compartilhado;

namespace Eventos.Host;

/// <summary>
/// Entrega o evento a todos os assinantes registrados, no mesmo processo, logo após a operação.
/// Basta para um monólito. Ao extrair um módulo, esta peça é trocada por outbox e broker, sem mudar quem publica.
/// </summary>
internal sealed class BarramentoEmProcesso(IServiceProvider services, ILogger<BarramentoEmProcesso> log) : IBarramento
{
    public async Task PublicarAsync<TEvento>(TEvento evento, CancellationToken ct)
        where TEvento : IEventoDeIntegracao
    {
        foreach (var assinante in services.GetServices<IAssinante<TEvento>>())
        {
            try
            {
                await assinante.TratarAsync(evento, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Falha de um assinante não desfaz a operação de quem publicou nem impede os outros.
                log.LogError(ex, "Assinante {Assinante} falhou ao tratar {Evento} {Id}.", assinante.GetType().Name, typeof(TEvento).Name, evento.Id);
            }
        }
    }
}
