using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OneZ.Finance.Infra.Data.Persistencia;

namespace OneZ.Finance.Infra.CrossCutting.Ioc;

/// <summary>
/// Preparação do schema <c>finance</c>. Ver <c>PreparacaoDoModuloCore</c> — inclusive a nota de
/// que o Core precisa ser preparado primeiro, por causa da FK para <c>core.usuario</c>.
/// </summary>
public static class PreparacaoDoModuloFinance
{
    public static async Task PrepararAsync(
        IServiceProvider provedor,
        bool aplicarMigrations,
        CancellationToken cancelamento = default)
    {
        if (!aplicarMigrations)
        {
            return;
        }

        await using var escopo = provedor.CreateAsyncScope();

        var contexto = escopo.ServiceProvider.GetRequiredService<FinanceDbContext>();

        await contexto.Database.MigrateAsync(cancelamento);
    }
}
