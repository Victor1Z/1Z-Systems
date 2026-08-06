using OneZ.SharedKernel.Entidades;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.preferencia_usuario</c> — pares chave/valor de configuração do usuário
/// (tema, formato de data, canais de notificação). Modelo aberto de propósito: cada
/// módulo grava suas chaves sem precisar de migration.
/// </summary>
public class PreferenciaUsuario : EntidadeBase, IPertenceAoUsuario
{
    private PreferenciaUsuario() { }

    public Guid UsuarioId { get; private set; }

    public Usuario Usuario { get; private set; } = null!;

    /// <summary>Convenção: <c>&lt;modulo&gt;.&lt;chave&gt;</c>, ex. <c>finance.mesInicialDashboard</c>.</summary>
    public string Chave { get; private set; } = null!;

    public string? Valor { get; private set; }

    public static PreferenciaUsuario Criar(Guid usuarioId, string chave, string? valor) => new()
    {
        UsuarioId = usuarioId,
        Chave = chave,
        Valor = valor,
    };

    public void Definir(string? valor) => Valor = valor;
}
