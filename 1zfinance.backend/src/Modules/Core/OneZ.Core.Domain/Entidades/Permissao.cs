using OneZ.SharedKernel.Entidades;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.permissao</c> — código no padrão <c>&lt;modulo&gt;.&lt;entidade&gt;.&lt;acao&gt;</c>,
/// ex. <c>finance.transacao.editar</c> ([[01 - Arquitetura Modular]] §Permissões).
/// </summary>
/// <remarks>
/// Existe na v1 mesmo com uso individual porque os cenários-alvo (conta familiar, acesso de
/// contador somente leitura) mudam o modelo de dados, não só a tela — retrofit depois sairia caro.
/// </remarks>
public class Permissao : EntidadeBase
{
    private Permissao() { }

    public string Codigo { get; private set; } = null!;

    /// <summary>Código do módulo dono da permissão.</summary>
    public string Modulo { get; private set; } = null!;

    public string? Descricao { get; private set; }

    public static Permissao Criar(string codigo, string modulo, string? descricao) => new()
    {
        Codigo = codigo,
        Modulo = modulo,
        Descricao = descricao,
    };
}
