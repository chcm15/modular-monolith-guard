namespace Eventos.Compartilhado;

/// <summary>Fato que um módulo publica para outros. É o único jeito assíncrono de um módulo falar com outro.</summary>
public interface IEventoDeIntegracao
{
    Guid Id { get; }

    DateTimeOffset OcorridoEm { get; }
}

public interface IAssinante<in TEvento>
    where TEvento : IEventoDeIntegracao
{
    Task TratarAsync(TEvento evento, CancellationToken ct);
}

public interface IBarramento
{
    Task PublicarAsync<TEvento>(TEvento evento, CancellationToken ct)
        where TEvento : IEventoDeIntegracao;
}

/// <summary>Erro de regra de negócio que a API traduz para HTTP. Fica aqui para os módulos não dependerem de ASP.NET nos contratos.</summary>
public sealed class RegraVioladaException(string codigo, string mensagem, int status = 422) : Exception(mensagem)
{
    public string Codigo { get; } = codigo;

    public int Status { get; } = status;
}
