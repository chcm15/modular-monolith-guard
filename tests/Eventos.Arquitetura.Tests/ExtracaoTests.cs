using NetArchTest.Rules;

namespace Eventos.Arquitetura.Tests;

/// <summary>
/// Critérios objetivos da ADR 0003 para extrair um módulo como serviço separado, conferidos em teste.
/// O relatório sai na saída do teste a cada execução do CI.
/// </summary>
public sealed class ExtracaoTests
{
    /// <summary>Módulos que dependem do alvo (acoplamento aferente).</summary>
    private static IEnumerable<string> QuemDepende(string alvo) =>
        Modulos.Implementacoes.Where(m => m != alvo && Modulos.ReferenciasInternas(m).Select(Modulos.Dono).Contains(alvo));

    /// <summary>Módulos com quem o alvo fala de forma síncrona, por interface ou DTO de contrato.</summary>
    private static IEnumerable<string> ChamadasSincronas(string alvo) =>
        Modulos.Contratos.Where(c => Modulos.Dono(c) != alvo).Where(c =>
            !Types.InAssembly(Modulos.Carregar(alvo)).ShouldNot().HaveDependencyOnAny(Modulos.NomesCompletos(Modulos.TiposSincronos(c))).GetResult().IsSuccessful)
        .Select(Modulos.Dono);

    [Fact]
    public void Notificacoes_cumpre_os_criterios_de_extracao()
    {
        const string alvo = "Eventos.Notificacoes";

        Assert.Empty(QuemDepende(alvo));          // ninguém chama o módulo
        Assert.Empty(ChamadasSincronas(alvo));    // ele só consome eventos
        Assert.DoesNotContain(Modulos.ReferenciasInternas(alvo), r => r == "Eventos.Catalogo.Contratos");
    }

    [Fact]
    public void Inscricoes_ainda_nao_cumpre_porque_chama_o_catalogo_de_forma_sincrona()
    {
        Assert.Equal(["Eventos.Catalogo"], ChamadasSincronas("Eventos.Inscricoes"));
    }

    [Fact]
    public void Relatorio_de_acoplamento()
    {
        var linhas = Modulos.Implementacoes.Select(m =>
        {
            var aferente = QuemDepende(m).ToList();
            var sincronas = ChamadasSincronas(m).ToList();
            var candidato = aferente.Count == 0 && sincronas.Count == 0;
            return $"{m,-22} aferente={aferente.Count} sincronas={string.Join('+', sincronas.DefaultIfEmpty("-")),-18} candidato={(candidato ? "sim" : "não")}";
        }).ToList();

        TestContext.Current.TestOutputHelper?.WriteLine(string.Join(Environment.NewLine, linhas.Prepend("Relatório de acoplamento:")));
        Assert.Equal(Modulos.Implementacoes.Length, linhas.Count);
    }

    [Fact]
    public void A_regra_de_chamada_sincrona_pega_uma_violacao_de_verdade()
    {
        // Prova de que a regra morde: um tipo deste assembly que usa a consulta do catálogo é apontado.
        var resultado = Types.InAssembly(typeof(ExtracaoTests).Assembly)
            .That().HaveNameEndingWith(nameof(UsaCatalogoDeFormaSincrona))
            .ShouldNot().HaveDependencyOnAny(Modulos.NomesCompletos(Modulos.TiposSincronos("Eventos.Catalogo.Contratos")))
            .GetResult();

        Assert.False(resultado.IsSuccessful);
        Assert.Contains(resultado.FailingTypeNames, n => n.EndsWith(nameof(UsaCatalogoDeFormaSincrona), StringComparison.Ordinal));
    }

    internal sealed class UsaCatalogoDeFormaSincrona(Catalogo.Contratos.IConsultaDeCatalogo catalogo)
    {
        public Task<Catalogo.Contratos.EventoResumo?> Obter(Guid id) => catalogo.ObterAsync(id, CancellationToken.None);
    }
}
