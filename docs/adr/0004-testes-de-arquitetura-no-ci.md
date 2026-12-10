# ADR 0004: fronteiras conferidas por testes de arquitetura

## Contexto

Regra de fronteira escrita só em documento é esquecida. O compilador ajuda com `internal`, mas não impede, por exemplo, um contrato que passe a depender de ASP.NET ou um ciclo entre módulos.

## Decisão

Um projeto de testes (`Eventos.Arquitetura.Tests`) roda junto com os outros no CI e falha o build quando:

- um módulo usa qualquer tipo, mesmo interno, da implementação de outro módulo (NetArchTest, tipo a tipo);
- um módulo referencia algo além de contratos e do compartilhado;
- um contrato depende de outro módulo ou de framework web, de banco ou de injeção de dependência;
- um tipo de contrato não é interface nem selado;
- a implementação expõe outro tipo público além da sua porta de entrada;
- um módulo abre `InternalsVisibleTo` para algo que não seja o próprio projeto de testes;
- as dependências entre módulos formam ciclo;
- algum projeto além do host conhece a implementação de um módulo.

A lista de módulos fica num só lugar (`Modulos.cs`). Um teste prova que a regra de chamada síncrona detecta uma violação real.

## Consequências

- Violação aparece no pull request, com o nome do tipo culpado.
- Módulo novo precisa entrar na lista para ser vigiado. É um ponto de esquecimento aceito.
