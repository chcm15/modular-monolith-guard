using Eventos.Catalogo;
using Eventos.Compartilhado;

namespace Eventos.Modulos.Tests;

public sealed class CatalogoTests
{
    private readonly ServicoDeCatalogo _catalogo = new(new RepositorioDeEventos());

    [Fact]
    public async Task Reservas_simultaneas_nunca_passam_do_limite_de_vagas()
    {
        var evento = _catalogo.Criar("Oficina de testes", new DateOnly(2026, 3, 20), 10);

        var resultados = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => Task.Run(() => _catalogo.TentarReservarAsync(evento.Id, default))));

        Assert.Equal(10, resultados.Count(r => r));
        Assert.Equal(0, (await _catalogo.ObterAsync(evento.Id, default))!.VagasLivres);
    }

    [Fact]
    public async Task Liberar_devolve_a_vaga_sem_passar_do_total()
    {
        var evento = _catalogo.Criar("Palestra", new DateOnly(2026, 3, 21), 1);
        await _catalogo.TentarReservarAsync(evento.Id, default);

        await _catalogo.LiberarAsync(evento.Id, default);
        await _catalogo.LiberarAsync(evento.Id, default);

        Assert.Equal(1, (await _catalogo.ObterAsync(evento.Id, default))!.VagasLivres);
    }

    [Theory]
    [InlineData("", 10)]
    [InlineData("Evento", 0)]
    [InlineData("Evento", 10_001)]
    public void Dados_invalidos_sao_recusados(string titulo, int vagas) =>
        Assert.Throws<RegraVioladaException>(() => _catalogo.Criar(titulo, new DateOnly(2026, 3, 22), vagas));

    [Fact]
    public async Task Reservar_evento_inexistente_falha_sem_excecao() =>
        Assert.False(await _catalogo.TentarReservarAsync(Guid.NewGuid(), default));
}
