using Eventos.Compartilhado;

namespace Eventos.Inscricoes.Contratos;

public sealed record InscricaoConfirmada(
    Guid Id, DateTimeOffset OcorridoEm, Guid InscricaoId, Guid EventoId, string TituloDoEvento, string NomeDoParticipante, string EmailDoParticipante)
    : IEventoDeIntegracao;

public sealed record InscricaoCancelada(
    Guid Id, DateTimeOffset OcorridoEm, Guid InscricaoId, Guid EventoId, string TituloDoEvento, string EmailDoParticipante)
    : IEventoDeIntegracao;
