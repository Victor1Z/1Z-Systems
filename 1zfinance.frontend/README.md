# 1Z Systems — Frontend

React · TypeScript · Vite · Tailwind CSS · TanStack Query · React Hook Form · Zod

Especificação: `C:\Users\Usuario\Documents\Obsidian\1Z Systems`.

## Rodando

```bash
npm install
npm run dev          # http://localhost:5173
```

O backend ainda não existe. Com `VITE_USAR_MOCK=true` (padrão em
`.env.development`) um adaptador do Axios responde no lugar da rede, com base em
memória. **Entre com qualquer e-mail e senha.** A sessão simulada não sobrevive a
um recarregamento — sem cookie de refresh de verdade, o app volta para o login,
que é o comportamento correto.

| Script | O que faz |
|---|---|
| `npm run dev` | Servidor de desenvolvimento |
| `npm run build` | Checagem de tipos + build de produção |
| `npm run typecheck` | Só a checagem de tipos |
| `npm run lint` | ESLint |
| `npm test` | Vitest (uma vez) |
| `npm run test:watch` | Vitest em modo observação |

## Estrutura

```
src/
├── app/            configuração, provedores e roteador
├── core/           núcleo compartilhado da plataforma
│   ├── api/        cliente HTTP, erros, cache, mock
│   ├── auth/       sessão, telas de login/cadastro, rota protegida
│   ├── layout/     layout principal, barra lateral, cabeçalho
│   ├── modules/    contrato de módulo, registro, menu dinâmico
│   ├── notifications/
│   └── permissions/
├── modules/
│   └── finance/    1Z Finance — api, components, hooks, pages, routes, schemas, types, utils
├── shared/         componentes, hooks, formatação e validação genéricos
└── assets/         estilos e recursos estáticos
```

## Como a modularidade funciona aqui

Um módulo publica **um único objeto** (`DefinicaoModulo`) com rotas, itens de
menu, widgets e permissões. O núcleo nunca importa nada de dentro de
`modules/<x>/` além desse objeto.

Para adicionar o **1Z Tasks**, por exemplo:

1. criar `src/modules/tasks/index.ts` exportando um `DefinicaoModulo`;
2. acrescentar esse objeto à lista em `src/core/modules/registro.ts`.

Menu, rotas e widgets do dashboard geral passam a existir sozinhos. Nenhum
arquivo do núcleo muda — princípio arquitetural nº 7.

Estar no registro não significa estar visível: `GuardaModulo` verifica
`CoreUsuarioModulo.Ativo` antes de renderizar qualquer rota do módulo.

## Decisões que o código respeita

| Decisão | Como aparece no frontend |
|---|---|
| **D-005** Tailwind sem biblioteca de componentes | Todo componente em `shared/components/` é construído no projeto, inclusive ícones |
| **D-006** Tudo em português | Tipos, campos, endpoints e nomes de arquivo em português |
| **D-014** Nunca ponto flutuante para dinheiro | Valores trafegam e são editados como **string**; nenhum cálculo financeiro acontece no cliente |
| **D-018** `SaldoAtual` sempre calculado | O saldo vem de `GET /contas/{id}/saldo`; a tela nunca soma transações |
| **D-019** Máquina de estados dos 6 status | `podeLiquidar` / `podeEstornar` / `podeCancelar` decidem quais ações a linha oferece |
| **D-011 / D-017** Transferência não é receita nem despesa | Sem sinal e sem cor de receita/despesa em `ValorMonetario` |
| **D-004** Sem pagamento parcial | Liquidação é sempre do valor total |
| **L-10** Escopo em série recorrente | `PUT`/`DELETE` de recorrência sempre enviam o escopo: `somenteEsta`, `estaEProximas` ou `todaSerie` |

Saldo **realizado** e **projetado** aparecem sempre como dois números separados:
lançamento previsto não altera o saldo atual.

## Fronteiras

- **Validação:** Zod aqui é ergonomia de formulário. A validação que vale é a do
  backend; erros de campo vindos de `ProblemDetails` são aplicados no formulário
  por `aplicarErrosNoFormulario`.
- **Autorização:** `RotaProtegida` e `usePermissoes` são conveniência de
  navegação. Quem autoriza é a API, que valida o dono de cada registro
  (proteção contra IDOR, risco R-07).
- **Token:** o access token vive **só em memória**; o refresh token é cookie
  `HttpOnly` que o JavaScript não enxerga.

## O que ainda não existe

Fora do MVP por decisão (**D-016**): cartões e faturas, IA, integração bancária.

Previsto e ainda não implementado: parcelamentos, orçamentos, metas, calendário
financeiro, relatórios completos, importação OFX/CSV, notificações persistidas
(o sino do cabeçalho ainda não consome `/core/notificacoes`).
