using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.usuario</c> — âncora local do usuário do Keycloak. Todo registro de módulo referencia
/// este Id, e o filtro global do EF Core usa ele para isolar as consultas.
/// </summary>
/// <remarks>
/// <b><see cref="EntidadeBase.Id"/> é o <c>sub</c> do Keycloak</b>, não um Guid gerado aqui. É a
/// decisão que dispensa tabela de vínculo: o <c>sub</c> é um UUID, cabe no <c>Guid</c> que todas as
/// FKs da plataforma já usavam, e assim nenhuma chave estrangeira precisou mudar de tipo — a
/// origem do valor é que mudou.
///
/// <b>Não guarda nome, e-mail, senha nem status.</b> Esses dados vivem no Keycloak, que é o
/// sistema de identidade; duplicá-los aqui criaria duas versões da verdade e a obrigação de
/// sincronizá-las. Quem quiser o nome do usuário lê a claim do token, não esta tabela.
///
/// A linha nasce no primeiro acesso autenticado (<i>just-in-time provisioning</i>), não num
/// cadastro: quem cadastra é o Keycloak, e a API só descobre o usuário quando ele aparece com
/// um token válido.
/// </remarks>
public class Usuario : EntidadeBase
{
    private readonly List<PreferenciaUsuario> _preferencias = [];
    private readonly List<UsuarioModulo> _modulos = [];

    private Usuario() { }

    public DateTimeOffset DataCriacao { get; private set; }

    public IReadOnlyCollection<PreferenciaUsuario> Preferencias => _preferencias.AsReadOnly();

    public IReadOnlyCollection<UsuarioModulo> Modulos => _modulos.AsReadOnly();

    /// <param name="sub">Claim <c>sub</c> do token do Keycloak. Vira a chave primária, sem tradução.</param>
    public static Usuario DeSub(Guid sub, DateTimeOffset agora)
    {
        ExcecaoDeDominio.Exigir(sub != Guid.Empty, "O identificador do usuário no Keycloak é obrigatório.");

        return new Usuario
        {
            Id = sub,
            DataCriacao = agora,
        };
    }
}
