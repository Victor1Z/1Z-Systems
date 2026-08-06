using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OneZ.Core.Infra.Data.Diagnostico;
using OneZ.Core.Infra.Data.Persistencia;
using OneZ.SharedKernel.Diagnostico;

namespace OneZ.Core.Infra.CrossCutting.Ioc;

public static class RegistroDoModuloCore
{
    /// <summary>
    /// Registra o módulo Core no host. Cada módulo expõe um método assim — o
    /// <c>Program.cs</c> não conhece os detalhes internos de nenhum deles.
    /// </summary>
    public static IServiceCollection AdicionarModuloCore(this IServiceCollection servicos, string conexao)
    {
        servicos.AddDbContext<CoreDbContext>(opcoes =>
            opcoes.UseNpgsql(conexao, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__historico_migracoes", CoreDbContext.Schema);
                npgsql.MigrationsAssembly(typeof(CoreDbContext).Assembly.FullName);
            }));

        // Registrado como IDiagnosticoDoModulo, e não pelo tipo concreto: o endpoint /saude
        // injeta IEnumerable<IDiagnosticoDoModulo> e ganha o módulo novo sem ser alterado.
        servicos.AddScoped<IDiagnosticoDoModulo, DiagnosticoDoCore>();

        // Casos de uso do Core entram aqui conforme forem escritos em OneZ.Core.Application.

        return servicos;
    }
}
