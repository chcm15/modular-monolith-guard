using Eventos.Compartilhado;
using Eventos.Inscricoes.Contratos;

namespace Eventos.Notificacoes;

internal sealed record Notificacao(Guid Id, Guid EventoDeOrigem, string Para, string Assunto, string Corpo, DateTimeOffset CriadaEm);

/// <summary>Caixa de saída simulada: guarda o que seria enviado por e-mail.</summary>
internal sealed class CaixaDeSaida
{
    private readonly List<Notificacao> _itens = [];
    private readonly Lock _trava = new();

    /// <summary>Idempotente pela origem: o mesmo evento entregue duas vezes gera uma notificação só.</summary>
    public void Adicionar(Notificacao notificacao)
    {
        lock (_trava)
        {
            if (_itens.All(n => n.EventoDeOrigem != notificacao.EventoDeOrigem))
            {
                _itens.Add(notificacao);
            }
        }
    }

    public IReadOnlyList<Notificacao> Para(string email)
    {
        lock (_trava)
        {
            return _itens.Where(n => n.Para == email).ToList();
        }
    }
}

/// <summary>
/// Reage a fatos do módulo de inscrições. Não chama nenhum outro módulo e não é chamado por ninguém:
/// por isso é o primeiro candidato a virar serviço separado (ADR 0003).
/// </summary>
internal sealed class AvisosDeInscricao(CaixaDeSaida caixa) : IAssinante<InscricaoConfirmada>, IAssinante<InscricaoCancelada>
{
    public Task TratarAsync(InscricaoConfirmada e, CancellationToken ct)
    {
        caixa.Adicionar(new Notificacao(
            Guid.CreateVersion7(), e.Id, e.EmailDoParticipante,
            $"Inscrição confirmada: {e.TituloDoEvento}",
            $"Olá, {e.NomeDoParticipante}. Sua inscrição {e.InscricaoId} está confirmada.",
            e.OcorridoEm));
        return Task.CompletedTask;
    }

    public Task TratarAsync(InscricaoCancelada e, CancellationToken ct)
    {
        caixa.Adicionar(new Notificacao(
            Guid.CreateVersion7(), e.Id, e.EmailDoParticipante,
            $"Inscrição cancelada: {e.TituloDoEvento}",
            $"Sua inscrição {e.InscricaoId} foi cancelada e a vaga foi liberada.",
            e.OcorridoEm));
        return Task.CompletedTask;
    }
}
