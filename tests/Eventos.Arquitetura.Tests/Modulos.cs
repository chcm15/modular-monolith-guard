using System.Reflection;
using Eventos.Compartilhado;

namespace Eventos.Arquitetura.Tests;

/// <summary>Mapa dos assemblies do monólito, carregados pelo nome. Um módulo novo entra aqui e passa a ser vigiado.</summary>
internal static class Modulos
{
    public const string Compartilhado = "Eventos.Compartilhado";
    public const string Host = "Eventos.Host";

    public static readonly string[] Implementacoes = ["Eventos.Catalogo", "Eventos.Inscricoes", "Eventos.Notificacoes"];

    public static readonly string[] Contratos = ["Eventos.Catalogo.Contratos", "Eventos.Inscricoes.Contratos"];

    public static IEnumerable<string> Todos => Implementacoes.Concat(Contratos).Append(Compartilhado).Append(Host);

    public static Assembly Carregar(string nome) => Assembly.Load(nome);

    /// <summary>Nome do módulo dono de um assembly: "Eventos.Catalogo.Contratos" pertence a "Eventos.Catalogo".</summary>
    public static string Dono(string assembly) => assembly.EndsWith(".Contratos", StringComparison.Ordinal) ? assembly[..^".Contratos".Length] : assembly;

    public static IEnumerable<string> ReferenciasInternas(string assembly) =>
        Carregar(assembly).GetReferencedAssemblies().Select(a => a.Name!).Where(n => Todos.Contains(n));

    /// <summary>Todos os tipos de um assembly, inclusive internos, sem os gerados pelo compilador.</summary>
    public static IEnumerable<Type> Tipos(string assembly) =>
        Carregar(assembly).GetTypes().Where(t => !t.Name.Contains('<') && !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false));

    public static string[] NomesCompletos(IEnumerable<Type> tipos) => tipos.Select(t => t.FullName!).ToArray();

    /// <summary>Tipos de contrato que são chamadas síncronas (interfaces, DTOs), isto é, tudo que não é evento de integração.</summary>
    public static IEnumerable<Type> TiposSincronos(string contratos) =>
        Tipos(contratos).Where(t => !typeof(IEventoDeIntegracao).IsAssignableFrom(t));
}
