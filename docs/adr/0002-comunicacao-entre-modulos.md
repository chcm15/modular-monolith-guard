# ADR 0002: chamada síncrona por contrato, reação por evento

## Contexto

Inscrever alguém exige saber, na hora, se ainda há vaga. Avisar o participante por e-mail não precisa acontecer na mesma operação.

## Decisão

- Quando a resposta é necessária para continuar, o módulo chama uma interface do contrato do outro. Exemplo: inscrições chama `IReservaDeVagas` do catálogo.
- Quando é só reação a um fato, o módulo publica um evento de integração (`IEventoDeIntegracao`) e quem tiver interesse assina. Exemplo: notificações assina `InscricaoConfirmada`.
- Hoje o barramento entrega no mesmo processo, logo após a operação. Falha de um assinante é registrada e não desfaz a operação de quem publicou.

## Consequências

- Dependência síncrona é acoplamento forte e aparece no relatório de acoplamento.
- Assinantes precisam ser idempotentes, porque ao trocar o barramento por um broker a entrega passa a ser pelo menos uma vez. A caixa de saída de notificações já descarta evento repetido.
- No barramento em processo, se o processo cair entre gravar e publicar, o evento se perde. Ao extrair um módulo, o barramento vira outbox e broker.
