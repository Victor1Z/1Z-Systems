using OneZ.SharedKernel.Entidades;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.usuario_modulo</c> — quais módulos cada usuário ativou (princípio arquitetural nº 10).
/// Módulo inativo não aparece no menu nem tem rotas montadas no frontend.
/// </summary>
public class UsuarioModulo : EntidadeBase, IPertenceAoUsuario
{
    private UsuarioModulo() { }

    public Guid UsuarioId { get; private set; }

    public Usuario Usuario { get; private set; } = null!;

    public Guid ModuloId { get; private set; }

    public Modulo Modulo { get; private set; } = null!;

    public bool Ativo { get; private set; }

    /// <summary>Configuração específica do módulo para este usuário. <c>jsonb</c> no Postgres.</summary>
    public string? ConfiguracoesJson { get; private set; }

    public DateTimeOffset DataAtivacao { get; private set; }

    public DateTimeOffset? DataDesativacao { get; private set; }

    public static UsuarioModulo Ativar(Guid usuarioId, Guid moduloId, DateTimeOffset agora) => new()
    {
        UsuarioId = usuarioId,
        ModuloId = moduloId,
        Ativo = true,
        DataAtivacao = agora,
    };

    public void Desativar(DateTimeOffset agora)
    {
        Ativo = false;
        DataDesativacao = agora;
    }

    public void Reativar(DateTimeOffset agora)
    {
        Ativo = true;
        DataAtivacao = agora;
        DataDesativacao = null;
    }

    public void DefinirConfiguracoes(string? json) => ConfiguracoesJson = json;
}
