using Eventos.Catalogo.Contratos;
using Eventos.Compartilhado;
using Eventos.Inscricoes;
using Eventos.Inscricoes.Contratos;

namespace Eventos.Modulos.Tests;

/// <summary>O módulo de inscrições testado sozinho: o catálogo entra como dublê dos contratos, sem a implementação real.</summary>
public sealed class InscricoesTests
{
    private readonly CatalogoFalso _catalogo = new();
    private readonly BarramentoQueGrava _barramento = new();
    private readonly ServicoDeInscricoes _servico;

    public InscricoesTests() =>
        _servico = new ServicoDeInscricoes(new RepositorioDeInscricoes(), _catalogo, _catalogo, _barramento, TimeProvider.System);

    [Fact]
    public async Task Inscricao_reserva_vaga_e_publica_o_fato()
    {
        var evento = _catalogo.Novo(vagas: 2);

        var inscricao = await _servico.InscreverAsync(evento, "Pessoa Um", " Pessoa1@Example.com ", default);

        Assert.Equal(1, _catalogo.Reservadas[evento]);
        var fato = Assert.IsType<InscricaoConfirmada>(Assert.Single(_barramento.Publicados));
        Assert.Equal(inscricao.Id, fato.InscricaoId);
        Assert.Equal("pessoa1@example.com", fato.EmailDoParticipante);
    }

    [Fact]
    public async Task Evento_lotado_recusa_e_nao_publica_nada()
    {
        var evento = _catalogo.Novo(vagas: 1);
        await _servico.InscreverAsync(evento, "Pessoa Um", "pessoa1@example.com", default);

        var erro = await Assert.ThrowsAsync<RegraVioladaException>(() => _servico.InscreverAsync(evento, "Pessoa Dois", "pessoa2@example.com", default));

        Assert.Equal("inscricoes.esgotado", erro.Codigo);
        Assert.Single(_barramento.Publicados);
    }

    [Fact]
    public async Task Mesmo_email_no_mesmo_evento_e_conflito_e_nao_gasta_vaga()
    {
        var evento = _catalogo.Novo(vagas: 5);
        await _servico.InscreverAsync(evento, "Pessoa Um", "pessoa1@example.com", default);

        var erro = await Assert.ThrowsAsync<RegraVioladaException>(() => _servico.InscreverAsync(evento, "Outro Nome", "PESSOA1@example.com", default));

        Assert.Equal(409, erro.Status);
        Assert.Equal(1, _catalogo.Reservadas[evento]);
    }

    [Fact]
    public async Task Cancelar_libera_a_vaga_e_permite_nova_inscricao_com_o_mesmo_email()
    {
        var evento = _catalogo.Novo(vagas: 1);
        var inscricao = await _servico.InscreverAsync(evento, "Pessoa Um", "pessoa1@example.com", default);

        await _servico.CancelarAsync(inscricao.Id, default);
        await _servico.InscreverAsync(evento, "Pessoa Um", "pessoa1@example.com", default);

        Assert.Equal(1, _catalogo.Reservadas[evento]);
        Assert.Contains(_barramento.Publicados, e => e is InscricaoCancelada);
        await Assert.ThrowsAsync<RegraVioladaException>(() => _servico.CancelarAsync(inscricao.Id, default));
    }

    [Fact]
    public async Task Evento_inexistente_e_404()
    {
        var erro = await Assert.ThrowsAsync<RegraVioladaException>(() => _servico.InscreverAsync(Guid.NewGuid(), "Pessoa", "p@example.com", default));
        Assert.Equal(404, erro.Status);
    }

    private sealed class CatalogoFalso : IConsultaDeCatalogo, IReservaDeVagas
    {
        private readonly Dictionary<Guid, int> _vagas = [];

        public Dictionary<Guid, int> Reservadas { get; } = [];

        public Guid Novo(int vagas)
        {
            var id = Guid.NewGuid();
            _vagas[id] = vagas;
            Reservadas[id] = 0;
            return id;
        }

        public Task<EventoResumo?> ObterAsync(Guid eventoId, CancellationToken ct) =>
            Task.FromResult(_vagas.TryGetValue(eventoId, out var v) ? new EventoResumo(eventoId, "Evento de teste", new DateOnly(2026, 4, 1), v, v - Reservadas[eventoId]) : null);

        public Task<bool> TentarReservarAsync(Guid eventoId, CancellationToken ct)
        {
            if (Reservadas[eventoId] >= _vagas[eventoId])
            {
                return Task.FromResult(false);
            }

            Reservadas[eventoId]++;
            return Task.FromResult(true);
        }

        public Task LiberarAsync(Guid eventoId, CancellationToken ct)
        {
            Reservadas[eventoId]--;
            return Task.CompletedTask;
        }
    }

    private sealed class BarramentoQueGrava : IBarramento
    {
        public List<IEventoDeIntegracao> Publicados { get; } = [];

        public Task PublicarAsync<TEvento>(TEvento evento, CancellationToken ct)
            where TEvento : IEventoDeIntegracao
        {
            Publicados.Add(evento);
            return Task.CompletedTask;
        }
    }
}
