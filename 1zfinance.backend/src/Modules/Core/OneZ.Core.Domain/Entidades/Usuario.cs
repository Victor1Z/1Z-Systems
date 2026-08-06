using OneZ.Core.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.usuario</c> — dono de todos os dados da plataforma. Todo registro de módulo
/// referencia este Id, e o filtro global do EF Core usa ele para isolar as consultas.
/// </summary>
/// <remarks>
/// <c>MoedaPadrao</c> não existe: sem multimoeda no MVP (D-020).
/// </remarks>
public class Usuario : EntidadeBase
{
    private readonly List<PreferenciaUsuario> _preferencias = [];
    private readonly List<UsuarioModulo> _modulos = [];

    private Usuario() { }

    public string Nome { get; private set; } = null!;

    /// <summary>Normalizado para minúsculas — é a chave de login e tem índice único.</summary>
    public string Email { get; private set; } = null!;

    /// <summary>Hash da senha. A senha em claro nunca sai da camada de autenticação.</summary>
    public string SenhaHash { get; private set; } = null!;

    /// <summary>Identificador IANA, ex. <c>America/Sao_Paulo</c>. O job diário compara datas neste fuso.</summary>
    public string FusoHorario { get; private set; } = "America/Sao_Paulo";

    public string Idioma { get; private set; } = "pt-BR";

    public StatusUsuario Status { get; private set; }

    public DateTimeOffset DataCriacao { get; private set; }

    public DateTimeOffset? DataConfirmacaoEmail { get; private set; }

    public IReadOnlyCollection<PreferenciaUsuario> Preferencias => _preferencias.AsReadOnly();

    public IReadOnlyCollection<UsuarioModulo> Modulos => _modulos.AsReadOnly();

    public static Usuario Criar(string nome, string email, string senhaHash, string fusoHorario, DateTimeOffset agora)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(nome), "O nome é obrigatório.");
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(email), "O e-mail é obrigatório.");
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(senhaHash), "A senha é obrigatória.");

        return new Usuario
        {
            Nome = nome.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            SenhaHash = senhaHash,
            FusoHorario = fusoHorario,
            Status = StatusUsuario.PendenteConfirmacao,
            DataCriacao = agora,
        };
    }

    public void ConfirmarEmail(DateTimeOffset agora)
    {
        ExcecaoDeDominio.Exigir(
            Status == StatusUsuario.PendenteConfirmacao,
            "Só um cadastro pendente de confirmação pode ser confirmado.");

        Status = StatusUsuario.Ativo;
        DataConfirmacaoEmail = agora;
    }

    public void AlterarSenha(string novoHash)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(novoHash), "A senha é obrigatória.");
        SenhaHash = novoHash;
    }

    public void AtualizarPerfil(string nome, string fusoHorario, string idioma)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(nome), "O nome é obrigatório.");

        Nome = nome.Trim();
        FusoHorario = fusoHorario;
        Idioma = idioma;
    }

    public void Bloquear() => Status = StatusUsuario.Bloqueado;

    public void Inativar() => Status = StatusUsuario.Inativo;

    public void Reativar()
    {
        ExcecaoDeDominio.Exigir(Status != StatusUsuario.Bloqueado, "Usuário bloqueado não é reativado por conta própria.");
        Status = StatusUsuario.Ativo;
    }

    public bool PodeAutenticar => Status == StatusUsuario.Ativo;
}
