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
using OneZ.SharedKernel.Preferencias;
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

        // Segundo contrato publicado do núcleo: preferência por usuário. O 1Z Carteira guarda
        // aqui a carteira selecionada (C-06), sem conhecer core.preferencia_usuario.
        servicos.AddScoped<IPreferenciasDoUsuario, PreferenciasDoNucleo>();

        // Interfaces do Domain × implementações do Infra.Data. Este é o único projeto do
        // módulo que enxerga as duas pontas.
        servicos.AddScoped<IRepositorioDeUsuarios, RepositorioDeUsuarios>();
        servicos.AddScoped<IRepositorioDeModulos, RepositorioDeModulos>();
        servicos.AddScoped<IUnidadeDeTrabalhoCore, UnidadeDeTrabalhoCore>();

        servicos.AddScoped<SemeadorDoNucleo>();

        // Casos de uso de OneZ.Core.Application. Login, cadastro, renovação, logout e recuperação
        // de senha não estão mais aqui: são responsabilidade do Keycloak desde a troca do
        // provedor de identidade. O que sobrou do ciclo de vida do usuário é o provisionamento.
        servicos.AddScoped<ProvisionarUsuario>();
        servicos.AddScoped<ListarModulosDoUsuario>();
        servicos.AddScoped<AlternarModuloDoUsuario>();
        servicos.AddScoped<ListarPermissoesDoUsuario>();

        return servicos;
    }
}
