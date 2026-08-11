# 1Z Systems — Backend

Monólito modular em .NET 10 / EF Core 10 / PostgreSQL, conforme [[02 - Stack Tecnológica]] e
[[01 - Arquitetura Modular]] do vault.

**Estado atual: API funcional ponta a ponta com o frontend.** Autenticação (JWT + refresh
revogável sobre `core.sessao`), os endpoints do núcleo e todo o 1Z Finance — contas, categorias,
transações com a máquina de estados do D-019, transferências, recorrências com o motor de datas,
o dashboard e a importação de extratos OFX. O frontend roda com `VITE_USAR_MOCK=false` contra
esta API.

**1Z Carteira** (schema `carteira.*`) entrou como segundo módulo de negócio: multi-carteira,
ativos e movimentações de compra, venda e provento, preço médio pelo método do custo médio,
alocação ideal por classe de ativo e cotação de ações/FIIs/ETFs pelo brapi. Cripto, renda fixa e
Tesouro Direto ainda não têm provedor de preço; eventos societários (desdobramento, grupamento) e
a curva de patrimônio marcada a mercado ficaram fora desta entrega.

Fora do escopo por dependência ainda aberta: envio de e-mail (recuperação de senha registra e não
envia), cartões e faturas (Etapa 3, D-016), antecipação de parcelas (L-03/L-04) e o job diário de
status — cujas transições estão implementadas na entidade e são aplicadas na criação e na geração
de ocorrências, mas não por um agendador.

## Arquitetura

**Onion Architecture aplicada dentro de cada módulo, com Api única no host.** São dois eixos
sobrepostos, e vale não confundi-los:

- **Monólito modular** (D-001) é o eixo *vertical*: `Core`, `Finance` e `Carteira` não se
  enxergam.
- **Onion** é o eixo *horizontal* dentro de cada módulo: a dependência sempre aponta para
  dentro, em direção ao `Domain`.

```
                 Api  (Host)
                  │
     ┌────────────┴────────────┐
     ▼                         ▼
Application  ◄──────────  Infra.CrossCutting.Ioc
     │                         │
     ▼                         ▼
  Domain  ◄──────────────  Infra.Data
```

| Camada | Contém | Pode referenciar |
|---|---|---|
| `OneZ.<Modulo>.Domain` | entidades, enums, regras, contratos de repositório | SharedKernel |
| `OneZ.<Modulo>.Application` | casos de uso, contratos de entrada/saída | Domain |
| `OneZ.<Modulo>.Infra.Data` | `DbContext`, mappings, migrations, repositórios | Domain, Infra.CrossCutting |
| `OneZ.<Modulo>.Infra.CrossCutting.Ioc` | registro no contêiner de DI | Application **e** Infra.Data |
| `OneZ.Api` (host) | Controllers, Models, pipeline HTTP | Application, Ioc, SharedKernel |

> **A regra que dá sentido ao projeto `.Ioc`:** a Api **não referencia nenhum `Infra.Data`** —
> nenhum Controller consegue escrever o nome de um `DbContext`. O `.Ioc` é o único projeto onde
> interface e implementação se encontram.
>
> Hoje isso é convenção, não garantia: o `ProjectReference` do `.Ioc` para o `.Infra.Data` é
> transitivo, então o compilador ainda aceitaria a violação. Um teste de arquitetura
> (NetArchTest) fecharia a porta — está nos próximos passos.

`GET /saude` é o exemplo de ponta a ponta dessa regra: o host precisa saber se os schemas estão
migrados, mas não pode tocar num `DbContext`. Cada módulo implementa `IDiagnosticoDoModulo`
(SharedKernel) no seu `Infra.Data`, registra no `.Ioc`, e o `SaudeController` injeta
`IEnumerable<IDiagnosticoDoModulo>` — módulo novo aparece na resposta sem alterar o controller.

## Estrutura

```
1zfinance.backend/
├── 1ZSystems.slnx
├── docker-compose.yml            PostgreSQL de desenvolvimento
├── Directory.Build.props         net10.0, nullable, implicit usings
├── Directory.Packages.props      versões centralizadas dos pacotes
└── src/
    ├── BuildingBlocks/
    │   ├── OneZ.SharedKernel/        EntidadeBase, IPertenceAoUsuario, IExclusaoLogica,
    │   │                             IUsuarioAtual, IRelogio, ExcecaoDeDominio,
    │   │                             IDiagnosticoDoModulo
    │   └── OneZ.Infra.CrossCutting/  convenção snake_case, enum→varchar+CHECK
    ├── Modules/
    │   ├── Core/                     schema core.*
    │   │   ├── OneZ.Core.Domain/                    Entidades, Enums, Repositorios
    │   │   ├── OneZ.Core.Application/               CasosDeUso, Contratos, Abstracoes
    │   │   ├── OneZ.Core.Infra.Data/                Persistencia, Repositorios, Diagnostico
    │   │   └── OneZ.Core.Infra.CrossCutting.Ioc/    RegistroDoModuloCore
    │   ├── Finance/                  schema finance.* — mesmas quatro camadas
    │   └── Carteira/                 schema carteira.* — as quatro camadas + uma quinta:
    │       └── OneZ.Carteira.Infra.Cotacoes/        IProvedorDeCotacao sobre HTTP (brapi)
    └── Host/
        └── OneZ.Api/
            ├── Program.cs            só composição: pipeline + registro dos módulos
            ├── Autenticacao/         UsuarioAtualDaRequisicao
            ├── Controllers/          SaudeController
            └── Models/               agrupado por área de negócio
                ├── Comum/            Envelope<T>
                ├── Diagnostico/
                ├── Usuarios/ Autenticacao/ Notificacoes/ Arquivos/        ← Core
                ├── Contas/ Categorias/ Transacoes/ Cartoes/ Faturas/
                │   Orcamentos/ Recorrencias/ Metas/                       ← Finance
                └── Carteiras/                                             ← Carteira
```

As pastas de área em `Models/` estão vazias (com `.gitkeep`) — são o lugar reservado dos
request/response de cada recurso, preenchidas conforme os endpoints entram. O mesmo vale para
`CasosDeUso/`, `Contratos/` e `Abstracoes/` em cada `Application`, e `Repositorios/` no `Domain`
e no `Infra.Data`.

### Por que a Api é única, e não uma por módulo

O que um módulo publica é **serviço** (`Application`) e **registro** (`Ioc`) — não transporte
HTTP. Uma só camada de entrada evita duplicar pipeline, versionamento e tratamento de erro em
cada módulo, e o roteamento `/api/v1/<modulo>/<recurso>` já mantém a separação visível na URL.

O custo é real e vale registrar: o host passa a conhecer todos os módulos, e a fronteira entre
eles, nessa camada, é sustentada pela pasta e pela convenção de nomes — não pelo compilador.
Extrair um módulo para serviço próprio depois exige mover os seus Controllers e Models junto.

> **Desvio consciente da nota de arquitetura:** o vault põe o núcleo em
> `BuildingBlocks/OneZ.Authentication`, `OneZ.Notifications` e `OneZ.Files`. As entidades do
> núcleo (`usuario`, `notificacao`, `arquivo`, `auditoria`) compartilham um único schema e um
> único `DbContext`; espalhá-las por três projetos quebraria a migration em três históricos sobre
> a mesma tabela de usuário. Ficaram em `Modules/Core`, com a mesma fronteira pública.

## Entidades

### `core.*` — 8 tabelas

| Tabela | Papel |
|---|---|
| `usuario` | Âncora do dono dos dados. Só `id` (= `sub` do Keycloak) e `data_criacao` |
| `preferencia_usuario` | Chave/valor de configuração, aberto por módulo |
| `modulo` · `usuario_modulo` | Sistema de ativação de módulos (princípio nº 10) |
| `notificacao` | Notificação interna alimentada por eventos dos módulos |
| `arquivo` | Serviço de arquivos compartilhado (anexos vivem aqui) |
| `log_auditoria` | Histórico genérico: valor anterior/posterior em `jsonb`, IP, dispositivo |
| `feriado` | Calendário nacional exigido por **D-007** |

Cinco tabelas saíram na troca do provedor de identidade: `sessao` (sessão é do realm agora) e
`permissao` · `papel` · `papel_permissao` · `usuario_papel` (viraram client roles). `usuario`
perdeu nome, e-mail, hash de senha, status, fuso e idioma — tudo isso é do Keycloak, e duplicar
criaria duas versões da verdade.

### `finance.*` — 14 tabelas

`conta` · `categoria` · `cartao` · `fatura` · `recorrencia` · `recorrencia_excecao` ·
`parcelamento` · `transacao` · `transacao_anexo` · `orcamento` · `meta_financeira` ·
`importacao_de_extrato` · `item_de_importacao` · `regra_de_importacao`

Sem `transferencia`: é um par de linhas em `transacao` (**D-017**). Sem `saldo_atual`: sempre
calculado (**D-018**). Sem `moeda`: não há multimoeda no MVP (**D-020**).

### `carteira.*` — 4 tabelas

`carteira` · `ativo` · `movimentacao` · `alocacao_ideal`

Entidade de topo é a **carteira**, não o usuário: o módulo é multi-carteira, e `ativo` e
`movimentacao` referenciam `carteira_id`. Isso dá um nível a mais de isolamento do que o resto da
plataforma — `usuário → carteira → ativo/movimentação` — e é por essa cadeia que o filtro global
do `CarteiraDbContext` navega, em vez de duplicar `usuario_id` em quatro tabelas.

Sem `posicao` e sem `preco_medio`: **tudo é derivado das movimentações** pela
`CalculadoraDePosicao`, mesmo princípio de D-018. Sem `cotacao`: preço atual vem de fonte externa
e é cacheado em memória, não persistido — persistir cotação criaria uma segunda verdade com
validade própria para administrar.

Duas exceções conscientes ao `DECIMAL(18,2)`: `movimentacao.quantidade` é `(18,8)`, porque cripto
se compra em fração e duas casas zerariam a posição, e `movimentacao.preco_unitario` é `(18,6)`,
para que quantidade × preço não derive do valor da nota de corretagem. Nenhum dos dois é valor
monetário no sentido de D-014 — o dinheiro (custo, saldo, provento) continua em duas casas.

## Decisões de implementação

### Enums viram `varchar` + `CHECK`, com o valor em PascalCase

O checklist recomenda `varchar` + `CHECK` em vez de `ENUM` nativo (adicionar valor novo vira
migration trivial). Adotado — e o valor gravado é o **nome do enum C#**: `'Despesa'`,
`'Prevista'`, `'TransferenciaSaida'`.

O checklist sugeria `snake_case` minúsculo (`transferencia_saida`), mas os exemplos de payload de
[[02 - Stack Tecnológica]] e os tipos já escritos em
`1zfinance.frontend/src/modules/finance/types/index.ts` usam PascalCase. Gravar a mesma string em
banco, C# e JSON elimina uma camada de tradução — e uma camada de tradução é onde os três
vocabulários se desalinham com o tempo.

A expressão do `CHECK` é **derivada do enum C#** (`EnumComoTexto.ExpressaoCheck<T>`), então
acrescentar um valor no enum sem gerar migration faz o modelo divergir do banco de forma
detectável, em vez de silenciosa.

### `snake_case` por convenção, nome de tabela explícito

Colunas, PKs, FKs e índices são convertidos em `NomenclaturaSnakeCase`. Nome de tabela é
declarado à mão em cada configuração (`ToTable("transacao", "finance")`) para o schema ficar
visível no arquivo da entidade.

### Um `DbContext` por módulo, com FK real entre schemas

`CoreDbContext` e `FinanceDbContext` têm históricos de migration separados
(`core.__historico_migracoes`, `finance.__historico_migracoes`), o que permite extrair um módulo
para banco próprio depois.

O checklist pede FK de verdade para `core.usuario`. Para ter as duas coisas, o Finance mapeia
sombras de `core.usuario` e `core.arquivo` (`Persistencia/Referencias/ReferenciasDoNucleo.cs`)
com `ExcludeFromMigrations()`: o banco ganha a FK, a migration do Finance não cria as tabelas do
núcleo, e o **domínio** do Finance continua sem referência ao assembly do Core — só um `Guid`.

**Consequência: as migrations do Core rodam antes das do Finance.**

### Isolamento por usuário no modelo, não na query

Filtro global (`HasQueryFilter`) em toda entidade com `usuario_id`, mais o filtro de exclusão
lógica em `transacao`. É a resposta ao risco R-07 (IDOR): buscar por id de outro usuário devolve
"não encontrado" mesmo que o `Where` seja esquecido. Com `IUsuarioAtual.Id` nulo (job, migration,
seed) o filtro fica inerte.

`usuario`, `modulo` e `feriado` ficam de fora — o login precisa buscar por e-mail antes de haver
usuário autenticado, e os outros dois são dados globais.

### Chave primária gerada em C#, não por `gen_random_uuid()`

O checklist propõe `DEFAULT gen_random_uuid()`. A implementação usa `Guid.CreateVersion7()` no
construtor da entidade: UUIDv7 é ordenado por tempo, o que dá localidade de índice muito melhor
que o v4 aleatório numa tabela que vai crescer por data. O efeito prático aparece exatamente em
`finance.transacao`, a maior tabela do sistema.

Se um `INSERT` manual sem id for necessário depois, basta adicionar o `DEFAULT` na coluna.

### `CHECK` além dos pedidos no checklist

Os do checklist estão todos lá (`num_nonnulls(conta_id, cartao_id) = 1` em `transacao` e
`parcelamento`, dias de cartão entre 1 e 31, `uq_orcamento_categoria_mes`). Foram acrescentados:

| Constraint | Por quê |
|---|---|
| `ck_transacao_liquidacao_coerente` | Status `Paga`/`Recebida` exige `data_liquidacao` **e** `valor_efetivo`; status ativo não liquidado não pode ter nenhum dos dois. Sem isso o saldo somaria "paga sem valor". `Cancelada` fica fora das duas exigências — D-019 permite cancelar transação já liquidada, e o registro conserva o que de fato aconteceu |
| `ck_transacao_par_de_transferencia` | `transferencia_id` preenchido ⇔ tipo é uma das duas pontas (D-017) |
| `ck_transacao_transferencia_sem_categoria` | Transferência categorizada apareceria como gasto no relatório (D-011) |
| `ck_transacao_parcela_coerente` | `numero_parcela`/`total_parcelas` andam juntos e coerentes |
| `ck_recorrencia_encerramento_coerente` | `SemTermino` sem data/quantidade; `AteData` com data; `PorQuantidade` com quantidade > 0 |
| `ck_fatura_mes_referencia_dia_um`, `ck_orcamento_mes_referencia_dia_um` | `mes_referencia` é sempre dia 1 — sem isso o índice único do mês não protege nada |
| `ck_categoria_cor_hex` | Cor no formato `#RRGGBB`, que é como o frontend a consome |

### Índices

Todos os do checklist, mais: `ix_transacao_categoria_competencia` (relatório por categoria),
`ix_transacao_parcelamento`, `ix_recorrencia_geracao_pendente` (`ativa, proxima_execucao` — a
varredura do job de geração), `ix_feriado_data`, `ux_sessao_refresh_token`.

`ux_recorrencia_ocorrencia` é único e **filtrado** em `(recorrencia_id, data_competencia) WHERE
recorrencia_id IS NOT NULL`. É ele — e não o contador da recorrência — que garante a idempotência
do job de geração (D-003): rodar duas vezes, ou duas instâncias em paralelo, não duplica nada.

## Divergências resolvidas entre o vault e o frontend

Onde a documentação e o código do frontend discordavam, o critério foi: **o que já está escrito e
tipado no frontend vence**, porque mudar o backend agora é mais barato que mudar as telas.

| Ponto | Vault | Frontend | Adotado |
|---|---|---|---|
| `Parcelamento.Status` | `ativo · quitado · cancelado` | `EmAndamento · Concluido · Cancelado` | Frontend |
| `Transacao.CategoriaId` | `NOT NULL` | nullable | **Nullable** — transferência não tem categoria, e um `NOT NULL` impediria o par de D-017 de existir |
| `Transacao.FormaPagamento` | `NOT NULL` | nullable | Nullable — ocorrência prevista de recorrência nasce sem forma de pagamento definida |
| `Recorrencia.CategoriaId` / `ProximaExecucao` | `NOT NULL` | nullable | Nullable — `proxima_execucao` fica nula quando a série encerra |
| `Categoria.Cor` | opcional | `string` não-nulo | Nullable no banco, com `CHECK` de formato |

Nenhuma delas altera decisão registrada (D-001 a D-021). Vale confirmar a segunda linha: se a
intenção era mesmo exigir categoria em receita/despesa, isso vira validação de aplicação com
mensagem amigável, não `CHECK` — o import de OFX precisa aceitar transação sem categoria até a
etapa de confirmação.

## Acréscimos ao modelo documentado

| Tabela | Por que existe |
|---|---|
| `core.sessao` | [[02 - Stack Tecnológica]] exige "sessões revogáveis", e um JWT não é revogável antes de expirar. Guarda o **hash** do refresh token |
| `core.usuario_papel` | O vault define `Permissao`, `Papel` e `PapelPermissao`, mas não como atribuir um papel a alguém — sem esta tabela o modelo não fecha |
| `core.feriado` | Exigido por **D-007**. Fica em `core` (e não em `finance`) porque 1Z Tasks e 1Z Calendar vão precisar do mesmo calendário |
| `core.log_auditoria` | Materializa a regra 4 ("histórico de alterações") e o serviço de auditoria, de forma genérica em vez de uma tabela de histórico por entidade |

## Lacunas que continuam abertas

1. **Origem dos feriados nacionais** — a tabela existe, a fonte de dados não foi decidida
   (manutenção manual, biblioteca ou API externa). Gap aberto pelo próprio D-007.
2. **`Notificacao.Tipo` e categoria compartilhada (L-02)** — sem vocabulário definido. `Tipo`
   ficou texto livre de propósito: o núcleo não conhece o vocabulário de cada módulo.
3. **Escopo de edição de série (L-10)** — `somenteEsta | estaEProximas | todaSerie` é contrato de
   API, entra com os endpoints.
4. **Cartão (L-03, L-04)** — pagamento parcial de fatura, rotativo, limite disponível e estorno de
   compra faturada seguem em aberto. Não bloqueiam: cartão é Etapa 3 (D-016).

> **L-06 fechada em 2026-08-03 (D-022):** `Orcamento.TipoCalculo` = `Realizado | Comprometido`.
> `Comprometido` é o padrão em `Orcamento.Criar` — é o que mostra o estouro antes de acontecer.
> Era a última lacuna que travava o seed de dados.

## Como subir o banco e aplicar as migrations

```bash
cd 1zfinance.backend

docker compose up -d postgres

dotnet tool restore

# A ordem importa: Finance e Carteira têm FK para core.usuario.
dotnet dotnet-ef database update --context CoreDbContext     --project src/Modules/Core/OneZ.Core.Infra.Data
dotnet dotnet-ef database update --context FinanceDbContext  --project src/Modules/Finance/OneZ.Finance.Infra.Data
dotnet dotnet-ef database update --context CarteiraDbContext --project src/Modules/Carteira/OneZ.Carteira.Infra.Data
```

Conexão em tempo de projeto: variável `ONEZ_CONEXAO`, com fallback para
`Host=localhost;Port=5432;Database=onez;Username=onez;Password=onez` (mesma do compose).
Em tempo de execução: `ConnectionStrings:OneZ`.

Gerar o SQL sem aplicar, para revisão:

```bash
dotnet dotnet-ef migrations script --context FinanceDbContext --project src/Modules/Finance/OneZ.Finance.Infra.Data --output finance.sql
```

Conferir o estado depois de subir a API: `GET /saude` devolve conectividade e migrations
pendentes por módulo.

> As migrations já foram aplicadas contra um PostgreSQL 17 real e o DDL confere. Em
> desenvolvimento a própria API aplica o que estiver pendente na subida, então os dois
> `database update` acima só são necessários para inspecionar ou para rodar fora da API.

## Endpoints

Todos sob `/api/v1/<modulo>/<recurso>`, sucesso envelopado em `data`, erro em `ProblemDetails`.
`GET /saude` fica fora do versionamento — é endpoint de operação.

| Núcleo | |
|---|---|
| `GET /core/modulos` · `PUT /core/modulos/{codigo}` | Catálogo e ativação por usuário |
| `GET /core/permissoes` | Códigos `<modulo>.<entidade>.<acao>` que o token concede, nos módulos ativos |

> Cadastro, login, renovação, logout e recuperação de senha **não são mais endpoints desta API**:
> passaram para o Keycloak. `GET /core/usuarios/eu` também saiu — nome e e-mail vêm das claims do
> token, e o banco local parou de duplicá-los.

| Finance | |
|---|---|
| `/finance/contas` (CRUD) · `/finance/contas/{id}/saldo` | Saldo sempre calculado (D-018) |
| `/finance/categorias` (CRUD) | Hierarquia com validação de ciclo |
| `/finance/transacoes` (CRUD paginado) | Filtro por período, tipo, status, conta, categoria e texto |
| `POST /finance/transacoes/{id}/liquidar` · `/estornar` · `/cancelar` · `/reabrir` | Máquina de estados do D-019 |
| `POST /finance/transferencias` | Cria o par de linhas do D-017 |
| `/finance/recorrencias` (CRUD) · `/encerrar` · `/gerar-ocorrencias` | Escopo obrigatório na edição (L-10); geração idempotente |
| `GET /finance/dashboard/resumo` · `fluxo-caixa` · `gastos-por-categoria` | `?mesReferencia=AAAA-MM` |
| `GET /finance/parcelamentos` | Listagem. `POST /{id}/antecipar` responde **501** — L-03/L-04 abertas |
| `POST /finance/importacoes` (multipart) · `GET /{id}` · `POST /{id}/confirmar` · `/descartar` | Importação de extrato OFX |
| `/finance/importacoes/regras` (CRUD) | De-para `MEMO` → categoria. Escrita só nas regras do usuário |

| Carteira | |
|---|---|
| `/carteira/carteiras` (CRUD) · `POST /{id}/selecionar` | Multi-carteira. A seleção é preferência do usuário (`core.preferencia_usuario`), não coluna |
| `GET /carteira/ativos` · `GET /{id}` · `PUT /{id}` | Sem POST nem DELETE: o ativo nasce da primeira movimentação e morre com a última |
| `GET /carteira/ativos/{id}/posicao` | Quantidade, preço médio, custo, proventos e — quando há cotação — saldo, variação e rentabilidade |
| `/carteira/movimentacoes` (CRUD paginado) | Compra e venda. Filtro por período, classe, operação e texto |
| `POST /carteira/movimentacoes/proventos` | Dividendo e JCP: payload próprio, sem quantidade nem preço unitário |
| `GET /carteira/dashboard/resumo` | Consolidado: patrimônio, posições e alocação, numa leitura do histórico e uma consulta de cotações em lote |
| `GET /carteira/dashboard/evolucao` | Curva de **custo investido** (`?desde=&ate=`), não de patrimônio a mercado |
| `GET /carteira/dashboard/alocacao` · `PUT` | Metas por classe de ativo. O `PUT` substitui a alocação inteira |
| `GET /carteira/dashboard/cotacao` | Preço sugerido no formulário. `preco: null` é resposta válida, não erro |

Em todo endpoint do módulo, `carteiraId` é **opcional**: omitido, vale a carteira selecionada do
usuário. É o que permite a mesma rota servir a tela normal e uma consulta dirigida a outra
carteira.

### Cotações — a única integração de saída do backend

A B3 **não publica API de cotação para pessoa física**: o catálogo oficial dela é integralmente
B2B, contratado por gerente de relacionamento, e cobre custódia e liquidação. Daí o
`IProvedorDeCotacao`, com uma implementação por classe de ativo — hoje só o `ProvedorBrapi`,
cobrindo ações, FIIs e ETFs. Cripto e Tesouro Direto entram como implementações irmãs, sem
alterar o roteador nem os casos de uso; é o mesmo desenho do `ILeitorDeExtrato` no Finance.

**Falha de provedor não é falha de requisição.** Sem rede, com a fonte fora do ar ou com o
provedor recusando, a carteira continua respondendo custo, quantidade, preço médio e proventos,
que são dados próprios; só o preço atual vem ausente, e o consolidado informa em
`cotacoesIndisponiveis` quantos ativos estão nessa condição. Por isso o token é configuração
opcional e não derruba a subida, ao contrário de `Keycloak:Authority` — e o brapi ainda atende
requisição anônima, então o token melhora o limite em vez de ligar a funcionalidade.

**O token não fica em `appsettings.json`**, que é versionado: em desenvolvimento vem do cofre de
user-secrets (`dotnet user-secrets set "Cotacoes:Brapi:Token" "..."` na pasta do `OneZ.Api`,
`UserSecretsId` declarado no csproj), e em produção da variável `Cotacoes__Brapi__Token`.
Configuração que não está no arquivo é configuração que ninguém confere lendo o repositório — daí
`PreparacaoDoModuloCarteira` registrar na subida **se** há token, e o tamanho de lote e o cache em
vigor. Nunca o valor.

`TamanhoDoLote` vale **1** por padrão, e não é arbitrário: o plano gratuito do brapi aceita um
único ativo por requisição, e pedir dois devolve `400 QUOTES_PER_REQUEST_EXCEEDED` — com lote
maior, uma carteira de dois papéis ficaria inteiramente sem preço. Efeito colateral bem-vindo:
ticker inexistente devolve `404` e derruba só a si mesmo, não o lote. O custo é uma requisição por
papel, absorvido pelo cache de `SegundosDeCache`.

O cache é global e não por usuário — o preço de PETR4 é o mesmo para todo mundo, e segmentá-lo
multiplicaria as chamadas externas pelo número de pessoas sem nenhum ganho.

### Importação de extratos (OFX)

Os cinco passos obrigatórios de [[05 - Modelo de Dados]] (prévia, mapeamento, duplicidade,
sugestão de categoria, confirmação) viram **dois endpoints e um estado intermediário persistido**:
`POST /importacoes` lê o arquivo e devolve o lote `Pendente`; `POST /{id}/confirmar` aplica os
ajustes do usuário e grava. **Entre um e outro nada existe em `finance.transacao`.**

O lote é persistido em vez de a prévia ser reprocessada porque entre ler e gravar existe uma
revisão humana: sem ele, confirmar exigiria reenviar o arquivo, e a prévia deixaria de ser
conferível.

Três peças, e nenhuma sabe da outra — é o que permite suportar um banco novo mexendo em uma só:

| Peça | Responsabilidade |
|---|---|
| `RoteadorDeLeitoresDeExtrato` + `ILeitorDeExtrato` | bytes → `ExtratoLido`. Roteia pelo `ORG`/`FID` do cabeçalho; suportar outro banco é registrar mais um leitor no `.Ioc` |
| `ClassificadorDeImportacao` | aplica o de-para de `MEMO`. Lógica pura, sem I/O — a peça de maior valor de teste desta funcionalidade |
| `ServicoDeImportacao` | orquestra, deduplica contra o banco e grava |

**`LeitorOfxPadrao` não usa `XmlReader`:** OFX 1.x, que é o que os bancos brasileiros emitem, é
SGML — tags folha não fecham (`<TRNAMT>-22.90` e ponto) e todo parser XML quebra na primeira. A
leitura direta ("texto entre a tag e o próximo `<`") vale igual nas duas versões do formato.

Decisões de negócio embutidas:

| Ponto | Decisão |
|---|---|
| Deduplicação | `ContaId + FITID`, garantida por `ux_transacao_identificador_externo` — índice único **parcial** em `transacao`, não por consulta prévia. Dois envios simultâneos não duplicam |
| Status inicial | Nasce **liquidado**, com as três datas na `DTPOSTED`: extrato só traz o que já aconteceu, e é o que faz o saldo (D-018) fechar com o `LEDGERBAL` do arquivo. A prévia oferece importar como `Pendente` |
| Transferência interna | `"Aplicação RDB"`, `"Pagamento de fatura"` viram o par do D-017. O extrato só mostra uma ponta, então a contrapartida é escolhida na prévia — sem ela a linha **não é importada**, nunca vira despesa por omissão (D-011) |
| Pix recebido | Cai em **Reembolsos**, não em receita: quase sempre é acerto de conta entre pessoas, e somá-lo ao salário inflaria o indicador de renda do dashboard. Um clique na prévia reclassifica |
| Moeda | `CURDEF` diferente de `BRL` é recusado. Sem multimoeda no MVP (D-020), converter exigiria taxa de câmbio na data |
| Direção do dinheiro | Vem do banco e não é editável. O usuário muda despesa ↔ transferência (ambas saídas), nunca débito → receita |

**`regra_de_importacao` guarda dois escopos na mesma tabela**, distinguidos por `usuario_id`:
nulo é regra global de fábrica (semeada por `RegrasGlobaisDeImportacao`, ~180 padrões de bancos
brasileiros), preenchido é regra do usuário, criada por ele na tela de prévia e nunca compartilhada.
Duas tabelas foram descartadas porque o casamento de texto e a ordenação por especificidade seriam
idênticos nas duas. A regra global aponta para categoria **por nome** — cada usuário tem a própria
árvore, e o `Guid` de um não significa nada para outro.

É o único filtro global do módulo que não é "só o que é meu": o catálogo de fábrica precisa ser
visível para todos. O isolamento continua íntegro — regra de um usuário segue invisível para
outro; o que se abre é o que não é de ninguém. Escrita alcança só as regras do usuário: tentar
editar uma global responde 404, porque para efeito de escrita ela de fato não existe.

### Autenticação

Quem autentica é o **Keycloak** (ver [`infrastructure/`](../infrastructure/README.md)). Esta API
não tem hash de senha, não emite token e não guarda sessão: ela **valida**. `AddJwtBearer` aponta
`Authority` para o realm, busca a chave pública no JWKS e confere emissor, audiência, assinatura e
validade. Rotação de chave do realm é transparente — não há mais segredo simétrico compartilhado.

`Keycloak:Authority` não tem valor padrão e a aplicação não sobe sem ele (`ValidateOnStart`). Em
desenvolvimento vem de `appsettings.Development.json`; em produção, de `Keycloak__Authority`.
Precisa ser **exatamente** a URL que o navegador usa: o `iss` do token sai dela e a validação
compara string com string.

Três peças em `OneZ.Api/Autenticacao` sustentam o resto:

- **`UsuarioAtualDaRequisicao`** lê a claim `sub` e a devolve como `Guid`. O `sub` do Keycloak é um
  UUID, então ele **é** o identificador do usuário na plataforma — sem tabela de vínculo, e nenhuma
  FK precisou mudar de tipo. (`MapInboundClaims = false` mantém o nome `sub` como o OIDC especifica,
  em vez da tradução do .NET para `ClaimTypes.NameIdentifier`.)
- **`PerfisDoToken`** achata `realm_access` — um objeto JSON aninhado, inútil como claim única — em
  claims `perfil` de valor único (`acesso-basico`). O token traz o **perfil** de quem usa, não a
  funcionalidade; quem traduz um no outro é o catálogo dos módulos.
- **`ProvisionamentoDeUsuario`** é middleware entre `UseAuthentication` e `UseAuthorization`. Cria a
  linha de `core.usuario` no primeiro acesso (*just-in-time*), ativa os módulos disponíveis e manda
  cada módulo preparar os dados iniciais. É middleware porque não existe mais login: a primeira
  requisição que a API vê pode ser qualquer uma, e todas gravam com FK para `core.usuario`. Um cache
  em memória dos `sub` já provisionados evita um `SELECT` por requisição.

**Trade-off assumido:** no fluxo client-side puro os tokens ficam na memória do JavaScript, não em
cookie `HttpOnly`. É o modelo padrão de SPA do Keycloak e a decisão foi tomada com esse custo à
vista — as mitigações são token de acesso curto (15 min) e rotação de refresh token, ambas
configuradas no realm.

> **Ao migrar um banco que já tinha usuários:** o `id` de `core.usuario` passa a ser o `sub` do
> Keycloak, e nunca vai coincidir com os Guids gerados pela aplicação antes. Contas antigas ficam
> órfãs. A migration `AutenticacaoViaKeycloak` **não apaga nada** — em desenvolvimento, recrie o
> banco (`docker compose down -v` no backend).

### Dados de referência semeados na subida

`SemeadorDoNucleo` roda a cada inicialização e é idempotente. Semeia `core.modulo` a partir dos
manifestos que os próprios módulos publicam (`IModuloDaPlataforma`) — o núcleo não tem a string
`"finance"` escrita em lugar nenhum — e cinco anos de feriados nacionais calculados em
`FeriadosNacionais` (fixos mais os derivados da Páscoa), o que fecha na prática a lacuna da origem
dos dados de **D-007**.

`core.permissao` não é mais semeada: quem concede acesso é o Keycloak.
`IModuloDaPlataforma.Permissoes` continua existindo como **catálogo** do módulo, agora declarando
cada funcionalidade junto do **perfil** que a abre (`PermissaoDoModulo`). O realm concede o perfil
(`acesso-basico`); este catálogo diz o que ele significa.

O ganho é que as duas listas deixaram de precisar andar juntas: funcionalidade nova entra só aqui e
já vale para quem tem o perfil. O realm só muda quando nasce um perfil novo — ver
[`infrastructure/README.md`](../infrastructure/README.md#perfis-de-acesso).

As categorias padrão de cada usuário são criadas no primeiro acesso, pelo manifesto do Finance.
Conta **não** é criada: categoria errada se renomeia, mas conta com saldo inicial errado
contamina todo cálculo de saldo e patrimônio.

`PreparacaoDoModuloFinance` semeia o catálogo global de `regra_de_importacao` na subida. É
idempotente **por padrão**, e não por "a tabela está vazia": compara o que já existe e insere só o
que falta — com a checagem ingênua, acrescentar um padrão novo nunca chegaria a quem já tem a
tabela populada. O seed só insere: retirar padrão obsoleto é trabalho de migration, com decisão
explícita.

O manifesto do Carteira cria uma **carteira vazia** no primeiro acesso. É o oposto da decisão do
Finance sobre conta, e por um motivo concreto: a carteira inicial não carrega número nenhum —
renomeá-la não altera resultado —, enquanto sem ela o usuário abriria o módulo num estado em que
nada pode ser feito, já que todo lançamento exige uma carteira selecionada.

`PreparacaoDoModuloCarteira` não semeia nada: o módulo não tem dado de referência compartilhado
entre usuários. Preço de ativo vem de fonte externa e não se semeia.

Em desenvolvimento as migrations são aplicadas na subida (Core antes de Finance e Carteira, por
causa da FK para `core.usuario`). Em produção isso fica com o pipeline de deploy.

## Próximos passos

1. **Job diário de status** (`Prevista → Pendente → Atrasada`). As transições existem na entidade
   e são aplicadas na criação e na geração de ocorrências; falta o agendador que varre por data.
2. **Testes automatizados** — nenhum foi escrito. Os de maior valor, em ordem:
   `MotorDeRecorrencia` (lógica pura, cobre dia 31 em fevereiro, fim de semana e feriado),
   `ClassificadorDeImportacao` + `LeitorOfxPadrao` (também lógica pura; um extrato de referência
   como fixture pega regressão de precedência de regra, que é silenciosa — foi assim que se
   descobriu que `"iFood *IFD RESTAURANTE"` caía em Restaurante em vez de Delivery),
   `ConsultasFinanceiras` contra Postgres real, e o cenário de referência do §27 do PDF.
3. Envio de e-mail: confirmação de cadastro e recuperação de senha.
4. Cartões e faturas (Etapa 3, D-016), que destravam L-03 e L-04 e a antecipação de parcelas.
5. Orçamentos e metas — entidades e schema prontos, sem casos de uso.
6. Teste de arquitetura (NetArchTest) para transformar em erro de build as três regras que hoje
   são só convenção: `Domain` sem EF Core, `Api` sem `Infra.Data`, e `Finance.*` sem `Core.*`.
