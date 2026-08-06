using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using OneZ.SharedKernel.Autenticacao;

namespace OneZ.Finance.Infra.Data.Persistencia;

/// <inheritdoc cref="OneZ.Core.Infra.Data.Persistencia.CoreDbContextFactory"/>
public class FinanceDbContextFactory : IDesignTimeDbContextFactory<FinanceDbContext>
{
    public const string ConexaoPadraoDeDesenvolvimento =
        "Host=localhost;Port=5432;Database=onez;Username=onez;Password=onez";

    public FinanceDbContext CreateDbContext(string[] args)
    {
        var conexao = Environment.GetEnvironmentVariable("ONEZ_CONEXAO") ?? ConexaoPadraoDeDesenvolvimento;

        var opcoes = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseNpgsql(conexao, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__historico_migracoes", FinanceDbContext.Schema);
                npgsql.MigrationsAssembly(typeof(FinanceDbContextFactory).Assembly.FullName);
            })
            .Options;

        return new FinanceDbContext(opcoes, new SemUsuarioAutenticado());
    }
}
