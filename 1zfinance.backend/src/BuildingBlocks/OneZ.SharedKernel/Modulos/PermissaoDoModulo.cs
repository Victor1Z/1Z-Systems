using OneZ.SharedKernel.Autorizacao;

namespace OneZ.SharedKernel.Modulos;

/// <summary>
/// Uma funcionalidade que o módulo publica e o perfil de acesso que a abre.
/// </summary>
/// <param name="Codigo">Código no padrão <c>&lt;modulo&gt;.&lt;entidade&gt;.&lt;acao&gt;</c>. Ex.: <c>finance.transacao.editar</c>.</param>
/// <param name="Perfil">Realm role que concede este código. Ver <see cref="PerfisDeAcesso"/>.</param>
/// <remarks>
/// É aqui que mora o mapa perfil → funcionalidade, e é de propósito que ele viva no <b>módulo</b>
/// e não no realm: quem sabe que existe "importar extrato" é o Finance, e o Keycloak não deveria
/// precisar aprender o vocabulário de cada módulo para conceder acesso.
/// </remarks>
public sealed record PermissaoDoModulo(string Codigo, string Perfil)
{
    /// <summary>
    /// Funcionalidade de <see cref="PerfisDeAcesso.AcessoBasico"/> — o caso comum.
    /// </summary>
    /// <remarks>
    /// Enquanto não houver decisão em contrário, funcionalidade nova entra por aqui. Uma que
    /// precise de perfil próprio se declara com o construtor, nomeando o perfil.
    /// </remarks>
    public static PermissaoDoModulo Basica(string codigo) => new(codigo, PerfisDeAcesso.AcessoBasico);
}
