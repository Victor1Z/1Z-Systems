using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace OneZ.Api.Autenticacao;

/// <summary>
/// Achata as <i>realm roles</i> do Keycloak em claims <c>perfil</c> de valor único, no momento em
/// que o token é validado.
/// </summary>
/// <remarks>
/// O Keycloak entrega as realm roles num único claim <c>realm_access</c>, cujo valor é um objeto
/// JSON:
///
/// <code>
/// { "roles": ["acesso-basico", "offline_access"] }
/// </code>
///
/// Como claim, isso é uma string só — inútil para <c>User.HasClaim</c> ou para uma política de
/// autorização. Traduzir uma vez, na validação, custa um parse por requisição e deixa o resto da
/// aplicação lendo perfil como uma lista de nomes.
///
/// <b>Por que realm role e não <c>resource_access</c>:</b> a role agora é o perfil de quem usa o
/// sistema, não a funcionalidade. Perfil descreve a pessoa e vale igual em todos os módulos —
/// ver <c>PerfisDeAcesso</c>. Quem traduz perfil em funcionalidade é o catálogo de cada módulo,
/// não o token.
///
/// Roles embutidas do Keycloak (<c>offline_access</c>, <c>uma_authorization</c>,
/// <c>default-roles-*</c>) entram na lista e simplesmente não casam com perfil nenhum do catálogo
/// — nada precisa filtrá-las aqui.
/// </remarks>
public static class PerfisDoToken
{
    /// <summary>Nome do claim achatado. Consumido por <see cref="PerfisDaRequisicao"/>.</summary>
    public const string TipoDeClaim = "perfil";

    private const string ClaimDeOrigem = "realm_access";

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
        // 500: sem perfil achatado o usuário segue autenticado e simplesmente não vê botão nenhum,
        // que é o modo de falhar seguro.
        try
        {
            using var documento = JsonDocument.Parse(bruto);

            if (!documento.RootElement.TryGetProperty("roles", out var roles) ||
                roles.ValueKind != JsonValueKind.Array)
            {
                return Task.CompletedTask;
            }

            foreach (var role in roles.EnumerateArray())
            {
                if (role.GetString() is { Length: > 0 } nome)
                {
                    identidade.AddClaim(new Claim(TipoDeClaim, nome));
                }
            }
        }
        catch (JsonException)
        {
            // Sem perfil nenhum — ver comentário acima.
        }

        return Task.CompletedTask;
    }
}
