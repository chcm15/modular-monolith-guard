using Eventos.Inscricoes.Contratos;
using Eventos.Notificacoes;

namespace Eventos.Modulos.Tests;

public sealed class NotificacoesTests
{
    [Fact]
    public async Task Mesmo_evento_entregue_duas_vezes_gera_uma_notificacao()
    {
        var caixa = new CaixaDeSaida();
        var avisos = new AvisosDeInscricao(caixa);
        var fato = new InscricaoConfirmada(Guid.NewGuid(), DateTimeOffset.UtcNow, Guid.NewGuid(), Guid.NewGuid(), "Oficina", "Pessoa Um", "pessoa1@example.com");

        await avisos.TratarAsync(fato, default);
        await avisos.TratarAsync(fato, default);

        var aviso = Assert.Single(caixa.Para("pessoa1@example.com"));
        Assert.Contains("Oficina", aviso.Assunto);
    }
}
