using OneZ.Core.Domain.Entidades;

namespace OneZ.Core.Domain.Repositorios;

/// <summary>
/// Contratos de persistência do Core, declarados no <b>Domain</b> e implementados em
/// <c>OneZ.Core.Infra.Data/Repositorios</c>.
/// </summary>
/// <remarks>
/// Ficam aqui, e não na <c>Application</c>, para que <c>Infra.Data</c> continue referenciando
/// apenas o <c>Domain</c> — é o que mantém a seta da cebola apontando para dentro. O projeto
/// <c>.Ioc</c> segue sendo o único lugar onde interface e implementação se encontram.
/// </remarks>
public interface IRepositorioDeUsuarios
{
    /// <param name="sub">Claim <c>sub</c> do Keycloak, que é a chave primária de <c>core.usuario</c>.</param>
    Task<bool> ExisteAsync(Guid sub, CancellationToken cancelamento = default);

    void Adicionar(Usuario usuario);
}

/// <param name="Modulo">Registro global do catálogo (<c>core.modulo</c>).</param>
/// <param name="Vinculo">Ativação deste usuário (<c>core.usuario_modulo</c>). Nulo = nunca ativou.</param>
public sealed record ModuloDoUsuario(Modulo Modulo, UsuarioModulo? Vinculo);

public interface IRepositorioDeModulos
{
    /// <summary>Catálogo cruzado com a ativação do usuário, numa consulta só.</summary>
    Task<IReadOnlyList<ModuloDoUsuario>> ListarParaUsuarioAsync(Guid usuarioId, CancellationToken cancelamento = default);

    Task<ModuloDoUsuario?> ObterPorCodigoParaUsuarioAsync(string codigo, Guid usuarioId, CancellationToken cancelamento = default);

    void AdicionarVinculo(UsuarioModulo vinculo);
}

/// <summary>
/// Commit da unidade de trabalho do módulo. Um caso de uso que toca dois repositórios
/// (o provisionamento cria a âncora do usuário <b>e</b> ativa os módulos dele) precisa de um
/// único <c>SaveChanges</c>, ou o segundo passo pode falhar deixando o primeiro persistido.
/// </summary>
public interface IUnidadeDeTrabalhoCore
{
    Task SalvarAsync(CancellationToken cancelamento = default);
}
