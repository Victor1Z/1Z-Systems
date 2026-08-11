using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OneZ.Carteira.Infra.Cotacoes;
using OneZ.Carteira.Infra.Data.Persistencia;

namespace OneZ.Carteira.Infra.CrossCutting.Ioc;

/// <summary>
/// Preparação do schema <c>carteira</c>. Ver <c>PreparacaoDoModuloCore</c> — inclusive a nota de
/// que o Core precisa ser preparado primeiro, por causa da FK para <c>core.usuario</c>.
/// </summary>
/// <remarks>
/// Sem semeadura: ao contrário do Finance, que semeia o catálogo global de regras de importação,
/// este módulo não tem dado de referência compartilhado entre usuários. Preço de ativo vem de
/// fonte externa e não se semeia; a carteira inicial é dado <b>do usuário</b> e nasce no
/// provisionamento (ver <c>ManifestoDaCarteira.PrepararUsuarioAsync</c>).
/// </remarks>
public static class PreparacaoDoModuloCarteira
{
    public static async Task PrepararAsync(
        IServiceProvider provedor,
        bool aplicarMigrations,
        CancellationToken cancelamento = default)
    {
        await using var escopo = provedor.CreateAsyncScope();

        RegistrarOrigemDoPreco(escopo.ServiceProvider);

        if (!aplicarMigrations)
        {
            return;
        }

        var contexto = escopo.ServiceProvider.GetRequiredService<CarteiraDbContext>();

        await contexto.Database.MigrateAsync(cancelamento);
    }

    /// <summary>
    /// Diz na subida se a fonte de preço está autenticada.
    /// </summary>
    /// <remarks>
    /// O token não vive em <c>appsettings.json</c> — vem do cofre de user-secrets em
    /// desenvolvimento e de variável de ambiente em produção —, e configuração que não está no
    /// arquivo é configuração que ninguém consegue conferir lendo o repositório. Uma linha no log
    /// resolve isso sem expor o valor: o que se registra é <b>se</b> há token, nunca qual.
    ///
    /// Sem token não é erro: o brapi atende requisição anônima, com limites menores.
    /// </remarks>
    private static void RegistrarOrigemDoPreco(IServiceProvider servicos)
    {
        var opcoes = servicos.GetRequiredService<IOptions<OpcoesDeCotacoes>>().Value;

        var log = servicos
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(PreparacaoDoModuloCarteira).FullName!);

        if (string.IsNullOrWhiteSpace(opcoes.Brapi.Token))
        {
            log.LogWarning(
                "1Z Carteira: cotações sem token (acesso anônimo ao brapi, com limites menores). "
                + "Configure com: dotnet user-secrets set \"Cotacoes:Brapi:Token\" \"...\"");

            return;
        }

        log.LogInformation(
            "1Z Carteira: cotações autenticadas no brapi, {Tickers} ticker(s) por requisição, "
            + "cache de {Segundos}s.",
            opcoes.Brapi.TamanhoDoLote,
            opcoes.SegundosDeCache);
    }
}
