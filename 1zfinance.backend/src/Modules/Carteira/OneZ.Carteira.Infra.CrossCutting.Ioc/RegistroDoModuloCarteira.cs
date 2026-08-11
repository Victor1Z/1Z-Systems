using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OneZ.Carteira.Application.CasosDeUso;
using OneZ.Carteira.Domain.Repositorios;
using OneZ.Carteira.Infra.Cotacoes;
using OneZ.Carteira.Infra.Data.Diagnostico;
using OneZ.Carteira.Infra.Data.Modulo;
using OneZ.Carteira.Infra.Data.Persistencia;
using OneZ.Carteira.Infra.Data.Repositorios;
using OneZ.SharedKernel.Diagnostico;
using OneZ.SharedKernel.Modulos;

namespace OneZ.Carteira.Infra.CrossCutting.Ioc;

public static class RegistroDoModuloCarteira
{
    /// <summary>
    /// Registra o módulo Carteira no host. Ver <c>RegistroDoModuloCore.AdicionarModuloCore</c>.
    /// </summary>
    /// <remarks>
    /// Recebe <see cref="IConfiguration"/> além da conexão — é o primeiro módulo com integração
    /// externa, e o provedor de cotação precisa de URL, token e timeout. Os outros dois módulos
    /// só falam com o próprio banco e por isso a conexão lhes basta.
    /// </remarks>
    public static IServiceCollection AdicionarModuloCarteira(
        this IServiceCollection servicos,
        string conexao,
        IConfiguration configuracao)
    {
        servicos.AddDbContext<CarteiraDbContext>(opcoes =>
            opcoes.UseNpgsql(conexao, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__historico_migracoes", CarteiraDbContext.Schema);
                npgsql.MigrationsAssembly(typeof(CarteiraDbContext).Assembly.FullName);
            }));

        servicos.AddScoped<IDiagnosticoDoModulo, DiagnosticoDaCarteira>();

        // Manifesto do módulo: é assim que o Core descobre o catálogo, as permissões e os dados
        // iniciais do Carteira sem referenciar este assembly.
        servicos.AddScoped<IModuloDaPlataforma, ManifestoDaCarteira>();

        servicos.AddScoped<IRepositorioDeCarteiras, RepositorioDeCarteiras>();
        servicos.AddScoped<IRepositorioDeAtivos, RepositorioDeAtivos>();
        servicos.AddScoped<IRepositorioDeMovimentacoes, RepositorioDeMovimentacoes>();
        servicos.AddScoped<IRepositorioDeAlocacoesIdeais, RepositorioDeAlocacoesIdeais>();
        servicos.AddScoped<IUnidadeDeTrabalhoCarteira, UnidadeDeTrabalhoCarteira>();

        // Fontes de preço. A fiação de HTTP fica no próprio projeto de integração — ver
        // RegistroDeCotacoes.
        servicos.AdicionarCotacoes(configuracao);

        // Casos de uso de OneZ.Carteira.Application.
        servicos.AddScoped<SeletorDeCarteira>();
        servicos.AddScoped<ServicoDeCarteiras>();
        servicos.AddScoped<ServicoDeAtivos>();
        servicos.AddScoped<ServicoDeMovimentacoes>();
        servicos.AddScoped<ServicoDeAlocacao>();
        servicos.AddScoped<ServicoDeCotacoes>();
        servicos.AddScoped<ServicoDoDashboardDaCarteira>();

        return servicos;
    }
}
