using System.Security.Claims;
using OneZ.SharedKernel.Autenticacao;

namespace OneZ.Api.Autenticacao;

/// <summary>
/// Lê o usuário autenticado da claim <c>sub</c> do JWT. É o que alimenta os filtros globais
/// dos <c>DbContext</c> e, com eles, o isolamento de dados entre usuários.
/// </summary>
/// <remarks>
/// Fora de uma requisição HTTP (job agendado, seed) devolve <c>null</c> e os filtros ficam inertes.
/// </remarks>
public sealed class UsuarioAtualDaRequisicao(IHttpContextAccessor acessor) : IUsuarioAtual
{
    public Guid? Id
    {
        get
        {
            var identificador =
                acessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? acessor.HttpContext?.User.FindFirstValue("sub");

            return Guid.TryParse(identificador, out var id) ? id : null;
        }
    }
}
