using Eventos.Catalogo.Contratos;
using Eventos.Compartilhado;

namespace Eventos.Catalogo;

internal sealed class Evento
{
    public required Guid Id { get; init; }

    public required string Titulo { get; init; }

    public required DateOnly Data { get; init; }

    public required int Vagas { get; init; }

    public int Reservadas { get; set; }

    public EventoResumo Resumo() => new(Id, Titulo, Data, Vagas, Vagas - Reservadas);
}

/// <summary>Dados do catálogo. Só este módulo enxerga esta classe.</summary>
internal sealed class RepositorioDeEventos
{
    private readonly Dictionary<Guid, Evento> _eventos = [];
    private readonly Lock _trava = new();

    public void Adicionar(Evento evento)
    {
        lock (_trava)
        {
            _eventos.Add(evento.Id, evento);
        }
    }

    public EventoResumo? Obter(Guid id)
    {
        lock (_trava)
        {
            return _eventos.TryGetValue(id, out var e) ? e.Resumo() : null;
        }
    }

    public bool Alterar(Guid id, Func<Evento, bool> alteracao)
    {
        lock (_trava)
        {
            return _eventos.TryGetValue(id, out var e) && alteracao(e);
        }
    }
}

internal sealed class ServicoDeCatalogo(RepositorioDeEventos repositorio) : IConsultaDeCatalogo, IReservaDeVagas
{
    public EventoResumo Criar(string titulo, DateOnly data, int vagas)
    {
        if (string.IsNullOrWhiteSpace(titulo) || titulo.Length > 120)
        {
            throw new RegraVioladaException("catalogo.titulo_invalido", "Título obrigatório, com até 120 caracteres.", 400);
        }

        if (vagas is < 1 or > 10_000)
        {
            throw new RegraVioladaException("catalogo.vagas_invalidas", "Vagas de 1 a 10.000.", 400);
        }

        var evento = new Evento { Id = Guid.CreateVersion7(), Titulo = titulo.Trim(), Data = data, Vagas = vagas };
        repositorio.Adicionar(evento);
        return evento.Resumo();
    }

    public Task<EventoResumo?> ObterAsync(Guid eventoId, CancellationToken ct) => Task.FromResult(repositorio.Obter(eventoId));

    public Task<bool> TentarReservarAsync(Guid eventoId, CancellationToken ct) =>
        Task.FromResult(repositorio.Alterar(eventoId, e =>
        {
            if (e.Reservadas >= e.Vagas)
            {
                return false;
            }

            e.Reservadas++;
            return true;
        }));

    public Task LiberarAsync(Guid eventoId, CancellationToken ct)
    {
        repositorio.Alterar(eventoId, e =>
        {
            e.Reservadas = Math.Max(0, e.Reservadas - 1);
            return true;
        });
        return Task.CompletedTask;
    }
}
