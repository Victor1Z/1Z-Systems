using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OneZ.Finance.Infra.Data.Diagnostico;
using OneZ.Finance.Infra.Data.Persistencia;
using OneZ.SharedKernel.Diagnostico;

namespace OneZ.Finance.Infra.CrossCutting.Ioc;

public static class RegistroDoModuloFinance
{
    /// <summary>
    /// Registra o módulo Finance no host. Ver <c>RegistroDoModuloCore.AdicionarModuloCore</c>.
    /// </summary>
    public static IServiceCollection AdicionarModuloFinance(this IServiceCollection servicos, string conexao)
    {
        servicos.AddDbContext<FinanceDbContext>(opcoes =>
            opcoes.UseNpgsql(conexao, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__historico_migracoes", FinanceDbContext.Schema);
                npgsql.MigrationsAssembly(typeof(FinanceDbContext).Assembly.FullName);
            }));

        servicos.AddScoped<IDiagnosticoDoModulo, DiagnosticoDoFinance>();

        // Casos de uso do Finance entram aqui conforme forem escritos em OneZ.Finance.Application.

        return servicos;
    }
}
