# Instruções para agentes de IA — 1Z Systems

> Este arquivo é a **fonte única de instruções** para qualquer IA que trabalhe neste
> repositório (OpenCode, Claude Code, Codex, Cursor, Gemini CLI, Copilot etc.).
> Leia antes de executar qualquer comando e siga as regras abaixo em toda tarefa.

## 1. Regra obrigatória: atualizar o grafo após qualquer alteração

O projeto mantém um **grafo de conhecimento** local em `graphify-out/`, gerado pelo
[graphify](https://github.com/Graphify-Labs/graphify). O grafo cobre o frontend
(`1zfinance.frontend`) e o backend (`1zfinance.backend`) e conecta arquivos, símbolos,
dependências e chamadas entre as duas camadas.

**Sempre que você criar, editar, mover, renomear ou excluir qualquer arquivo do projeto,
execute ao final da alteração, a partir da raiz do repositório:**

```bash
graphify update .
```

- A atualização é **AST-only**: não usa LLM, não consome créditos e não envia código
  para fora da máquina.
- Rode **antes de encerrar a tarefa** e antes de pedir revisão ou commit.
- Vale para qualquer alteração, inclusive pequena (texto, comentário, configuração,
  `.md`, CSS, migration).
- Se a alteração for estrutural (novo módulo, nova camada, mudança de arquitetura),
  rode também `graphify cluster-only .` para regenerar `GRAPH_REPORT.md` e `graph.html`.
- No Windows, se `graphify` não estiver no PATH:
  `& "$env:APPDATA\Python\Python313\Scripts\graphify.exe" update .`
- Se `graphify-out/graph.json` ainda não existir (máquina nova), gere o grafo do zero:

```bash
graphify extract . --code-only
graphify cluster-only .
```

### `graphify-out/` é local — nunca versionar

- `graphify-out/` está no `.gitignore` e **não vai para o git**. É artefato desta máquina.
- Nunca remova a pasta, nunca a adicione ao git e nunca faça commit dos arquivos dela.
- Arquivos “sujos” em `graphify-out/` são esperados após `graphify update`; isso não é
  motivo para pular a atualização do grafo.
- Este `AGENTS.md` **é versionado** e deve ser mantido atualizado.

## 2. Consultar o grafo antes de explorar o código

Quando `graphify-out/graph.json` existir:

- Antes do primeiro `grep`, busca ou leitura de arquivo-fonte para responder uma
  pergunta sobre o código, rode:

```bash
graphify query "<pergunta>"
```

- Para entender a relação entre dois pontos: `graphify path "A" "B"`.
- Para um conceito isolado: `graphify explain "conceito"`.
- Leia `graphify-out/GRAPH_REPORT.md` apenas para visão arquitetural ampla.
- Leia arquivos crus somente para as linhas que o grafo ou uma leitura anterior já
  localizou.
- Ao delegar exploração a um subagente, inclua esta regra no prompt dele.

## 3. Visão geral do projeto

Plataforma modular de gerenciamento pessoal; o primeiro módulo é o **1Z Finance**.

| Parte | Stack | Onde |
|---|---|---|
| Frontend | React 19 · TypeScript · Vite · Tailwind CSS · TanStack Query · React Hook Form · Zod | `1zfinance.frontend/` |
| Backend | C# · ASP.NET Core (.NET 10) · EF Core · PostgreSQL | `1zfinance.backend/` |
| Banco | PostgreSQL 17 (schemas `core.*` e `finance.*`) | `1zfinance.backend/docker-compose.yml` |

Arquitetura do backend: monólito modular (`Core` e `Finance` não se enxergam) com Onion
Architecture dentro de cada módulo — `Domain` → `Application` → `Infra.Data` →
`Infra.CrossCutting.Ioc`, e uma camada `Api` única no host.

> **Regra de ouro:** a Api não referencia `Infra.Data`. Quem liga interface e
> implementação é o projeto `.Ioc`. Um módulo nunca acessa dados de outro.

## 4. Convenções inegociáveis

- **Idioma:** tudo em português — código, banco, API e mensagens. Endpoints
  `/api/v1/<modulo>/<recurso>`; sucesso envelopado em `data`; erro em `ProblemDetails`.
- **Dinheiro:** `decimal` / `DECIMAL(18,2)`; no frontend, valor monetário trafega como
  **string** (`"1500.00"`). Ponto flutuante é proibido (D-014).
- **Saldo:** sempre calculado no backend (D-018); a tela nunca soma transações.
- **Saldo realizado × projetado:** são números diferentes e nunca devem ser
  confundidos na interface.
- **Transferência:** não é receita nem despesa (D-011); é um par de linhas (D-017).
- **Exclusão:** lógica (D-015) — marca `Excluido`, não apaga a linha.
- **Status da transação:** máquina de estados fechada com 6 valores (D-019).
- **Validação:** Zod no frontend é ergonomia; a validação que vale é a do backend.

## 5. Comandos do dia a dia

### Frontend

```bash
cd 1zfinance.frontend
npm install
npm run dev          # http://localhost:5173
npm run typecheck    # checagem de tipos
npm run lint         # ESLint
npm test             # Vitest
npm run build        # build de produção
```

Sem backend disponível, mantenha `VITE_USAR_MOCK=true` no `.env.development`: um
adaptador do Axios responde com dados simulados e a sessão não sobrevive a reload.

### Backend

```bash
cd 1zfinance.backend
dotnet build
docker compose up -d postgres
dotnet tool restore

# A ordem importa: o Finance tem FK para core.usuario.
dotnet dotnet-ef database update --context CoreDbContext    --project src/Modules/Core/OneZ.Core.Infra.Data
dotnet dotnet-ef database update --context FinanceDbContext --project src/Modules/Finance/OneZ.Finance.Infra.Data

dotnet run --project src/Host/OneZ.Api
```

`GET /saude` confirma conectividade e migrations pendentes por módulo. Em
desenvolvimento, a UI do OpenAPI fica em `/scalar/v1`.

## 6. Qualidade antes de concluir

- Frontend: rode `npm run typecheck`, `npm run lint` e `npm test` quando tocar em
  `1zfinance.frontend/`.
- Backend: rode `dotnet build` quando tocar em `1zfinance.backend/`.
- Não introduza dependência nova sem necessidade; o projeto constrói os componentes
  (inclusive ícones e gráficos) internamente (D-005).
- Ao final de **qualquer** alteração, não esqueça: `graphify update .`

## 7. Instalação do graphify (referência)

Requisito: Python 3.11.5–3.14. O pacote oficial no PyPI é `graphifyy` (dois “y”); o
comando é `graphify`.

```bash
python -m pip install --user graphifyy
graphify install --platform opencode
```

A instalação é **global no OpenCode** (não no repositório) e grava:

- `~/.config/opencode/skills/graphify/` — skill do graphify para o OpenCode;
- `~/.config/opencode/plugins/graphify.js` — lembrete do grafo antes do primeiro comando.

Esses arquivos são da máquina, não do projeto. O que é versionado neste repositório é
apenas este `AGENTS.md` (e o `CLAUDE.md`, que aponta para ele). O grafo de cada projeto
continua em `graphify-out/`, também local e ignorado pelo git.

O grafo é gerado com:

```bash
graphify extract . --code-only     # AST local, sem LLM
graphify cluster-only .            # relatório + graph.html
graphify update .                  # atualização incremental após mudanças
```
