# 1Z Systems

Plataforma modular de gerenciamento pessoal. Primeiro módulo: **1Z Finance**.

Especificação completa no vault Obsidian: `C:\Users\Usuario\Documents\Obsidian\1Z Systems`.

## Estrutura do repositório

```
1Z System/
├── 1zfinance.frontend/   ← React · TypeScript · Vite · Tailwind CSS
├── 1zfinance.backend/    ← C# · ASP.NET Core · EF Core · PostgreSQL
│   └── src/{BuildingBlocks,Modules,Host}
├── infrastructure/       ← Docker (ainda não criado)
└── docker-compose.yml    (o do backend sobe só o Postgres de dev)
```

Backend: **monólito modular** (fronteira entre `Core` e `Finance`) com **Onion Architecture**
dentro de cada módulo — `Domain` → `Application` → `Infra.Data` → `Infra.CrossCutting.Ioc`, e
uma camada `Api` única no host. Detalhes em [1zfinance.backend/README.md](1zfinance.backend/README.md).

## Stack (D-002, D-005, D-006)

| Camada | Tecnologia |
|---|---|
| Frontend | React 19 · TypeScript · Vite · Tailwind CSS · TanStack Query · React Hook Form · Zod |
| Backend | C# · ASP.NET Core (LTS) · EF Core |
| Banco | PostgreSQL — schemas por módulo (`core.*`, `finance.*`) |
| Infra | Docker · Docker Compose · GitHub Actions |

## Convenções

- **Idioma:** tudo em português — código, banco e API (**D-006**). Endpoints `/transacoes`, payloads `descricao`/`dataVencimento`/`valorPrevisto`.
- **API:** `/api/v1/<modulo>/<recurso>`. Sucesso envelopado em `data`; erro em `ProblemDetails`.
- **Valores monetários:** `decimal` / `DECIMAL(18,2)`. Ponto flutuante proibido (**D-014**).
- **Módulos:** um módulo nunca acessa dados de outro; comunicação por contrato e eventos.

## Como rodar

```bash
cd frontend
npm install
npm run dev
```

Sem backend disponível, mantenha `VITE_USAR_MOCK=true` no `.env.local` — o frontend responde com dados simulados.
