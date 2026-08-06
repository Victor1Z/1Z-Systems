using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using OneZ.Api.Autenticacao;
using OneZ.Api.Erros;
using OneZ.Api.Serializacao;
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
construtor.Services.AddSingleton<IRelogio, RelogioDoSistema>();

// Cada módulo se registra por conta própria, através do seu projeto .Ioc. O host não conhece
// as entidades, os DbContext nem os casos de uso de nenhum deles.
construtor.Services.AdicionarModuloCore(conexao);
construtor.Services.AdicionarModuloFinance(conexao);

// ── Autenticação ────────────────────────────────────────────────────────────────
// As duas implementações vivem no host porque hash de senha e JWT são infraestrutura de entrada,
// não de dados: o Infra.Data de cada módulo continua sendo só persistência. A Application declara
// as interfaces e nunca sabe qual algoritmo foi escolhido.

construtor.Services
    .AddOptions<OpcoesDeJwt>()
    .Bind(construtor.Configuration.GetSection(OpcoesDeJwt.Secao))
    .ValidateDataAnnotations()
    // Falha na subida, não na primeira requisição: chave de assinatura ausente é erro de
    // implantação, e descobri-lo no primeiro login seria descobrir tarde.
    .ValidateOnStart();

construtor.Services.AddScoped<IHashDeSenha, HashDeSenhaPbkdf2>();
construtor.Services.AddScoped<IEmissorDeTokens, EmissorDeTokensJwt>();
construtor.Services.AddScoped<CookieDeSessao>();

var opcoesDeJwt = construtor.Configuration.GetSection(OpcoesDeJwt.Secao).Get<OpcoesDeJwt>()
    ?? throw new InvalidOperationException("Seção 'Jwt' ausente na configuração.");

construtor.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opcoes =>
    {
        opcoes.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = opcoesDeJwt.Emissor,
            ValidateAudience = true,
            ValidAudience = opcoesDeJwt.Audiencia,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opcoesDeJwt.Chave)),
            ValidateLifetime = true,
            // Padrão do .NET é 5 minutos de tolerância, o que estenderia na prática um token de
            // 15 minutos para 20 — e é o interceptor de renovação do frontend que deve resolver
            // a expiração, não uma folga silenciosa no servidor.
            ClockSkew = TimeSpan.Zero,
        };
    });

construtor.Services.AddAuthorization();

// ── CORS ────────────────────────────────────────────────────────────────────────
// AllowCredentials é obrigatório: o cookie HttpOnly do refresh token não trafega sem ele. E com
// credenciais, a especificação proíbe curinga na origem — daí a lista explícita.

const string PoliticaDeCors = "frontend";

var origensPermitidas = construtor.Configuration
    .GetSection("Cors:OrigensPermitidas")
    .Get<string[]>() ?? ["http://localhost:5173"];

construtor.Services.AddCors(opcoes => opcoes.AddPolicy(PoliticaDeCors, politica => politica
    .WithOrigins(origensPermitidas)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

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
aplicacao.UseAuthorization();

aplicacao.MapControllers();

await aplicacao.RunAsync();
