# ADR 0001: monólito modular com contratos explícitos

## Contexto

O sistema de eventos fictício tem três áreas: catálogo, inscrições e notificações. Começar com microsserviços traria rede, deploy e consistência distribuída antes de saber onde ficam as fronteiras certas. Um monólito sem regras, por outro lado, vira uma bola de lama em poucos meses.

## Decisão

Um único processo, com cada módulo em dois projetos:

- `Eventos.<Modulo>`: a implementação. Tudo é `internal`, menos a classe estática `Modulo<Nome>`, que registra serviços e rotas.
- `Eventos.<Modulo>.Contratos`: o que outros módulos podem usar. Só interfaces e tipos selados, sem dependência de framework.

Um módulo só referencia contratos de outros módulos e o `Eventos.Compartilhado`. O `Eventos.Host` é a raiz de composição e o único projeto que conhece as implementações. Cada módulo é dono dos próprios dados; nenhum lê o armazenamento de outro.

## Consequências

- O compilador já barra parte das violações, porque os tipos são internos.
- O resto é barrado pelos testes de arquitetura (ADR 0004).
- Há mais projetos e um pouco de cerimônia para expor algo novo. Esse atrito é proposital: expor vira decisão consciente.
