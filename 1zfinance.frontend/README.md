# 1Z Systems — Frontend

React · TypeScript · Vite · Tailwind CSS · TanStack Query · React Hook Form · Zod

Especificação: `C:\Users\Usuario\Documents\Obsidian\1Z Systems`.

## Rodando

```bash
npm install
npm run dev          # http://localhost:5173
```

Precisa do **Keycloak de pé** (`docker compose up -d` em `infrastructure/`) e da API em
`http://localhost:5000`. Abrir o app como anônimo redireciona para a tela de entrada do Keycloak,
que serve o tema do 1Z Systems — é por lá que se cria conta e se recupera senha.

`VITE_USAR_MOCK=true` troca a origem dos **dados** por um adaptador do Axios com base em memória,
útil para trabalhar em tela sem subir o Postgres. Ele não substitui o provedor de identidade: o
login continua sendo o do Keycloak.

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
│   ├── auth/       integração keycloak-js, contexto de sessão, rota protegida
│   ├── layout/     layout principal, barra lateral, cabeçalho
│   ├── modules/    contrato de módulo, registro, menu dinâmico
│   ├── notifications/
│   ├── permissions/
│   └── theme/      claro, escuro ou o padrão do sistema
├── modules/
│   ├── finance/    1Z Finance — api, components, hooks, pages, routes, schemas, types, utils
│   └── carteira/   1Z Carteira — mesma estrutura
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

Menu, rotas e widgets do dashboard geral passam a existir sozinhos.

Foi assim que o **1Z Carteira** entrou, com **uma** ressalva ao "nenhum arquivo do núcleo muda"
(princípio arquitetural nº 7): `CodigoModulo`, em `core/modules/tipos.ts`, é uma união fechada e
precisou receber `'carteira'`. É de propósito que ela seja fechada — o código do módulo tem de ser
a mesma string do `CoreModulo.Codigo` no backend, e é por ele que o menu dinâmico casa os dois
lados. Uma linha num tipo é um preço menor que perder essa verificação.

Módulos também **não importam uns dos outros**: por isso o Carteira tem o seu próprio
`ValorDaCarteira` em vez de reusar o `ValorMonetario` do Finance — e o que cada um colore é
diferente, receita × despesa lá, lucro × prejuízo aqui.

Estar no registro não significa estar visível: `GuardaModulo` verifica
`CoreUsuarioModulo.Ativo` antes de renderizar qualquer rota do módulo.

## Tema claro e escuro

Três opções: **claro**, **escuro** e **sistema** — esta última é o padrão de quem
nunca escolheu, e acompanha o sistema operacional em tempo real. Trocar pelo
ícone no cabeçalho (cicla entre as três) ou em **Configurações → Aparência**. A
escolha vive no `localStorage` (`1z:tema`), não na conta: é preferência deste
navegador.

Nenhum componente sabe qual tema está ativo. A interface é pintada com **tokens
semânticos** declarados em `src/assets/estilos/globais.css` — `bg-superficie`,
`text-texto-suave`, `border-borda`, `text-receita` —, e é o valor de cada token
que troca no bloco `.dark`. Por isso a regra de ouro do arquivo vale literalmente:

> nenhum componente deve usar cor literal

`bg-white` ou `text-slate-500` num componente novo funcionaria no claro e
quebraria no escuro. O mesmo vale dentro de SVG: use `className="stroke-borda"`,
nunca `stroke="#e2e8f0"`.

Os poucos casos em que o tom precisa mudar de escala (etiquetas coloridas,
avisos) usam o variante `dark:`, definido por classe em `@custom-variant` — não
por `prefers-color-scheme`, senão o modo fixo não teria como vencer o sistema.

Quem aplica a classe `.dark` na **primeira pintura** é o script inline do
`index.html`; sem ele, quem usa o escuro veria um lampejo branco a cada
carregamento. Ele lê a mesma chave que o `ProvedorTema` — se uma mudar, a outra
muda junto.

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
- **Autenticação:** não é deste app. Login, cadastro e recuperação de senha são
  telas do Keycloak — não existe rota `/login` aqui. O que `core/auth` faz é
  inicializar o `keycloak-js`, ler o usuário das claims do token e redirecionar
  quem chega anônimo numa rota protegida.
- **Token:** fluxo Authorization Code + PKCE puro. Os tokens ficam na **memória do
  JavaScript**, não em cookie `HttpOnly` — trade-off assumido do modelo de SPA do
  Keycloak, mitigado por token curto (15 min) e rotação de refresh, ambos
  configurados no realm. A renovação acontece no interceptor de **requisição**
  (`updateToken` antes de mandar), não em reação a um 401.

## O que ainda não existe

Fora do MVP por decisão (**D-016**): cartões e faturas, IA, integração bancária.

Previsto e ainda não implementado: parcelamentos, orçamentos, metas, calendário
financeiro, relatórios completos, importação OFX/CSV, notificações persistidas
(o sino do cabeçalho ainda não consome `/core/notificacoes`).
