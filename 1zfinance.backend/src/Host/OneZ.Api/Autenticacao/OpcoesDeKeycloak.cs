using System.ComponentModel.DataAnnotations;

namespace OneZ.Api.Autenticacao;

/// <summary>
/// Seção <c>Keycloak</c> da configuração.
/// </summary>
/// <remarks>
/// Não há segredo aqui, e essa é a diferença em relação ao <c>Jwt:Chave</c> que esta classe
/// substituiu: a API valida assinatura com a chave <b>pública</b> do realm, buscada no JWKS. Não
/// existe mais chave simétrica compartilhada para vazar — quem assina é só o Keycloak.
///
/// O que continua valendo do desenho anterior: a aplicação não sobe com configuração incompleta
/// (<c>.ValidateOnStart()</c> no <c>Program.cs</c>). Descobrir um <c>Authority</c> errado no
/// primeiro login seria descobrir tarde.
/// </remarks>
public sealed class OpcoesDeKeycloak
{
    public const string Secao = "Keycloak";

    /// <summary>
    /// URL do realm, ex. <c>http://localhost:8080/realms/1z-systems</c>. É daqui que saem o
    /// documento de descoberta e o JWKS.
    /// </summary>
    /// <remarks>
    /// Precisa ser <b>exatamente</b> a URL que o navegador usa para falar com o Keycloak: o
    /// <c>iss</c> do token é montado a partir dela, e a validação de emissor compara string com
    /// string. <c>localhost</c> aqui e <c>127.0.0.1</c> no frontend derruba todo token.
    /// </remarks>
    [Required(ErrorMessage = "Configure Keycloak:Authority (ou a variável Keycloak__Authority).")]
    [Url(ErrorMessage = "Keycloak:Authority precisa ser uma URL absoluta do realm.")]
    public string Authority { get; init; } = string.Empty;

    /// <summary>
    /// Audiência esperada no token — o <c>clientId</c> da API no realm.
    /// </summary>
    /// <remarks>
    /// Ela só aparece no token porque o client do frontend tem um <i>audience mapper</i>
    /// apontando para cá (ver o export do realm). Sem o mapper, o Keycloak emitiria apenas
    /// <c>account</c> em <c>aud</c> e todo token seria recusado.
    /// </remarks>
    [Required(ErrorMessage = "Configure Keycloak:Audiencia.")]
    public string Audiencia { get; init; } = "onez-api";

    /// <summary>
    /// Exigir HTTPS ao buscar o documento de descoberta. Só deve ser <c>false</c> em
    /// desenvolvimento, onde o Keycloak sobe em <c>start-dev</c> sem certificado.
    /// </summary>
    public bool ExigirMetadadosHttps { get; init; } = true;
}
