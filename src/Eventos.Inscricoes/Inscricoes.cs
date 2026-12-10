using System.Net.Mail;
using Eventos.Catalogo.Contratos;
using Eventos.Compartilhado;
using Eventos.Inscricoes.Contratos;

namespace Eventos.Inscricoes;

internal sealed record Inscricao(Guid Id, Guid EventoId, string TituloDoEvento, string Nome, string Email, bool Cancelada = false);

internal sealed class RepositorioDeInscricoes
{
    private readonly Dictionary<Guid, Inscricao> _inscricoes = [];
    private readonly Lock _trava = new();

    public bool TentarAdicionar(Inscricao inscricao)
    {
        lock (_trava)
        {
            if (_inscricoes.Values.Any(i => !i.Cancelada && i.EventoId == inscricao.EventoId && i.Email == inscricao.Email))
            {
                return false;
            }

            _inscricoes.Add(inscricao.Id, inscricao);
            return true;
        }
    }

    public Inscricao? Obter(Guid id)
    {
        lock (_trava)
        {
            return _inscricoes.GetValueOrDefault(id);
        }
    }

    public Inscricao? Cancelar(Guid id)
    {
        lock (_trava)
        {
            if (!_inscricoes.TryGetValue(id, out var atual) || atual.Cancelada)
            {
                return null;
            }

            return _inscricoes[id] = atual with { Cancelada = true };
        }
    }
}

/// <summary>
/// Inscreve participantes. Fala com o catálogo só pelos contratos (consulta e reserva de vaga)
/// e avisa os interessados publicando eventos de integração.
/// </summary>
internal sealed class ServicoDeInscricoes(
    RepositorioDeInscricoes repositorio, IConsultaDeCatalogo catalogo, IReservaDeVagas vagas, IBarramento barramento, TimeProvider relogio)
{
    public async Task<Inscricao> InscreverAsync(Guid eventoId, string nome, string email, CancellationToken ct)
    {
        email = email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(nome) || !MailAddress.TryCreate(email, out _))
        {
            throw new RegraVioladaException("inscricoes.dados_invalidos", "Informe nome e e-mail válidos.", 400);
        }

        var evento = await catalogo.ObterAsync(eventoId, ct)
            ?? throw new RegraVioladaException("inscricoes.evento_inexistente", "Evento não encontrado.", 404);

        var inscricao = new Inscricao(Guid.CreateVersion7(), eventoId, evento.Titulo, nome.Trim(), email);
        if (!repositorio.TentarAdicionar(inscricao))
        {
            throw new RegraVioladaException("inscricoes.duplicada", "Este e-mail já está inscrito neste evento.", 409);
        }

        if (!await vagas.TentarReservarAsync(eventoId, ct))
        {
            repositorio.Cancelar(inscricao.Id);
            throw new RegraVioladaException("inscricoes.esgotado", "Não há mais vagas neste evento.", 409);
        }

        await barramento.PublicarAsync(
            new InscricaoConfirmada(Guid.CreateVersion7(), relogio.GetUtcNow(), inscricao.Id, eventoId, evento.Titulo, inscricao.Nome, email), ct);
        return inscricao;
    }

    public async Task CancelarAsync(Guid inscricaoId, CancellationToken ct)
    {
        var cancelada = repositorio.Cancelar(inscricaoId)
            ?? throw new RegraVioladaException("inscricoes.inexistente", "Inscrição não encontrada ou já cancelada.", 404);

        await vagas.LiberarAsync(cancelada.EventoId, ct);
        await barramento.PublicarAsync(
            new InscricaoCancelada(Guid.CreateVersion7(), relogio.GetUtcNow(), cancelada.Id, cancelada.EventoId, cancelada.TituloDoEvento, cancelada.Email), ct);
    }

    public Inscricao? Obter(Guid id) => repositorio.Obter(id);
}
