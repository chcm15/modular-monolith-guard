namespace Eventos.Catalogo.Contratos;

public sealed record EventoResumo(Guid Id, string Titulo, DateOnly Data, int Vagas, int VagasLivres);

/// <summary>Leitura do catálogo que outros módulos podem fazer, de forma síncrona.</summary>
public interface IConsultaDeCatalogo
{
    Task<EventoResumo?> ObterAsync(Guid eventoId, CancellationToken ct);
}

/// <summary>Controle de vagas. O catálogo é o dono do número de vagas; ninguém mais altera esse dado.</summary>
public interface IReservaDeVagas
{
    Task<bool> TentarReservarAsync(Guid eventoId, CancellationToken ct);

    Task LiberarAsync(Guid eventoId, CancellationToken ct);
}
