using OneZ.SharedKernel.Entidades;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.modulo</c> — catálogo dos módulos da plataforma (1Z Finance, 1Z Tasks, …).
/// O <see cref="Codigo"/> é o mesmo string do <c>CodigoModulo</c> do frontend
/// (<c>src/core/modules/tipos.ts</c>) e é ele que monta o menu dinâmico.
/// </summary>
public class Modulo : EntidadeBase
{
    private Modulo() { }

    /// <summary>Estável e imutável: <c>finance</c>, <c>tasks</c>, <c>calendar</c>, …</summary>
    public string Codigo { get; private set; } = null!;

    public string Nome { get; private set; } = null!;

    public string? Descricao { get; private set; }

    public string? Icone { get; private set; }

    /// <summary>Versão própria do módulo (<c>Finance 1.0.0</c>) — [[02 - Stack Tecnológica]] §Versionamento.</summary>
    public string Versao { get; private set; } = "0.1.0";

    /// <summary>Módulo existe e está funcional na instalação.</summary>
    public bool Ativo { get; private set; }

    /// <summary>Módulo pode ser ativado pelo usuário final (um módulo pode existir e estar em beta fechado).</summary>
    public bool DisponivelParaUsuarios { get; private set; }

    public static Modulo Criar(string codigo, string nome, string? descricao, string versao) => new()
    {
        Codigo = codigo,
        Nome = nome,
        Descricao = descricao,
        Versao = versao,
        Ativo = true,
        DisponivelParaUsuarios = true,
    };
}
