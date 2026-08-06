namespace OneZ.SharedKernel.Autenticacao;

/// <summary>
/// Usuário autenticado da requisição. Preenchido pelo middleware a partir do JWT.
/// </summary>
/// <remarks>
/// É o que alimenta o filtro global do EF Core. A regra dura de [[05 - Modelo de Dados]]
/// §Segurança: <i>"nunca deve ser possível acessar uma transação apenas informando um
/// identificador pertencente a outro usuário"</i> — e isso precisa ser garantido pelo filtro,
/// não pela lembrança do desenvolvedor em cada query.
///
/// <see cref="Id"/> nulo significa contexto sem usuário (job agendado, migration, seed).
/// Nesse caso o filtro não restringe — é responsabilidade de quem roda em background
/// saber o escopo do que está processando.
/// </remarks>
public interface IUsuarioAtual
{
    Guid? Id { get; }
}

/// <summary>Implementação para jobs e ferramentas de linha de comando: sem usuário.</summary>
public sealed class SemUsuarioAutenticado : IUsuarioAtual
{
    public Guid? Id => null;
}
