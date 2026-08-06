using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OneZ.Core.Infra.Data.Persistencia;

namespace OneZ.Core.Infra.CrossCutting.Ioc;

/// <summary>
/// Preparação do schema <c>core</c> na subida da aplicação: migrations e dados de referência.
/// </summary>
/// <remarks>
/// Existe neste projeto, e não no <c>Program.cs</c>, pela mesma regra que dá sentido ao <c>.Ioc</c>:
/// o host não referencia <c>Infra.Data</c> e não consegue escrever o nome de um <c>DbContext</c>.
/// O host diz <i>quando</i> preparar; o módulo sabe <i>como</i>.
/// </remarks>
public static class PreparacaoDoModuloCore
{
    /// <summary>
    /// <b>A ordem importa:</b> as migrations do Core rodam antes das do Finance, porque
    /// <c>finance.*</c> tem FK para <c>core.usuario</c>.
    /// </summary>
    /// <param name="aplicarMigrations">
    /// Ligado só em desenvolvimento. Em produção quem aplica migration é o pipeline de deploy —
    /// aplicação que migra o próprio banco na subida corre o risco de duas instâncias migrarem
    /// ao mesmo tempo.
    /// </param>
    public static async Task PrepararAsync(
        IServiceProvider provedor,
        bool aplicarMigrations,
        CancellationToken cancelamento = default)
    {
        await using var escopo = provedor.CreateAsyncScope();

        if (aplicarMigrations)
        {
            var contexto = escopo.ServiceProvider.GetRequiredService<CoreDbContext>();

            await contexto.Database.MigrateAsync(cancelamento);
        }

        // Catálogo de módulos, permissões e feriados. Idempotente: roda a cada subida para que
        // módulo novo, ou permissão nova, entre no banco sem migration.
        var semeador = escopo.ServiceProvider.GetRequiredService<SemeadorDoNucleo>();

        await semeador.ExecutarAsync(cancelamento);
    }
}
