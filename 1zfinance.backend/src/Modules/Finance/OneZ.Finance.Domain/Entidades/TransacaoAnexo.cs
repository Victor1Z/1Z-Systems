namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.transacao_anexo</c> — N:N entre <see cref="Transacao"/> e <c>core.arquivo</c>.
/// </summary>
/// <remarks>
/// O arquivo em si pertence ao serviço compartilhado de arquivos do núcleo; o Finance guarda
/// apenas o vínculo. Por isso <see cref="ArquivoId"/> é um <c>Guid</c> solto do lado do domínio
/// (o módulo não referencia o assembly do Core), mas continua sendo FK real no banco — os dois
/// schemas vivem no mesmo PostgreSQL e a integridade referencial não deve depender de código.
/// </remarks>
public class TransacaoAnexo
{
    private TransacaoAnexo() { }

    public Guid TransacaoId { get; private set; }

    public Transacao Transacao { get; private set; } = null!;

    /// <summary>Aponta para <c>core.arquivo.id</c>.</summary>
    public Guid ArquivoId { get; private set; }

    public DateTimeOffset DataVinculo { get; private set; }

    public static TransacaoAnexo Criar(Guid transacaoId, Guid arquivoId, DateTimeOffset agora) => new()
    {
        TransacaoId = transacaoId,
        ArquivoId = arquivoId,
        DataVinculo = agora,
    };
}
