using OneZ.SharedKernel.Entidades;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.usuario_papel</c> — atribuição de papel a um usuário.
/// </summary>
/// <remarks>
/// Não consta no vault (as notas listam apenas <c>Permissao</c>, <c>Papel</c> e
/// <c>PapelPermissao</c>), mas sem esta tabela o modelo de permissões não fecha: existiria
/// papel definido e ninguém a quem atribuí-lo. Ver README §Acréscimos ao modelo documentado.
///
/// <see cref="ConcedidoPorUsuarioId"/> prepara o cenário de conta compartilhada: quando o
/// dono conceder acesso a um contador, é preciso saber quem concedeu.
/// </remarks>
public class UsuarioPapel : EntidadeBase, IPertenceAoUsuario
{
    private UsuarioPapel() { }

    public Guid UsuarioId { get; private set; }

    public Usuario Usuario { get; private set; } = null!;

    public Guid PapelId { get; private set; }

    public Papel Papel { get; private set; } = null!;

    public Guid? ConcedidoPorUsuarioId { get; private set; }

    public DateTimeOffset DataConcessao { get; private set; }

    public static UsuarioPapel Conceder(
        Guid usuarioId,
        Guid papelId,
        Guid? concedidoPorUsuarioId,
        DateTimeOffset agora) => new()
        {
            UsuarioId = usuarioId,
            PapelId = papelId,
            ConcedidoPorUsuarioId = concedidoPorUsuarioId,
            DataConcessao = agora,
        };
}
