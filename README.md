# modular-monolith-guard

Monólito modular em .NET 10 com fronteiras entre módulos conferidas por testes de arquitetura no CI e critérios objetivos para extrair um módulo.

Projeto de estudo pessoal, com dados sintéticos.

## Problema

Monólito modular é o meio-termo sensato entre a bola de lama e os microsserviços prematuros, mas só funciona se as fronteiras forem respeitadas. Sem verificação, basta um atalho num dia de pressa para um módulo ler os dados de outro, e a extração planejada para depois fica impossível. A pergunta "quando extrair este módulo?" também costuma ser respondida por opinião, não por evidência.

## Arquitetura

O domínio é um sistema fictício de eventos com três módulos.

```mermaid
flowchart LR
    host["Eventos.Host<br/>raiz de composição"]
    subgraph cat["Módulo Catálogo"]
        catI["Eventos.Catalogo<br/>internal"]
        catC["Catalogo.Contratos<br/>IConsultaDeCatalogo, IReservaDeVagas"]
    end
    subgraph ins["Módulo Inscrições"]
        insI["Eventos.Inscricoes<br/>internal"]
        insC["Inscricoes.Contratos<br/>InscricaoConfirmada, InscricaoCancelada"]
    end
    subgraph not["Módulo Notificações"]
        notI["Eventos.Notificacoes<br/>internal"]
    end
    comp["Eventos.Compartilhado<br/>IEventoDeIntegracao, IBarramento"]
    host --> catI & insI & notI
    catI -->|"implementa"| catC
    insI -->|"chamada síncrona"| catC
    insI -->|"publica"| insC
    notI -->|"assina eventos"| insC
    catC & insC --> comp
```

Regras, todas conferidas em teste:

- Cada módulo expõe só a classe `Modulo<Nome>` e um projeto de contratos. O resto é `internal`.
- Um módulo usa apenas contratos de outros módulos e o compartilhado, nunca a implementação.
- Contratos não dependem de ASP.NET, banco ou injeção de dependência.
- Sem ciclos entre módulos. Só o host conhece as implementações.

## Como rodar

Só precisa do SDK do .NET 10. Os dados ficam em memória.

```bash
dotnet run --project src/Eventos.Host
```

```bash
curl -i -X POST localhost:5110/catalogo/eventos -H "Content-Type: application/json" -d '{"titulo":"Oficina de arquitetura","data":"2026-05-10","vagas":2}'
curl -i -X POST localhost:5110/inscricoes -H "Content-Type: application/json" -d '{"eventoId":"{id}","nome":"Pessoa Exemplo","email":"pessoa@example.com"}'
curl "localhost:5110/notificacoes?para=pessoa@example.com"
```

## Decisões

- [ADR 0001: monólito modular com contratos explícitos](docs/adr/0001-monolito-modular.md). Porque dá fronteiras claras sem o custo operacional de vários serviços.
- [ADR 0002: chamada síncrona por contrato, reação por evento](docs/adr/0002-comunicacao-entre-modulos.md). Porque só o que precisa de resposta imediata deve acoplar os módulos no tempo.
- [ADR 0003: critérios para extrair um módulo](docs/adr/0003-criterios-para-extrair-um-modulo.md). Porque a decisão de extrair precisa de evidência técnica e de um motivo de negócio.
- [ADR 0004: testes de arquitetura no CI](docs/adr/0004-testes-de-arquitetura-no-ci.md). Porque regra que não quebra o build é esquecida.
- Barramento em processo no host. Porque basta para um processo só e pode virar outbox e broker sem mudar quem publica.

## Testes

```bash
dotnet test
```

| Projeto | O que cobre |
|---|---|
| `Eventos.Arquitetura.Tests` | As regras de fronteira, os critérios de extração e o relatório de acoplamento, mais um teste que prova que a regra detecta uma violação real |
| `Eventos.Modulos.Tests` | Cada módulo sozinho: reservas simultâneas sem estourar vagas, inscrição com o catálogo como dublê, idempotência das notificações |
| `Eventos.Api.Tests` | Os três módulos juntos no host real, com `WebApplicationFactory` |

O CI roda tudo e imprime o relatório de acoplamento:

```text
Eventos.Catalogo       aferente=1 sincronas=-                  candidato=não
Eventos.Inscricoes     aferente=1 sincronas=Eventos.Catalogo   candidato=não
Eventos.Notificacoes   aferente=0 sincronas=-                  candidato=sim
```

Os testes usam xUnit v3 no Microsoft Testing Platform e NetArchTest, sem rede. O CI também faz varredura de segredos com gitleaks.

## Limitações e próximos passos

- Dados em memória. O próximo passo é um esquema por módulo no mesmo PostgreSQL, com uma regra de teste que impeça consulta entre esquemas.
- Barramento em processo perde eventos se o processo cair. A outbox entra junto com a primeira extração.
- O critério de negócio para extrair não é verificável em teste; fica registrado na ADR.
- A lista de módulos vigiados é mantida à mão em `Modulos.cs`.
- Sem autenticação.

## Licença

[MIT](LICENSE).
