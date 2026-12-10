using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Eventos.Api.Tests;

/// <summary>Os três módulos juntos no host real: catálogo, inscrições e notificações conversando por contrato e por evento.</summary>
public sealed class FluxoTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _http;

    public FluxoTests(WebApplicationFactory<Program> app) => _http = app.CreateClient();

    private async Task<Guid> CriarEventoAsync(int vagas)
    {
        var resposta = await _http.PostAsJsonAsync("/catalogo/eventos", new { titulo = "Oficina de arquitetura", data = "2026-05-10", vagas });
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<string?> CodigoAsync(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    [Fact]
    public async Task Inscricao_consome_vaga_e_gera_notificacao()
    {
        var evento = await CriarEventoAsync(vagas: 3);
        var email = $"p{Guid.NewGuid():N}@example.com";

        var inscricao = await _http.PostAsJsonAsync("/inscricoes", new { eventoId = evento, nome = "Pessoa Um", email });

        Assert.Equal(HttpStatusCode.Created, inscricao.StatusCode);
        var catalogo = await _http.GetFromJsonAsync<JsonElement>($"/catalogo/eventos/{evento}");
        Assert.Equal(2, catalogo.GetProperty("vagasLivres").GetInt32());
        var avisos = await _http.GetFromJsonAsync<JsonElement>($"/notificacoes?para={email}");
        Assert.Contains("confirmada", avisos[0].GetProperty("assunto").GetString());
    }

    [Fact]
    public async Task Evento_lotado_responde_409_com_codigo()
    {
        var evento = await CriarEventoAsync(vagas: 1);
        await _http.PostAsJsonAsync("/inscricoes", new { eventoId = evento, nome = "Pessoa Um", email = "um@example.com" });

        var segunda = await _http.PostAsJsonAsync("/inscricoes", new { eventoId = evento, nome = "Pessoa Dois", email = "dois@example.com" });

        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
        Assert.Equal("inscricoes.esgotado", await CodigoAsync(segunda));
    }

    [Fact]
    public async Task Cancelar_devolve_a_vaga_e_avisa()
    {
        var evento = await CriarEventoAsync(vagas: 1);
        var email = $"p{Guid.NewGuid():N}@example.com";
        var criada = await _http.PostAsJsonAsync("/inscricoes", new { eventoId = evento, nome = "Pessoa Um", email });

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync(criada.Headers.Location)).StatusCode);

        var catalogo = await _http.GetFromJsonAsync<JsonElement>($"/catalogo/eventos/{evento}");
        Assert.Equal(1, catalogo.GetProperty("vagasLivres").GetInt32());
        Assert.Equal(2, (await _http.GetFromJsonAsync<JsonElement>($"/notificacoes?para={email}")).GetArrayLength());
    }

    [Fact]
    public async Task Evento_inexistente_e_404_e_dados_invalidos_sao_400()
    {
        var inexistente = await _http.PostAsJsonAsync("/inscricoes", new { eventoId = Guid.NewGuid(), nome = "Pessoa", email = "p@example.com" });
        var invalido = await _http.PostAsJsonAsync("/catalogo/eventos", new { titulo = "", data = "2026-05-10", vagas = 10 });

        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        Assert.Equal("catalogo.titulo_invalido", await CodigoAsync(invalido));
    }
}
