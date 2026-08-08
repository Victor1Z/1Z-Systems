namespace OneZ.Core.Application.Abstracoes;

/// <summary>
/// Perfis de acesso que o portador do token apresentou. Interface aqui, implementação no host
/// (<c>OneZ.Api/Autenticacao</c>): de onde os perfis vêm — <c>realm_access</c> de um JWT do
/// Keycloak, hoje — é decisão de infraestrutura, e a camada de aplicação não deve travá-la.
/// </summary>
/// <remarks>
/// São nomes de perfil (<c>acesso-basico</c>), não códigos de funcionalidade. Quem traduz um no
/// outro é o catálogo dos módulos, em <c>ListarPermissoesDoUsuario</c>.
///
/// Fora de uma requisição HTTP (job agendado, seed) devolve vazio.
/// </remarks>
public interface IPerfisDoUsuario
{
    IReadOnlyCollection<string> Perfis { get; }
}

/// <summary>Implementação para jobs e ferramentas de linha de comando: sem token, sem perfil.</summary>
public sealed class SemPerfis : IPerfisDoUsuario
{
    public IReadOnlyCollection<string> Perfis => [];
}
