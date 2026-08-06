using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OneZ.Core.Application.Abstracoes;
using OneZ.Core.Domain.Entidades;

namespace OneZ.Api.Autenticacao;

/// <summary>
/// Emite o access token (JWT HS256) e o refresh token opaco.
/// </summary>
/// <remarks>
/// <b>Os dois tokens são de naturezas diferentes, e é isso que explica o arquivo:</b>
///
/// O access token é auto-contido e <b>não revogável</b> — quem o tem, entra até expirar. Por isso
/// é curto e carrega apenas o que o servidor precisa para identificar o usuário.
///
/// O refresh token é <b>opaco</b>: 256 bits aleatórios, sem significado próprio. Ele vale porque
/// existe uma linha em <c>core.sessao</c>, e apagar essa linha o invalida na hora. É o que atende
/// à exigência de "sessões revogáveis" de [[02 - Stack Tecnológica]].
/// </remarks>
public sealed class EmissorDeTokensJwt(IOptions<OpcoesDeJwt> opcoes) : IEmissorDeTokens
{
    private readonly OpcoesDeJwt _opcoes = opcoes.Value;

    private static readonly JwtSecurityTokenHandler Manipulador = new();

    public TimeSpan ValidadeDoRefreshToken => TimeSpan.FromDays(_opcoes.DiasDeRefresh);

    public TokenDeAcesso EmitirAcesso(Usuario usuario)
    {
        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opcoes.Chave));
        var validade = TimeSpan.FromMinutes(_opcoes.MinutosDeAcesso);

        // `sub` é lido por UsuarioAtualDaRequisicao e alimenta o filtro global do EF Core. Um
        // token sem ele autenticaria sem isolar dado nenhum.
        var afirmacoes = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            new(JwtRegisteredClaimNames.Nome, usuario.Nome),
            new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString()),
        };

        var token = new JwtSecurityToken(
            issuer: _opcoes.Emissor,
            audience: _opcoes.Audiencia,
            claims: afirmacoes,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.Add(validade),
            signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));

        return new TokenDeAcesso(Manipulador.WriteToken(token), (int)validade.TotalSeconds);
    }

    /// <summary>Base64 URL-safe para o valor trafegar em cookie sem escape.</summary>
    public string GerarRefreshToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    public string HashDeRefreshToken(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}

/// <summary>
/// Nomes de claim escritos à mão em vez de <c>ClaimTypes.*</c>.
/// </summary>
/// <remarks>
/// <c>ClaimTypes.NameIdentifier</c> é uma URI do WS-Federation e produziria um JWT com claims de
/// nome gigante. O <c>JwtSecurityTokenHandler</c> mapeia <c>sub</c> para <c>NameIdentifier</c> na
/// leitura, e é assim que <see cref="UsuarioAtualDaRequisicao"/> encontra o id.
/// </remarks>
internal static class JwtRegisteredClaimNames
{
    public const string Sub = "sub";
    public const string Email = "email";
    public const string Nome = "name";
    public const string Jti = "jti";
}
