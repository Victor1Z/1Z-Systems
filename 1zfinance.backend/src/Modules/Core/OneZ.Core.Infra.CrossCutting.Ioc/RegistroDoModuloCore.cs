using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OneZ.Core.Application.CasosDeUso.Autenticacao;
using OneZ.Core.Application.CasosDeUso.Modulos;
using OneZ.Core.Application.CasosDeUso.Permissoes;
using OneZ.Core.Domain.Repositorios;
using OneZ.Core.Infra.Data.Diagnostico;
using OneZ.Core.Infra.Data.Persistencia;
using OneZ.Core.Infra.Data.Repositorios;
using OneZ.SharedKernel.Diagnostico;
using OneZ.SharedKernel.Tempo;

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

        // Contrato publicado do núcleo (D-007): o motor de recorrência do Finance consulta
        // core.feriado por aqui, sem referenciar o assembly nem a tabela do Core.
        servicos.AddScoped<ICalendarioDeFeriados, CalendarioDeFeriadosDoNucleo>();

        // Interfaces do Domain × implementações do Infra.Data. Este é o único projeto do
        // módulo que enxerga as duas pontas.
        servicos.AddScoped<IRepositorioDeUsuarios, RepositorioDeUsuarios>();
        servicos.AddScoped<IRepositorioDeSessoes, RepositorioDeSessoes>();
        servicos.AddScoped<IRepositorioDeModulos, RepositorioDeModulos>();
        servicos.AddScoped<IUnidadeDeTrabalhoCore, UnidadeDeTrabalhoCore>();

        servicos.AddScoped<SemeadorDoNucleo>();

        // Casos de uso de OneZ.Core.Application.
        servicos.AddScoped<AbridorDeSessao>();
        servicos.AddScoped<CadastrarUsuario>();
        servicos.AddScoped<AutenticarUsuario>();
        servicos.AddScoped<RenovarSessao>();
        servicos.AddScoped<EncerrarSessao>();
        servicos.AddScoped<ObterUsuarioAutenticado>();
        servicos.AddScoped<SolicitarRecuperacaoDeSenha>();
        servicos.AddScoped<ListarModulosDoUsuario>();
        servicos.AddScoped<AlternarModuloDoUsuario>();
        servicos.AddScoped<ListarPermissoesDoUsuario>();

        return servicos;
    }
}
