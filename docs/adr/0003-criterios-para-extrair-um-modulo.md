# ADR 0003: critérios para extrair um módulo como serviço

## Contexto

Extrair cedo demais traz o custo de microsserviços sem o benefício. Extrair tarde demais acontece quando o acoplamento já impede. Precisamos de critérios objetivos e de um sinal que avise quando um módulo está pronto.

## Decisão

Um módulo só é candidato quando cumpre os critérios técnicos, todos conferidos em teste (`ExtracaoTests`):

1. Nenhum outro módulo depende dele de forma síncrona (acoplamento aferente zero).
2. Ele não chama outros módulos de forma síncrona: só consome eventos de integração.
3. É dono exclusivo dos próprios dados.

Mesmo cumprindo os critérios técnicos, a extração só vale se houver um motivo de negócio ou de operação:

- escala muito diferente do resto (por exemplo, picos de envio de e-mail);
- ritmo de deploy diferente, com time próprio;
- requisito de isolamento: falha, segurança ou tecnologia diferente.

Passos da extração:

1. Trocar o barramento em processo por outbox e broker para os eventos que o módulo consome.
2. Dar ao módulo armazenamento próprio fora do banco compartilhado.
3. Subir o módulo como processo separado, consumindo do broker, e remover o registro dele do host.

## Situação atual

O relatório gerado no CI mostra:

| Módulo | Quem depende dele | Chamadas síncronas | Candidato |
|---|---|---|---|
| Catálogo | Inscrições | nenhuma | não, inscrições depende dele |
| Inscrições | nenhum por chamada | Catálogo | não, chama o catálogo |
| Notificações | ninguém | nenhuma | sim |

Notificações cumpre os critérios técnicos. Falta motivo de negócio, então continua dentro do monólito.

## Consequências

- A decisão de extrair deixa de ser opinião e passa a ter evidência no CI.
- O teste de inscrições documenta que, para extraí-lo, a reserva de vaga teria de mudar: virar evento ou reserva com compensação.
