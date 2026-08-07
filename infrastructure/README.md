# Infraestrutura — identidade

Keycloak, o banco do realm e o tema do 1Z Systems. É o provedor de identidade da plataforma:
login, cadastro, recuperação de senha, verificação em duas etapas e as permissões por módulo.

Fica separado do `1zfinance.backend/docker-compose.yml` de propósito. O Postgres da aplicação
guarda dado de negócio e o do Keycloak guarda credencial — são ciclos de vida diferentes, e
derrubar o banco de desenvolvimento da aplicação não pode apagar os usuários.

```
infrastructure/
├── docker-compose.yml
├── .env.example              ← copie para .env antes de sair da sua máquina
└── keycloak/
    ├── realms/1z-systems-realm.json   ← realm versionado: clients, roles, políticas
    └── themes/1z-systems/login/       ← tema próprio (login, cadastro, recuperação)
```

## Subindo

```bash
cd infrastructure
docker compose up -d
```

Primeira subida leva ~30 s e importa o realm. Depois disso:

| O quê | Onde |
|---|---|
| Console de administração | <http://localhost:8080/admin> — `admin` / `admin` |
| Realm da aplicação | <http://localhost:8080/realms/1z-systems> |
| Conta do usuário (senha, 2FA, sessões) | <http://localhost:8080/realms/1z-systems/account> |

Não há usuário semeado: **crie o seu pela tela de cadastro do app**, em <http://localhost:5173>.
Versionar uma senha de teste no repositório seria plantar uma credencial que uma hora vaza para
um ambiente onde importa.

## O desenho

```
Navegador ──(1) Authorization Code + PKCE──▶ Keycloak (realm 1z-systems)
    │                                            │
    │◀─────────(2) access + refresh token────────┘
    │
    └────────(3) Bearer token──────────▶ API .NET ──(4) JWKS──▶ Keycloak
```

**Fluxo client-side puro:** a API não intermedeia a troca de token e não existe BFF. O que ela
faz é validar — busca a chave pública no JWKS do realm e confere emissor, audiência, assinatura e
validade.

O `sub` do token **é** o identificador do usuário na plataforma. Não há tabela de vínculo: `sub` é
um UUID e cabe no `Guid` que todas as FKs já usavam. A linha em `core.usuario` nasce sozinha no
primeiro acesso autenticado (*just-in-time provisioning*), e guarda só `id` e `data_criacao` —
nome, e-mail e senha são do Keycloak.

### Clients do realm

| Client | Tipo | Para quê |
|---|---|---|
| `onez-frontend` | público + PKCE (S256) | A SPA. Sem segredo, porque não há onde guardar um segredo num navegador. |
| `onez-api` | bearer-only | A audiência que a API exige no token. |
| `core` | bearer-only | Contêiner das permissões do núcleo. |
| `finance` | bearer-only | Contêiner das permissões do 1Z Finance. |

### Permissões

O código `<modulo>.<entidade>.<acao>` continua o mesmo de antes — mudou onde ele mora. O nome do
client é o `<modulo>` e o nome da role é o `<entidade>.<acao>`:

```
client "finance" + role "transacao.editar"  →  finance.transacao.editar
```

Todo usuário novo recebe `default-roles-1z-systems`, que compõe **todas** as roles dos módulos.
Isso reproduz a regra da v1: em uso individual, o dono da conta tem tudo no módulo que ativou.
Quando existir tela de papéis, é essa composição que deixa de ser total.

`GET /api/v1/core/permissoes` devolve a interseção de três coisas: o que o realm concedeu, o que
os módulos declaram existir (`IModuloDaPlataforma.Permissoes`) e quais módulos o usuário mantém
ativos.

> **Duas listas que precisam andar juntas:** as roles do client `finance` no realm e
> `ManifestoDoFinance.Permissoes` no backend. Uma role que o manifesto não declara é ignorada;
> uma permissão declarada sem role correspondente nunca é concedida.

### Verificação em duas etapas (TOTP)

O realm já vem com a política TOTP configurada, mas **opcional**: o usuário liga na conta dele, em
`/realms/1z-systems/account` → *Autenticação em duas etapas* (há um link direto na tela de
Configurações do app).

Para torná-la obrigatória para todo mundo, no console de administração:
*Authentication → Required actions → Configure OTP → **Set as default action***.

## Trabalhando no tema

O tema é montado como volume, então editar um `.ftl` ou o CSS e recarregar a página basta — sem
rebuild de imagem. Para ver a mudança imediatamente, desligue o cache de tema:

*Realm settings → Themes → **Cache themes: Off*** (ou suba com `KC_SPI_THEME_STATIC_MAX_AGE=-1`).

```
themes/1z-systems/login/
├── theme.properties          ← parent=base + o mapeamento das classes kc* para o nosso CSS
├── template.ftl              ← moldura de duas colunas (contraparte de LayoutAutenticacao.tsx)
├── login.ftl                 ← contraparte de PaginaLogin.tsx
├── register.ftl              ← contraparte de PaginaCadastro.tsx
├── login-reset-password.ftl  ← contraparte de PaginaRecuperarSenha.tsx
├── messages/messages_pt_BR.properties
└── resources/css/1z.css      ← tokens copiados de globais.css do frontend
```

`parent=base` e não `keycloak`: herdar o tema padrão traria a folha de estilo dele junto, e a
decisão registrada na análise é reescrita completa, não customização de cores por cima. Do `base`
vem só a lógica dos formulários.

Duas consequências práticas:

- **As telas que não reescrevemos à mão** (OTP, atualização de senha, seleção de autenticador)
  herdam do `base` e saem com a nossa cara mesmo assim — é para isso que servem as classes `kc*`
  em `theme.properties`.
- **Os campos do cadastro** vêm do macro `userProfileFormFields`, não estão escritos no `.ftl`.
  Quem decide quais campos existem é o *User Profile* do realm; fixá-los no template faria a tela
  divergir da configuração no primeiro campo adicionado pelo console.

⚠️ A assinatura do macro `registrationLayout` em `template.ftl` precisa continuar igual à do tema
`base`. Mudar a ordem ou o nome dos parâmetros quebra toda tela herdada.

## Reimportar o realm

O import só roda quando o realm ainda não existe no banco. Para aplicar mudanças no JSON:

```bash
docker compose down -v   # apaga o volume do banco do realm — leva os usuários junto
docker compose up -d
```

Para mudanças pontuais sem perder usuário, use o console de administração e depois exporte o
realm de volta para o JSON, mantendo os dois em sincronia.

## Produção

O `docker-compose.yml` daqui sobe em modo de desenvolvimento (`start-dev`): HTTP puro, sem
certificado. **Não use como está.** O caminho é:

1. Trocar `start-dev` por `start` e construir a imagem com `kc.sh build`.
2. `KC_HOSTNAME` com a URL pública em HTTPS, TLS terminado num proxy à frente.
3. `KEYCLOAK_ADMIN_SENHA` e `KEYCLOAK_DB_SENHA` vindos do gerenciador de segredos, nunca do `.env`.
4. Backend com `Keycloak__ExigirMetadadosHttps=true` (é o padrão de `appsettings.json`).
5. `redirectUris` e `webOrigins` do client `onez-frontend` apontando para o domínio real — o
   `http://localhost:5173` do JSON é de desenvolvimento.
6. SMTP configurado no realm, sem o qual a recuperação de senha não envia nada.
