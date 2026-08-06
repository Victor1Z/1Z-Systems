using OneZ.Api.Autenticacao;
using OneZ.Core.Infra.CrossCutting.Ioc;
using OneZ.Finance.Infra.CrossCutting.Ioc;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Tempo;
using Scalar.AspNetCore;

// Host do monólito modular (D-001). Só compõe: pipeline HTTP, serviços transversais e a chamada
// de registro de cada módulo. Regra de negócio nenhuma passa por aqui.

var construtor = WebApplication.CreateBuilder(args);

var conexao = construtor.Configuration.GetConnectionString("OneZ")
    ?? throw new InvalidOperationException(
        "String de conexão 'OneZ' não configurada. Defina em appsettings ou na variável ConnectionStrings__OneZ.");

construtor.Services.AddHttpContextAccessor();
construtor.Services.AddScoped<IUsuarioAtual, UsuarioAtualDaRequisicao>();
construtor.Services.AddSingleton<IRelogio, RelogioDoSistema>();

// Cada módulo se registra por conta própria, através do seu projeto .Ioc. O host não conhece
// as entidades, os DbContext nem os casos de uso de nenhum deles.
construtor.Services.AdicionarModuloCore(conexao);
construtor.Services.AdicionarModuloFinance(conexao);

construtor.Services.AddControllers();
construtor.Services.AddProblemDetails();
construtor.Services.AddOpenApi();

var aplicacao = construtor.Build();

if (aplicacao.Environment.IsDevelopment())
{
    // /openapi/v1.json é o documento cru; /scalar/v1 é a UI interativa que o consome —
    // Microsoft.AspNetCore.OpenApi não traz UI própria (ao contrário do Swashbuckle).
    aplicacao.MapOpenApi();
    aplicacao.MapScalarApiReference();
}

// Erro sai em ProblemDetails (convenção do README raiz), sem vazar stack trace em produção.
aplicacao.UseExceptionHandler();
aplicacao.UseHttpsRedirection();
aplicacao.MapControllers();

await aplicacao.RunAsync();
