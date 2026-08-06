namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.papel_permissao</c> — N:N entre <see cref="Papel"/> e <see cref="Permissao"/>.
/// Chave primária composta, sem Id próprio.
/// </summary>
public class PapelPermissao
{
    private PapelPermissao() { }

    public Guid PapelId { get; private set; }

    public Papel Papel { get; private set; } = null!;

    public Guid PermissaoId { get; private set; }

    public Permissao Permissao { get; private set; } = null!;

    public static PapelPermissao Criar(Guid papelId, Guid permissaoId) => new()
    {
        PapelId = papelId,
        PermissaoId = permissaoId,
    };
}
