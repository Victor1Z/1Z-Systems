using System.Security.Claims;
using OneZ.SharedKernel.Autenticacao;

namespace OneZ.Api.Autenticacao;

/// <summary>
/// Lê o usuário autenticado da claim <c>sub</c> do token do Keycloak. É o que alimenta os filtros
/// globais dos <c>DbContext</c> e, com eles, o isolamento de dados entre usuários.
/// </summary>
/// <remarks>
/// O <c>sub</c> do Keycloak é um UUID, e é usado <b>direto</b> como identificador do usuário na
/// plataforma — sem tabela de vínculo e sem tradução. Por isso <see cref="IUsuarioAtual.Id"/>
/// continua sendo <c>Guid</c> e nenhuma FK precisou mudar.
///
/// A leitura é só de <c>sub</c>: o <c>MapInboundClaims = false</c> do <c>Program.cs</c> desliga a
/// tradução do .NET que renomearia a claim para <c>ClaimTypes.NameIdentifier</c>. Sem esse
/// desligamento, o nome do claim dependeria de configuração de framework — e o token diz
/// <c>sub</c>, que é o que o OIDC especifica.
///
/// Fora de uma requisição HTTP (job agendado, seed) devolve <c>null</c> e os filtros ficam inertes.
/// </remarks>
public sealed class UsuarioAtualDaRequisicao(IHttpContextAccessor acessor) : IUsuarioAtual
{
    public Guid? Id
    {
        get
        {
            var identificador = acessor.HttpContext?.User.FindFirstValue("sub");

            return Guid.TryParse(identificador, out var id) ? id : null;
        }
    }
}
