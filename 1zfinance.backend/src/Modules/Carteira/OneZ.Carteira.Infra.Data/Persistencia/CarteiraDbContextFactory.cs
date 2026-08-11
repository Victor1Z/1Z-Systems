using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using OneZ.SharedKernel.Autenticacao;

namespace OneZ.Carteira.Infra.Data.Persistencia;

/// <summary>
/// Fábrica de tempo de projeto: é o que <c>dotnet ef migrations</c> usa para instanciar o
/// contexto fora do host. Ver <c>CoreDbContextFactory</c> e <c>FinanceDbContextFactory</c>.
/// </summary>
public class CarteiraDbContextFactory : IDesignTimeDbContextFactory<CarteiraDbContext>
{
    public const string ConexaoPadraoDeDesenvolvimento =
        "Host=localhost;Port=5432;Database=onez;Username=onez;Password=onez";

    public CarteiraDbContext CreateDbContext(string[] args)
    {
        var conexao = Environment.GetEnvironmentVariable("ONEZ_CONEXAO") ?? ConexaoPadraoDeDesenvolvimento;

        var opcoes = new DbContextOptionsBuilder<CarteiraDbContext>()
            .UseNpgsql(conexao, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__historico_migracoes", CarteiraDbContext.Schema);
                npgsql.MigrationsAssembly(typeof(CarteiraDbContextFactory).Assembly.FullName);
            })
            .Options;

        return new CarteiraDbContext(opcoes, new SemUsuarioAutenticado());
    }
}
