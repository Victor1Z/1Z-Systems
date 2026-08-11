using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OneZ.Carteira.Domain.Cotacoes;

namespace OneZ.Carteira.Infra.Cotacoes;

/// <summary>
/// Registro das fontes de preço. Fica neste projeto, e não no <c>.Ioc</c> do módulo, porque toda
/// a fiação de HTTP — cliente tipado, cabeçalho de autenticação, timeout — é detalhe desta
/// integração e não da composição do módulo.
/// </summary>
public static class RegistroDeCotacoes
{
    public static IServiceCollection AdicionarCotacoes(
        this IServiceCollection servicos,
        IConfiguration configuracao)
    {
        servicos
            .AddOptions<OpcoesDeCotacoes>()
            .Bind(configuracao.GetSection(OpcoesDeCotacoes.Secao))
            .ValidateDataAnnotations();

        // Compartilhado com o resto do host (o Core já usa para o cache de provisionamento).
        // AddMemoryCache é idempotente — chamar duas vezes não cria dois caches.
        servicos.AddMemoryCache();

        // Uma fonte por classe de ativo, todas registradas como IProvedorDeCotacao: acrescentar
        // cripto ou Tesouro Direto depois é uma linha aqui, e nem o roteador nem os casos de uso
        // mudam. Mesmo desenho dos leitores de extrato do Finance.
        servicos.AddHttpClient<IProvedorDeCotacao, ProvedorBrapi>((provedor, cliente) =>
        {
            var opcoes = provedor.GetRequiredService<IOptions<OpcoesDeCotacoes>>().Value;

            cliente.BaseAddress = new Uri(opcoes.Brapi.Url);
            cliente.Timeout = TimeSpan.FromSeconds(opcoes.Brapi.SegundosDeTimeout);

            if (!string.IsNullOrWhiteSpace(opcoes.Brapi.Token))
            {
                cliente.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", opcoes.Brapi.Token);
            }
        });

        servicos.AddScoped<IConsultaDeCotacoes, ConsultaDeCotacoesComCache>();

        return servicos;
    }
}
