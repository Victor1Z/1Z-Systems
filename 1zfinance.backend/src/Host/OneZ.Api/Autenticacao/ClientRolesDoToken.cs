using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace OneZ.Api.Autenticacao;

/// <summary>
/// Achata as <i>client roles</i> do Keycloak em claims <c>permissao</c> de valor único, no
/// momento em que o token é validado.
/// </summary>
/// <remarks>
/// O Keycloak entrega as roles num único claim <c>resource_access</c>, cujo valor é um objeto
/// JSON aninhado:
///
/// <code>
/// { "finance": { "roles": ["transacao.editar", …] }, "account": { "roles": […] } }
/// </code>
///
/// Como claim, isso é uma string só — inútil para <c>User.HasClaim</c> ou para uma política de
/// autorização. Traduzir uma vez, na validação, custa um parse por requisição e deixa o resto da
/// aplicação lendo permissão como sempre leu: uma lista de códigos
/// <c>&lt;modulo&gt;.&lt;entidade&gt;.&lt;acao&gt;</c>.
///
/// A concatenação <c>client + "." + role</c> é o que reconstrói exatamente o vocabulário anterior
/// — <c>finance</c> + <c>transacao.editar</c> devolve <c>finance.transacao.editar</c>, o mesmo
/// código que estava em <c>core.permissao</c>.
/// </remarks>
public static class ClientRolesDoToken
{
    /// <summary>Nome do claim achatado. Consumido por <see cref="PermissoesDaRequisicao"/>.</summary>
    public const string TipoDeClaim = "permissao";

    private const string ClaimDeOrigem = "resource_access";

    public static Task AchatarAsync(TokenValidatedContext contexto)
    {
        if (contexto.Principal?.Identity is not ClaimsIdentity identidade)
        {
            return Task.CompletedTask;
        }

        var bruto = identidade.FindFirst(ClaimDeOrigem)?.Value;

        if (string.IsNullOrWhiteSpace(bruto))
        {
            return Task.CompletedTask;
        }

        // Token malformado é problema de quem o emitiu, não motivo para derrubar a requisição com
        // 500: sem permissão achatada o usuário segue autenticado e simplesmente não vê botão
        // nenhum, que é o modo de falhar seguro.
        try
        {
            using var documento = JsonDocument.Parse(bruto);

            foreach (var client in documento.RootElement.EnumerateObject())
            {
                if (!client.Value.TryGetProperty("roles", out var roles) ||
                    roles.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var role in roles.EnumerateArray())
                {
                    if (role.GetString() is { Length: > 0 } nome)
                    {
                        identidade.AddClaim(new Claim(TipoDeClaim, $"{client.Name}.{nome}"));
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Sem permissão nenhuma — ver comentário acima.
        }

        return Task.CompletedTask;
    }
}
