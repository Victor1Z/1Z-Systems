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
    Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken cancelamento = default);

    /// <summary>Busca por e-mail normalizado. <see cref="Usuario"/> não tem filtro global justamente por isto: o login acontece antes de haver usuário autenticado.</summary>
    Task<Usuario?> ObterPorEmailAsync(string email, CancellationToken cancelamento = default);

    Task<bool> ExisteComEmailAsync(string email, CancellationToken cancelamento = default);

    void Adicionar(Usuario usuario);
}

public interface IRepositorioDeSessoes
{
    /// <summary>
    /// Localiza a sessão pelo <b>hash</b> do refresh token. O token em claro nunca é gravado.
    /// </summary>
    Task<Sessao?> ObterPorHashAsync(string refreshTokenHash, CancellationToken cancelamento = default);

    void Adicionar(Sessao sessao);

    /// <summary>Revoga toda sessão ativa do usuário — é o "sair de todos os dispositivos".</summary>
    Task RevogarTodasAsync(Guid usuarioId, DateTimeOffset agora, CancellationToken cancelamento = default);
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

    /// <summary>Códigos de permissão pertencentes aos módulos informados.</summary>
    Task<IReadOnlyList<string>> ListarPermissoesDeAsync(
        IReadOnlyCollection<string> codigosDeModulo,
        CancellationToken cancelamento = default);
}

/// <summary>
/// Commit da unidade de trabalho do módulo. Um caso de uso que toca dois repositórios
/// (cadastro cria usuário <b>e</b> abre sessão) precisa de um único <c>SaveChanges</c>,
/// ou o segundo passo pode falhar deixando o primeiro persistido.
/// </summary>
public interface IUnidadeDeTrabalhoCore
{
    Task SalvarAsync(CancellationToken cancelamento = default);
}
