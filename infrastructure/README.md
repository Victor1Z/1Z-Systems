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
| `core` | bearer-only | Reservado ao núcleo. Sem roles: perfil é realm role. |
| `finance` | bearer-only | Reservado ao 1Z Finance. Sem roles: perfil é realm role. |

### Perfis de acesso

**A role é o perfil de quem usa, não a funcionalidade.** Existe uma realm role por perfil, e hoje
existe um perfil só:

| Realm role | Para quem |
|---|---|
| `acesso-basico` | Todo usuário do sistema. Abre tudo o que o dono da própria conta faz. |

Todo usuário novo recebe `default-roles-1z-systems`, que compõe `acesso-basico`.

O realm **não sabe** quais funcionalidades cada perfil abre, e é esse o ponto. Quem responde é o
manifesto de cada módulo, que declara a funcionalidade junto do perfil que a concede:

```csharp
// ManifestoDoFinance.Permissoes
PermissaoDoModulo.Basica("finance.transacao.editar")   // → perfil acesso-basico
```

Daí a propriedade que interessa no dia a dia: **funcionalidade nova não mexe neste arquivo.** Ela
entra no manifesto do módulo e passa a valer para quem já tem o perfil. O JSON do realm só muda
quando nasce um *perfil* novo — decisão de produto, não de implementação.

`GET /api/v1/core/permissoes` continua devolvendo os códigos
`<modulo>.<entidade>.<acao>`, agora como a interseção de: quais módulos o usuário mantém ativos,
o que esses módulos declaram existir e quais dessas funcionalidades caem num perfil que o token
concede.

> **Por que realm role e não client role:** perfil descreve a pessoa, e a pessoa é a mesma em todos
> os módulos. Como client role, `acesso-basico` teria de ser repetida em `finance`, `tasks`,
> `calendar`… — o acoplamento que o princípio arquitetural nº 1 evita.

#### Criar um perfil novo

1. constante em `PerfisDeAcesso` (SharedKernel);
2. realm role aqui, em `roles.realm`;
3. nas permissões do manifesto que pertencem a ele, trocar `PermissaoDoModulo.Basica(codigo)` por
   `new PermissaoDoModulo(codigo, PerfisDeAcesso.NovoPerfil)`.

Perfil que o token traz e nenhum módulo reconhece não abre nada — as roles embutidas do Keycloak
(`offline_access`, `uma_authorization`) caem nesse caso e são ignoradas sem tratamento especial.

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
