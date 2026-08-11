# 1Z Systems

Plataforma modular de gerenciamento pessoal. Módulos: **1Z Finance** (gestão financeira) e
**1Z Carteira** (carteira de investimentos).

Especificação completa no vault Obsidian: `C:\Users\Usuario\Documents\Obsidian\1Z Systems`.

## Estrutura do repositório

```
1Z System/
├── 1zfinance.frontend/   ← React · TypeScript · Vite · Tailwind CSS
├── 1zfinance.backend/    ← C# · ASP.NET Core · EF Core · PostgreSQL
│   └── src/{BuildingBlocks,Modules,Host}
└── infrastructure/       ← Keycloak (identidade): realm, tema e banco do realm
```

O backend tem o seu próprio `docker-compose.yml`, que sobe só o Postgres da aplicação. A
infraestrutura de identidade fica separada em `infrastructure/`: um guarda dado de negócio, o
outro guarda credencial, e derrubar o banco de desenvolvimento não pode apagar os usuários.

Backend: **monólito modular** (fronteira entre `Core`, `Finance` e `Carteira`) com **Onion
Architecture** dentro de cada módulo — `Domain` → `Application` → `Infra.Data` →
`Infra.CrossCutting.Ioc`, e uma camada `Api` única no host. O Carteira tem um projeto a mais,
`Infra.Cotacoes`, por ser o único módulo com integração externa. Detalhes em
[1zfinance.backend/README.md](1zfinance.backend/README.md).

## Stack (D-002, D-005, D-006)

| Camada | Tecnologia |
|---|---|
| Frontend | React 19 · TypeScript · Vite · Tailwind CSS · TanStack Query · React Hook Form · Zod |
| Backend | C# · ASP.NET Core (LTS) · EF Core |
| Banco | PostgreSQL — schemas por módulo (`core.*`, `finance.*`, `carteira.*`) |
| Identidade | Keycloak — realm próprio, OIDC, tema do 1Z Systems |
| Infra | Docker · Docker Compose · GitHub Actions |

## Convenções

- **Idioma:** tudo em português — código, banco e API (**D-006**). Endpoints `/transacoes`, payloads `descricao`/`dataVencimento`/`valorPrevisto`.
- **API:** `/api/v1/<modulo>/<recurso>`. Sucesso envelopado em `data`; erro em `ProblemDetails`,
  com `type` em slug estável (`validation_error`, `resource_not_found`, …) — é por ele que o
  cliente decide entre erro de campo, sessão derrubada e aviso genérico.
- **Valores monetários:** `decimal` / `DECIMAL(18,2)`. Ponto flutuante proibido (**D-014**).
- **Módulos:** um módulo nunca acessa dados de outro; comunicação por contrato e eventos.

## Como rodar

São quatro processos, nesta ordem. O banco precisa estar de pé antes da API, que aplica as
migrations pendentes na subida; o Keycloak precisa estar de pé antes de qualquer login.

```bash
# 1. Identidade — http://localhost:8080 (leva ~30 s na primeira vez: importa o realm)
cd infrastructure
docker compose up -d

# 2. Banco da aplicação
cd ../1zfinance.backend
docker compose up -d postgres

# 3. API — http://localhost:5000
dotnet run --project src/Host/OneZ.Api

# 4. Frontend — http://localhost:5173
cd ../1zfinance.frontend
npm install
npm run dev
```

Abra <http://localhost:5173>. Você é levado à tela de entrada do Keycloak (com o tema do 1Z
Systems) — clique em **Criar conta**. No primeiro acesso a aplicação provisiona a conta sozinha,
ativa os módulos disponíveis, semeia as categorias padrão do 1Z Finance e cria uma carteira vazia
no 1Z Carteira.

### Cotações (1Z Carteira, opcional)

O preço atual dos ativos vem do [brapi.dev](https://brapi.dev), que **atende requisição anônima**
com limites menores — o token melhora o limite, não liga a funcionalidade. Se a fonte recusar ou
estiver fora do ar, a carteira continua calculando custo, quantidade, preço médio e proventos, que
são dados próprios; só o preço atual e o que depende dele (patrimônio, rentabilidade, % da
carteira) vêm vazios, e a tela avisa quantos ativos estão nessa condição.

O token **nunca vai para `appsettings.json`**, que é versionado. Em desenvolvimento ele vive no
cofre de user-secrets do .NET, fora do repositório:

```bash
cd 1zfinance.backend/src/Host/OneZ.Api
dotnet user-secrets set "Cotacoes:Brapi:Token" "seu-token"
```

Em produção, onde user-secrets não é carregado, o mesmo valor entra por variável de ambiente:

```bash
export Cotacoes__Brapi__Token="seu-token"   # PowerShell: $env:Cotacoes__Brapi__Token = "seu-token"
```

Na subida a API registra no log se a fonte está autenticada — sem imprimir o valor —, então dá
para conferir se o segredo carregou sem precisar chamar nenhum endpoint.

`Cotacoes:Brapi:TamanhoDoLote` vale **1** por padrão: é o teto do plano gratuito, e pedir dois
ativos numa requisição devolve `QUOTES_PER_REQUEST_EXCEEDED` — o que deixaria a carteira inteira
sem preço. Com plano pago, subir esse número corta as chamadas na mesma proporção.

Cobre ações, FIIs e ETFs. Criptomoedas, renda fixa e Tesouro Direto ainda não têm provedor —
aceitam lançamento e cálculo de custo, mas ficam sem preço atual.

## Autenticação

Quem autentica é o **Keycloak**, em container próprio. O frontend faz Authorization Code + PKCE
direto contra o realm — sem BFF, sem a API intermediando a troca de token — e a API apenas valida
o JWT pelo JWKS do realm.

O `sub` do token **é** o identificador do usuário na plataforma: não há tabela de vínculo, e
`core.usuario` guarda apenas essa chave como âncora de FK. Permissões `<modulo>.<entidade>.<acao>`
viraram *client roles* — um client por módulo.

Detalhes, incluindo como habilitar verificação em duas etapas e o que muda em produção:
[infrastructure/README.md](infrastructure/README.md).

`GET http://localhost:5000/saude` responde conectividade e migrations pendentes por módulo, e
`http://localhost:5000/scalar/v1` abre a referência interativa da API em desenvolvimento.

**Sem backend**, `VITE_USAR_MOCK=true` no `.env.local` faz o frontend responder com dados
simulados (`src/core/api/mock/`) — serve para trabalhar em tela sem subir Postgres, nunca como
fonte de verdade.
