using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using OneZ.SharedKernel.Autenticacao;

namespace OneZ.Core.Infra.Data.Persistencia;

/// <summary>
/// Usado apenas pelo <c>dotnet ef</c> em tempo de projeto. Permite gerar e aplicar migrations
/// sem subir o host — a ferramenta não precisa da API inteira, só do modelo.
/// </summary>
/// <remarks>
/// A string de conexão vem de <c>ONEZ_CONEXAO</c>; o valor embutido é o do
/// <c>docker-compose.yml</c> de desenvolvimento e nunca deve valer para outro ambiente.
/// </remarks>
public class CoreDbContextFactory : IDesignTimeDbContextFactory<CoreDbContext>
{
    public const string ConexaoPadraoDeDesenvolvimento =
        "Host=localhost;Port=5432;Database=onez;Username=onez;Password=onez";

    public CoreDbContext CreateDbContext(string[] args)
    {
        var conexao = Environment.GetEnvironmentVariable("ONEZ_CONEXAO") ?? ConexaoPadraoDeDesenvolvimento;

        var opcoes = new DbContextOptionsBuilder<CoreDbContext>()
            .UseNpgsql(conexao, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__historico_migracoes", CoreDbContext.Schema);
                npgsql.MigrationsAssembly(typeof(CoreDbContextFactory).Assembly.FullName);
            })
            .Options;

        // Sem usuário autenticado em tempo de projeto: os filtros globais ficam inertes.
        return new CoreDbContext(opcoes, new SemUsuarioAutenticado());
    }
}
