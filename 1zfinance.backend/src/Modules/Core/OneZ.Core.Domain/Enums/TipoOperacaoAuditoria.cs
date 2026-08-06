namespace OneZ.Core.Domain.Enums;

/// <summary>
/// Vocabulário do serviço de auditoria ([[01 - Arquitetura Modular]] §Serviços compartilhados).
/// Os valores não estão enumerados em nenhuma nota do vault — proposta inicial, ver README §Lacunas.
/// </summary>
public enum TipoOperacaoAuditoria
{
    Criacao,
    Alteracao,
    Exclusao,
    Restauracao,
    Acesso,
}
