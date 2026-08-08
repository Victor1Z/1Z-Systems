namespace OneZ.SharedKernel.Autorizacao;

/// <summary>
/// Perfis de acesso do 1Z Systems — as <i>realm roles</i> que o Keycloak concede ao usuário.
/// </summary>
/// <remarks>
/// <b>A role deixou de ser a funcionalidade e passou a ser o perfil de quem usa.</b> Antes o realm
/// tinha uma client role por funcionalidade (<c>transacao.editar</c>, <c>conta.criar</c>, …), o que
/// obrigava a mexer no Keycloak a cada funcionalidade nova e transformava a tela de papéis numa
/// lista de dezenas de caixinhas. Agora o realm concede <b>perfil</b>, e é o catálogo de cada
/// módulo que diz quais funcionalidades cada perfil abre
/// (<see cref="Modulos.PermissaoDoModulo"/>).
///
/// Duas consequências práticas:
/// <list type="bullet">
///   <item>funcionalidade nova entra pelo manifesto do módulo, e o realm não muda;</item>
///   <item>perfil novo é uma decisão de produto — cria-se a constante aqui, a realm role no
///   <c>1z-systems-realm.json</c> e marcam-se as permissões que pertencem a ele.</item>
/// </list>
///
/// Perfil é <b>realm role</b>, não client role: ele descreve a pessoa, e a pessoa é a mesma em
/// todos os módulos. Client role continuaria amarrando o perfil a um módulo e exigiria repetir
/// <c>acesso-basico</c> em <c>finance</c>, <c>tasks</c>, <c>calendar</c>… — exatamente o
/// acoplamento que o princípio arquitetural nº 1 evita.
/// </remarks>
public static class PerfisDeAcesso
{
    /// <summary>
    /// Perfil de todo usuário do sistema hoje. Cobre o uso individual, que é o cenário da v1:
    /// o dono da conta faz tudo dentro dos módulos que ativou.
    /// </summary>
    public const string AcessoBasico = "acesso-basico";
}
