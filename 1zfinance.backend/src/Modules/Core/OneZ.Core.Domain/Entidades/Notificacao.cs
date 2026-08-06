using OneZ.SharedKernel.Entidades;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.notificacao</c> — notificação interna. Alimentada por eventos publicados pelos
/// módulos: o Finance publica <c>ContaProximaDoVencimento</c> e não conhece o canal de envio.
/// </summary>
public class Notificacao : EntidadeBase, IPertenceAoUsuario
{
    private Notificacao() { }

    public Guid UsuarioId { get; private set; }

    public Usuario Usuario { get; private set; } = null!;

    /// <summary>Código do módulo que originou a notificação (<c>finance</c>, <c>tasks</c>, …).</summary>
    public string ModuloOrigem { get; private set; } = null!;

    /// <summary>
    /// Tipo definido pelo módulo de origem (<c>conta_vencendo</c>, <c>orcamento_no_limite</c>, …).
    /// Texto livre de propósito: o núcleo não conhece o vocabulário de cada módulo.
    /// </summary>
    public string Tipo { get; private set; } = null!;

    public string Titulo { get; private set; } = null!;

    public string Mensagem { get; private set; } = null!;

    /// <summary>Rota do frontend para onde a notificação leva. Ex.: <c>/finance/transacoes/{id}</c>.</summary>
    public string? Link { get; private set; }

    public bool Lida { get; private set; }

    public DateTimeOffset? DataLeitura { get; private set; }

    public DateTimeOffset DataCriacao { get; private set; }

    public static Notificacao Criar(
        Guid usuarioId,
        string moduloOrigem,
        string tipo,
        string titulo,
        string mensagem,
        string? link,
        DateTimeOffset agora) => new()
        {
            UsuarioId = usuarioId,
            ModuloOrigem = moduloOrigem,
            Tipo = tipo,
            Titulo = titulo,
            Mensagem = mensagem,
            Link = link,
            Lida = false,
            DataCriacao = agora,
        };

    public void MarcarComoLida(DateTimeOffset agora)
    {
        if (Lida)
        {
            return;
        }

        Lida = true;
        DataLeitura = agora;
    }
}
