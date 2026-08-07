using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OneZ.Finance.Application.CasosDeUso;
using OneZ.Finance.Domain.Extratos;
using OneZ.Finance.Domain.Repositorios;
using OneZ.Finance.Infra.Data.Consultas;
using OneZ.Finance.Infra.Data.Diagnostico;
using OneZ.Finance.Infra.Data.Modulo;
using OneZ.Finance.Infra.Data.Persistencia;
using OneZ.Finance.Infra.Data.Repositorios;
using OneZ.SharedKernel.Diagnostico;
using OneZ.SharedKernel.Modulos;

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

        // Manifesto do módulo: é assim que o Core descobre o catálogo, as permissões e os dados
        // iniciais do Finance sem referenciar este assembly.
        servicos.AddScoped<IModuloDaPlataforma, ManifestoDoFinance>();

        servicos.AddScoped<IRepositorioDeContas, RepositorioDeContas>();
        servicos.AddScoped<IRepositorioDeCategorias, RepositorioDeCategorias>();
        servicos.AddScoped<IRepositorioDeTransacoes, RepositorioDeTransacoes>();
        servicos.AddScoped<IRepositorioDeRecorrencias, RepositorioDeRecorrencias>();
        servicos.AddScoped<IRepositorioDeParcelamentos, RepositorioDeParcelamentos>();
        servicos.AddScoped<IRepositorioDeImportacoes, RepositorioDeImportacoes>();
        servicos.AddScoped<IRepositorioDeRegrasDeImportacao, RepositorioDeRegrasDeImportacao>();
        servicos.AddScoped<IConsultasFinanceiras, ConsultasFinanceiras>();
        servicos.AddScoped<IUnidadeDeTrabalhoFinance, UnidadeDeTrabalhoFinance>();

        // Leitores de extrato: um por formato/banco. Suportar um banco novo é acrescentar uma
        // linha aqui — o roteador pergunta a todos quem reconhece o arquivo, e nem ele nem o
        // ServicoDeImportacao precisam mudar. Ver ILeitorDeExtrato.
        servicos.AddSingleton<ILeitorDeExtrato, LeitorOfxPadrao>();
        servicos.AddSingleton<RoteadorDeLeitoresDeExtrato>();

        // Casos de uso de OneZ.Finance.Application.
        servicos.AddScoped<ServicoDeContas>();
        servicos.AddScoped<ServicoDeCategorias>();
        servicos.AddScoped<ServicoDeTransacoes>();
        servicos.AddScoped<ServicoDeRecorrencias>();
        servicos.AddScoped<ServicoDeParcelamentos>();
        servicos.AddScoped<ServicoDoDashboard>();
        servicos.AddScoped<ServicoDeImportacao>();
        servicos.AddScoped<ServicoDeRegrasDeImportacao>();

        return servicos;
    }
}
