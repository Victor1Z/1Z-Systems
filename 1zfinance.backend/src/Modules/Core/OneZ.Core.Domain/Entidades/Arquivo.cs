using OneZ.SharedKernel.Entidades;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.arquivo</c> — serviço de arquivos compartilhado. Um anexo de transação vive aqui,
/// não numa tabela do Finance: o Finance só guarda o vínculo em <c>finance.transacao_anexo</c>.
/// </summary>
public class Arquivo : EntidadeBase, IPertenceAoUsuario
{
    private Arquivo() { }

    public Guid UsuarioId { get; private set; }

    public Usuario Usuario { get; private set; } = null!;

    public string ModuloOrigem { get; private set; } = null!;

    /// <summary>Nome lógico da entidade dona (<c>Transacao</c>, <c>Documento</c>). Referência fraca, sem FK.</summary>
    public string? EntidadeOrigem { get; private set; }

    public Guid? EntidadeId { get; private set; }

    public string NomeOriginal { get; private set; } = null!;

    /// <summary>MIME type, ex. <c>application/pdf</c>.</summary>
    public string TipoConteudo { get; private set; } = null!;

    /// <summary>Tamanho em bytes.</summary>
    public long Tamanho { get; private set; }

    /// <summary>Chave no storage (caminho local hoje, objeto S3-compatível depois).</summary>
    public string LocalArmazenamento { get; private set; } = null!;

    public DateTimeOffset DataCriacao { get; private set; }

    public static Arquivo Criar(
        Guid usuarioId,
        string moduloOrigem,
        string nomeOriginal,
        string tipoConteudo,
        long tamanho,
        string localArmazenamento,
        DateTimeOffset agora) => new()
        {
            UsuarioId = usuarioId,
            ModuloOrigem = moduloOrigem,
            NomeOriginal = nomeOriginal,
            TipoConteudo = tipoConteudo,
            Tamanho = tamanho,
            LocalArmazenamento = localArmazenamento,
            DataCriacao = agora,
        };

    public void VincularA(string entidadeOrigem, Guid entidadeId)
    {
        EntidadeOrigem = entidadeOrigem;
        EntidadeId = entidadeId;
    }
}
