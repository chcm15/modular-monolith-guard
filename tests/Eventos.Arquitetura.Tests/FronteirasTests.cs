using System.Runtime.CompilerServices;
using NetArchTest.Rules;

namespace Eventos.Arquitetura.Tests;

/// <summary>
/// Regras de fronteira conferidas a cada build. Quebrar uma delas falha o CI com o nome do tipo culpado,
/// em vez de virar acoplamento silencioso que só aparece no dia de extrair o módulo.
/// </summary>
public sealed class FronteirasTests
{
    public static TheoryData<string> Implementacoes => new(Modulos.Implementacoes);

    public static TheoryData<string> Contratos => new(Modulos.Contratos);

    [Theory]
    [MemberData(nameof(Implementacoes))]
    public void Modulo_nao_usa_nenhum_tipo_da_implementacao_de_outro_modulo(string modulo)
    {
        var proibidos = Modulos.Implementacoes.Where(m => m != modulo).SelectMany(Modulos.Tipos);

        var resultado = Types.InAssembly(Modulos.Carregar(modulo)).ShouldNot().HaveDependencyOnAny(Modulos.NomesCompletos(proibidos)).GetResult();

        Assert.True(resultado.IsSuccessful, Culpados(resultado));
    }

    [Theory]
    [MemberData(nameof(Implementacoes))]
    public void Modulo_so_referencia_contratos_e_o_compartilhado(string modulo)
    {
        var permitidos = Modulos.Contratos.Append(Modulos.Compartilhado);

        Assert.All(Modulos.ReferenciasInternas(modulo), r => Assert.Contains(r, permitidos));
    }

    [Theory]
    [MemberData(nameof(Contratos))]
    public void Contratos_dependem_so_do_compartilhado_e_nao_de_framework_web(string contratos)
    {
        Assert.All(Modulos.ReferenciasInternas(contratos), r => Assert.Equal(Modulos.Compartilhado, r));

        var resultado = Types.InAssembly(Modulos.Carregar(contratos))
            .ShouldNot().HaveDependencyOnAny("Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Microsoft.Extensions.DependencyInjection")
            .GetResult();
        Assert.True(resultado.IsSuccessful, Culpados(resultado));
    }

    [Fact]
    public void Compartilhado_nao_depende_de_nenhum_modulo() =>
        Assert.Empty(Modulos.ReferenciasInternas(Modulos.Compartilhado));

    [Theory]
    [MemberData(nameof(Contratos))]
    public void Tipos_de_contrato_sao_interfaces_ou_tipos_selados(string contratos) =>
        Assert.All(Modulos.Tipos(contratos).Where(t => t.IsPublic), t => Assert.True(t.IsInterface || t.IsSealed, $"{t.FullName} precisa ser interface ou sealed."));

    [Theory]
    [MemberData(nameof(Implementacoes))]
    public void Unico_tipo_publico_do_modulo_e_a_sua_porta_de_entrada(string modulo)
    {
        var publicos = Modulos.Tipos(modulo).Where(t => t.IsPublic).Select(t => t.Name);

        var esperado = "Modulo" + modulo.Split('.')[^1];
        Assert.Equal([esperado], publicos);
    }

    [Theory]
    [MemberData(nameof(Implementacoes))]
    public void Nenhum_modulo_abre_seus_internals_para_outro_modulo(string modulo)
    {
        var amigos = Modulos.Carregar(modulo).GetCustomAttributes(typeof(InternalsVisibleToAttribute), false)
            .Cast<InternalsVisibleToAttribute>().Select(a => a.AssemblyName);

        Assert.All(amigos, a => Assert.EndsWith(".Tests", a));
    }

    [Fact]
    public void Dependencias_entre_modulos_nao_formam_ciclo()
    {
        var grafo = Modulos.Implementacoes.ToDictionary(
            m => m,
            m => Modulos.ReferenciasInternas(m).Select(Modulos.Dono).Where(d => d != m && Modulos.Implementacoes.Contains(d)).Distinct().ToList());

        var visitando = new HashSet<string>();
        var concluidos = new HashSet<string>();

        void Visitar(string m, List<string> caminho)
        {
            Assert.False(visitando.Contains(m), "Ciclo: " + string.Join(" -> ", caminho.Append(m)));
            if (!concluidos.Add(m))
            {
                return;
            }

            visitando.Add(m);
            foreach (var d in grafo[m])
            {
                Visitar(d, [.. caminho, m]);
            }

            visitando.Remove(m);
        }

        foreach (var m in grafo.Keys)
        {
            Visitar(m, []);
        }
    }

    [Fact]
    public void So_o_host_conhece_a_implementacao_dos_modulos()
    {
        foreach (var assembly in Modulos.Todos.Where(a => a != Modulos.Host))
        {
            Assert.DoesNotContain(Modulos.ReferenciasInternas(assembly), r => Modulos.Implementacoes.Contains(r) && r != assembly);
        }

        Assert.All(Modulos.Implementacoes, m => Assert.Contains(m, Modulos.ReferenciasInternas(Modulos.Host)));
    }

    internal static string Culpados(NetArchTest.Rules.TestResult resultado) =>
        "Tipos que quebram a regra: " + string.Join(", ", resultado.FailingTypeNames ?? []);
}
