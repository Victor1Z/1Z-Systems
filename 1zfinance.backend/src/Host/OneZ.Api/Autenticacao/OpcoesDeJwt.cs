using System.ComponentModel.DataAnnotations;

namespace OneZ.Api.Autenticacao;

/// <summary>
/// Seção <c>Jwt</c> da configuração.
/// </summary>
/// <remarks>
/// <see cref="Chave"/> é segredo e <b>não tem valor padrão</b>: a aplicação não sobe sem ela.
/// Um fallback embutido seria a chave usada em produção no dia em que a variável de ambiente
/// faltasse — e qualquer um com o código assinaria tokens válidos.
/// </remarks>
public sealed class OpcoesDeJwt
{
    public const string Secao = "Jwt";

    /// <summary>Segredo HMAC. Mínimo de 32 bytes, exigido pelo HS256.</summary>
    [Required(ErrorMessage = "Configure Jwt:Chave (em desenvolvimento) ou a variável Jwt__Chave.")]
    [MinLength(32, ErrorMessage = "Jwt:Chave precisa de pelo menos 32 caracteres para HS256.")]
    public string Chave { get; init; } = string.Empty;

    public string Emissor { get; init; } = "1z-systems";

    public string Audiencia { get; init; } = "1z-systems-app";

    /// <summary>
    /// Access token curto de propósito: ele não é revogável, e a revogação de verdade acontece
    /// na sessão (refresh). Quinze minutos é o intervalo em que um token roubado ainda serve.
    /// </summary>
    [Range(1, 120)]
    public int MinutosDeAcesso { get; init; } = 15;

    /// <summary>Validade da sessão em <c>core.sessao</c> — é o que mantém o usuário logado entre visitas.</summary>
    [Range(1, 365)]
    public int DiasDeRefresh { get; init; } = 30;
}
