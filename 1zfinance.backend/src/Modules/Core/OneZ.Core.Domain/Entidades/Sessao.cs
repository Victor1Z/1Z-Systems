using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.sessao</c> — refresh token emitido no login. Existe porque
/// [[02 - Stack Tecnológica]] §Autenticação exige **sessões revogáveis**: um JWT de acesso
/// não pode ser invalidado antes de expirar, então a revogação acontece aqui.
/// </summary>
/// <remarks>
/// Guarda o <b>hash</b> do refresh token, nunca o token em claro — vazamento do banco não
/// deve virar sequestro de sessão. O token viaja em cookie <c>HttpOnly</c>.
/// </remarks>
public class Sessao : EntidadeBase, IPertenceAoUsuario
{
    private Sessao() { }

    public Guid UsuarioId { get; private set; }

    public Usuario Usuario { get; private set; } = null!;

    public string RefreshTokenHash { get; private set; } = null!;

    public DateTimeOffset DataCriacao { get; private set; }

    public DateTimeOffset DataExpiracao { get; private set; }

    public DateTimeOffset? DataRevogacao { get; private set; }

    /// <summary>Preenchido na rotação: aponta para a sessão que substituiu esta.</summary>
    public Guid? SubstituidaPorSessaoId { get; private set; }

    public string? EnderecoIp { get; private set; }

    public string? Dispositivo { get; private set; }

    public bool Ativa => DataRevogacao is null;

    public static Sessao Abrir(
        Guid usuarioId,
        string refreshTokenHash,
        DateTimeOffset agora,
        TimeSpan validade,
        string? enderecoIp,
        string? dispositivo) => new()
        {
            UsuarioId = usuarioId,
            RefreshTokenHash = refreshTokenHash,
            DataCriacao = agora,
            DataExpiracao = agora.Add(validade),
            EnderecoIp = enderecoIp,
            Dispositivo = dispositivo,
        };

    public bool EstaValida(DateTimeOffset agora) => Ativa && DataExpiracao > agora;

    public void Revogar(DateTimeOffset agora, Guid? substituidaPorSessaoId = null)
    {
        if (!Ativa)
        {
            return;
        }

        DataRevogacao = agora;
        SubstituidaPorSessaoId = substituidaPorSessaoId;
    }

    /// <summary>
    /// Rotação do refresh token: a sessão atual é revogada apontando para a nova.
    /// Reuso de um token já rotacionado é sinal de roubo e deve derrubar a cadeia inteira.
    /// </summary>
    public Sessao Rotacionar(string novoRefreshTokenHash, DateTimeOffset agora, TimeSpan validade)
    {
        ExcecaoDeDominio.Exigir(EstaValida(agora), "Sessão expirada ou revogada não pode ser rotacionada.");

        var nova = Abrir(UsuarioId, novoRefreshTokenHash, agora, validade, EnderecoIp, Dispositivo);
        Revogar(agora, nova.Id);

        return nova;
    }
}
