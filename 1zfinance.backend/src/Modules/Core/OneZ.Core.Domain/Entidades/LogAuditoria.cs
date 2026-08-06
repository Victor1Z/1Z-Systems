using OneZ.Core.Domain.Enums;
using OneZ.SharedKernel.Entidades;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.log_auditoria</c> — atende a regra 4 de [[05 - Modelo de Dados]] ("histórico de
/// alterações: valor/data/status anterior e novo, data da modificação, usuário responsável")
/// e o serviço de auditoria de [[01 - Arquitetura Modular]].
/// </summary>
/// <remarks>
/// É genérico de propósito: uma tabela de histórico por entidade financeira duplicaria o
/// mesmo esquema N vezes. <see cref="ValorAnterior"/> e <see cref="ValorPosterior"/> guardam
/// o diff serializado em JSON, não o registro inteiro.
/// </remarks>
public class LogAuditoria : EntidadeBase
{
    private LogAuditoria() { }

    /// <summary>Quem executou. Nulo em operação de sistema (job diário, geração de recorrência).</summary>
    public Guid? UsuarioId { get; private set; }

    public Usuario? Usuario { get; private set; }

    public string ModuloOrigem { get; private set; } = null!;

    /// <summary>Nome lógico da entidade afetada, ex. <c>Transacao</c>.</summary>
    public string Entidade { get; private set; } = null!;

    public Guid EntidadeId { get; private set; }

    public TipoOperacaoAuditoria Operacao { get; private set; }

    /// <summary>Estado anterior em JSON — só os campos que mudaram.</summary>
    public string? ValorAnterior { get; private set; }

    /// <summary>Estado posterior em JSON — só os campos que mudaram.</summary>
    public string? ValorPosterior { get; private set; }

    public string? EnderecoIp { get; private set; }

    public string? Dispositivo { get; private set; }

    public DateTimeOffset DataOperacao { get; private set; }

    public static LogAuditoria Registrar(
        Guid? usuarioId,
        string moduloOrigem,
        string entidade,
        Guid entidadeId,
        TipoOperacaoAuditoria operacao,
        string? valorAnterior,
        string? valorPosterior,
        string? enderecoIp,
        string? dispositivo,
        DateTimeOffset agora) => new()
        {
            UsuarioId = usuarioId,
            ModuloOrigem = moduloOrigem,
            Entidade = entidade,
            EntidadeId = entidadeId,
            Operacao = operacao,
            ValorAnterior = valorAnterior,
            ValorPosterior = valorPosterior,
            EnderecoIp = enderecoIp,
            Dispositivo = dispositivo,
            DataOperacao = agora,
        };
}
