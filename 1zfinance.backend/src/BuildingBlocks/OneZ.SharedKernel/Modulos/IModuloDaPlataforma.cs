namespace OneZ.SharedKernel.Modulos;

/// <summary>
/// Manifesto que um módulo publica para o núcleo — contraparte exata do
/// <c>DefinicaoModulo</c> do frontend (<c>src/core/modules/tipos.ts</c>).
/// </summary>
/// <remarks>
/// É o mecanismo que mantém o princípio arquitetural nº 1 de pé no cadastro de usuário:
/// o Core precisa registrar o módulo em <c>core.modulo</c>, semear <c>core.permissao</c> e
/// dar ao novo usuário os dados iniciais de cada módulo — mas <b>não pode</b> referenciar
/// o assembly de nenhum deles.
///
/// Mesma ideia do <c>IDiagnosticoDoModulo</c>: o Core injeta
/// <c>IEnumerable&lt;IModuloDaPlataforma&gt;</c> e um módulo novo entra no catálogo sem que
/// uma linha do núcleo mude.
/// </remarks>
public interface IModuloDaPlataforma
{
    /// <summary>Código estável, igual ao <c>CodigoModulo</c> do frontend. Ex.: <c>finance</c>.</summary>
    string Codigo { get; }

    string Nome { get; }

    string Descricao { get; }

    string Versao { get; }

    /// <summary>
    /// Funcionalidades do módulo e o perfil de acesso que abre cada uma.
    /// </summary>
    /// <remarks>
    /// O realm concede <b>perfil</b>; é esta lista que traduz perfil em funcionalidade. Por isso
    /// funcionalidade nova entra aqui e o Keycloak não muda — ver <see cref="PermissaoDoModulo"/>.
    /// </remarks>
    IReadOnlyCollection<PermissaoDoModulo> Permissoes { get; }

    /// <summary>
    /// Cria os dados iniciais do módulo para um usuário recém-cadastrado (no Finance:
    /// as categorias padrão). Precisa ser <b>idempotente</b> — chamado de novo, não duplica.
    /// </summary>
    Task PrepararUsuarioAsync(Guid usuarioId, CancellationToken cancelamento = default);
}
