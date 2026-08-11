using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using OneZ.Api.Autenticacao;
using OneZ.Api.Erros;
using OneZ.Api.Serializacao;
using OneZ.Carteira.Infra.CrossCutting.Ioc;
using OneZ.Core.Application.Abstracoes;
using OneZ.Core.Infra.CrossCutting.Ioc;
using OneZ.Finance.Infra.CrossCutting.Ioc;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Tempo;
using Scalar.AspNetCore;

// Host do monólito modular (D-001). Só compõe: pipeline HTTP, serviços transversais e a chamada
// de registro de cada módulo. Regra de negócio nenhuma passa por aqui.

var construtor = WebApplication.CreateBuilder(args);

// Vazio conta como ausente: appsettings.json traz "OneZ": "" como documentação da chave, e sem
// esta verificação o erro só apareceria na primeira consulta, como "ConnectionString property
// has not been initialized" — que não diz o que está faltando.
var conexao = construtor.Configuration.GetConnectionString("OneZ");

if (string.IsNullOrWhiteSpace(conexao))
{
    throw new InvalidOperationException(
        "String de conexão 'OneZ' não configurada. Defina em appsettings ou na variável ConnectionStrings__OneZ. "
        + $"Ambiente atual: {construtor.Environment.EnvironmentName}.");
}

construtor.Services.AddHttpContextAccessor();
construtor.Services.AddScoped<IUsuarioAtual, UsuarioAtualDaRequisicao>();
construtor.Services.AddScoped<IPerfisDoUsuario, PerfisDaRequisicao>();
construtor.Services.AddSingleton<IRelogio, RelogioDoSistema>();

// Guarda os `sub` já provisionados — ver ProvisionamentoDeUsuario.
construtor.Services.AddMemoryCache();

// Cada módulo se registra por conta própria, através do seu projeto .Ioc. O host não conhece
// as entidades, os DbContext nem os casos de uso de nenhum deles.
construtor.Services.AdicionarModuloCore(conexao);
construtor.Services.AdicionarModuloFinance(conexao);

// O Carteira recebe a configuração além da conexão: é o único módulo com integração externa
// (fonte de preço de ativo), e URL, token e timeout dela vêm da seção "Cotacoes".
construtor.Services.AdicionarModuloCarteira(conexao, construtor.Configuration);

// ── Autenticação ────────────────────────────────────────────────────────────────
// Quem autentica é o Keycloak (infrastructure/). A API só **valida** o token: busca a chave
// pública no JWKS do realm e confere emissor, audiência, assinatura e validade. Não há hash de
// senha, emissão de token nem cookie de sessão neste processo — nada disso é responsabilidade da
// aplicação desde a troca do provedor de identidade.

construtor.Services
    .AddOptions<OpcoesDeKeycloak>()
    .Bind(construtor.Configuration.GetSection(OpcoesDeKeycloak.Secao))
    .ValidateDataAnnotations()
    // Falha na subida, não na primeira requisição: Authority ausente é erro de implantação, e
    // descobri-lo no primeiro acesso seria descobrir tarde.
    .ValidateOnStart();

var opcoesDeKeycloak = construtor.Configuration.GetSection(OpcoesDeKeycloak.Secao).Get<OpcoesDeKeycloak>()
    ?? throw new InvalidOperationException("Seção 'Keycloak' ausente na configuração.");

construtor.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opcoes =>
    {
        // Authority + descoberta OIDC no lugar da chave simétrica: a rotação de chave do realm
        // passa a ser transparente para a API, que rebusca o JWKS sozinha.
        opcoes.Authority = opcoesDeKeycloak.Authority;
        opcoes.RequireHttpsMetadata = opcoesDeKeycloak.ExigirMetadadosHttps;

        // O .NET renomeia `sub` para ClaimTypes.NameIdentifier por padrão. Desligado aqui para
        // que o nome do claim seja o que o OIDC especifica e o token realmente traz — é de `sub`
        // que UsuarioAtualDaRequisicao lê o identificador do usuário.
        opcoes.MapInboundClaims = false;

        opcoes.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = opcoesDeKeycloak.Authority,
            ValidateAudience = true,
            ValidAudience = opcoesDeKeycloak.Audiencia,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            NameClaimType = "preferred_username",
            // Continua zero, pela mesma razão de antes: 5 minutos de tolerância padrão
            // estenderiam na prática um token de 15 minutos para 20. Quem resolve a expiração é
            // o keycloak-js no frontend, não uma folga silenciosa no servidor.
            ClockSkew = TimeSpan.Zero,
        };

        // As realm roles do Keycloak chegam aninhadas em `realm_access`; sem achatá-las, a
        // aplicação não consegue ler o perfil do usuário como lista. Ver PerfisDoToken.
        opcoes.Events = new JwtBearerEvents
        {
            OnTokenValidated = PerfisDoToken.AchatarAsync,
        };
    });

construtor.Services.AddAuthorization();

// ── CORS ────────────────────────────────────────────────────────────────────────
// Sem AllowCredentials: o refresh token deixou de viajar em cookie para a API. O que o navegador
// manda agora é o cabeçalho Authorization, que não é credencial no sentido do CORS. A lista
// explícita de origens continua — é o que impede qualquer site de chamar a API com o token de
// um usuário logado.

const string PoliticaDeCors = "frontend";

var origensPermitidas = construtor.Configuration
    .GetSection("Cors:OrigensPermitidas")
    .Get<string[]>() ?? ["http://localhost:5173"];

construtor.Services.AddCors(opcoes => opcoes.AddPolicy(PoliticaDeCors, politica => politica
    .WithOrigins(origensPermitidas)
    .AllowAnyHeader()
    .AllowAnyMethod()));

// ── Serialização e erros ────────────────────────────────────────────────────────

construtor.Services
    .AddControllers()
    .AddJsonOptions(opcoes =>
    {
        // D-014: dinheiro sai como string ("1500.00"). Ver ConversorDeDecimalComoTexto.
        opcoes.JsonSerializerOptions.Converters.Add(new ConversorDeDecimalComoTexto());
        opcoes.JsonSerializerOptions.Converters.Add(new ConversorDeDecimalAnulavelComoTexto());

        // Enum como nome PascalCase — a mesma string que está no banco (varchar + CHECK) e nos
        // tipos do frontend. Um único vocabulário, sem camada de tradução.
        opcoes.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

construtor.Services.Configure<ApiBehaviorOptions>(opcoes =>
{
    // 422 e não 400 para erro de validação: o frontend trata os dois como validação, mas separar
    // "corpo malformado" (400) de "campo inválido" (422) torna o log de erro legível.
    opcoes.InvalidModelStateResponseFactory = contexto =>
    {
        var problema = new ValidationProblemDetails(contexto.ModelState)
        {
            Status = StatusCodes.Status422UnprocessableEntity,
            Type = "validation_error",
            Title = "Os dados informados são inválidos.",
        };

        return new UnprocessableEntityObjectResult(problema)
        {
            ContentTypes = { "application/problem+json" },
        };
    };
});

construtor.Services.AddProblemDetails();
construtor.Services.AddExceptionHandler<TratadorDeExcecoes>();
construtor.Services.AddOpenApi();

var aplicacao = construtor.Build();

// ── Preparação dos módulos ──────────────────────────────────────────────────────
// A ordem é obrigatória: finance.* tem FK para core.usuario, então o Core vem primeiro.

var aplicarMigrations = aplicacao.Environment.IsDevelopment();

await PreparacaoDoModuloCore.PrepararAsync(aplicacao.Services, aplicarMigrations);
await PreparacaoDoModuloFinance.PrepararAsync(aplicacao.Services, aplicarMigrations);
await PreparacaoDoModuloCarteira.PrepararAsync(aplicacao.Services, aplicarMigrations);

if (aplicacao.Environment.IsDevelopment())
{
    // /openapi/v1.json é o documento cru; /scalar/v1 é a UI interativa que o consome —
    // Microsoft.AspNetCore.OpenApi não traz UI própria (ao contrário do Swashbuckle).
    aplicacao.MapOpenApi();
    aplicacao.MapScalarApiReference();
}

// Erro sai em ProblemDetails (convenção do README raiz), sem vazar stack trace em produção.
aplicacao.UseExceptionHandler();

// Fora de desenvolvimento apenas: em HTTP local o redirecionamento devolveria 307 para uma porta
// HTTPS que o frontend não conhece, e o preflight de CORS morreria no redirecionamento.
if (!aplicacao.Environment.IsDevelopment())
{
    aplicacao.UseHttpsRedirection();
}

// CORS antes da autenticação: a resposta a um 401 também precisa dos cabeçalhos de CORS, ou o
// navegador reporta erro de rede em vez do status real.
aplicacao.UseCors(PoliticaDeCors);

aplicacao.UseAuthentication();

// Entre autenticação e autorização de propósito: precisa do `sub` já lido do token (só existe
// depois de UseAuthentication) e precisa rodar antes de qualquer endpoint gravar algo com FK
// para core.usuario. Ver ProvisionamentoDeUsuario.
aplicacao.UseMiddleware<ProvisionamentoDeUsuario>();

aplicacao.UseAuthorization();

aplicacao.MapControllers();

await aplicacao.RunAsync();
