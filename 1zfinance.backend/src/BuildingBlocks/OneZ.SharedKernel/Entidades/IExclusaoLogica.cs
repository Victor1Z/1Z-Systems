namespace OneZ.SharedKernel.Entidades;

/// <summary>
/// Registro financeiro nunca é apagado fisicamente (D-015). Quem implementa esta
/// interface guarda o rastro completo da exclusão: quando, quem e por quê.
/// </summary>
public interface IExclusaoLogica
{
    bool Excluido { get; }
    DateTimeOffset? DataExclusao { get; }
    Guid? UsuarioResponsavelExclusaoId { get; }
    string? MotivoExclusao { get; }
}
