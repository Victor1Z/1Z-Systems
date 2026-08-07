namespace OneZ.Core.Application.Abstracoes;

/// <summary>
/// Permissões que o portador do token apresentou. Interface aqui, implementação no host
/// (<c>OneZ.Api/Autenticacao</c>): de onde os códigos vêm — <c>resource_access</c> de um JWT do
/// Keycloak, hoje — é decisão de infraestrutura, e a camada de aplicação não deve travá-la.
/// </summary>
/// <remarks>
/// Os códigos chegam já no padrão <c>&lt;modulo&gt;.&lt;entidade&gt;.&lt;acao&gt;</c>
/// (ex. <c>finance.transacao.editar</c>), que é o mesmo vocabulário de antes: o nome do client no
/// realm é o <c>&lt;modulo&gt;</c> e o nome da role é o <c>&lt;entidade&gt;.&lt;acao&gt;</c>.
///
/// Fora de uma requisição HTTP (job agendado, seed) devolve vazio.
/// </remarks>
public interface IPermissoesDoUsuario
{
    IReadOnlyCollection<string> Codigos { get; }
}

/// <summary>Implementação para jobs e ferramentas de linha de comando: sem token, sem permissão.</summary>
public sealed class SemPermissoes : IPermissoesDoUsuario
{
    public IReadOnlyCollection<string> Codigos => [];
}
