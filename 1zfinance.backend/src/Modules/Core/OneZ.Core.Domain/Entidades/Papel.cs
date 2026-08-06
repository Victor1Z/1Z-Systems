using OneZ.SharedKernel.Entidades;

namespace OneZ.Core.Domain.Entidades;

/// <summary>
/// <c>core.papel</c> — conjunto nomeado de permissões (Proprietário, Contador, Somente leitura).
/// </summary>
public class Papel : EntidadeBase
{
    private readonly List<PapelPermissao> _permissoes = [];

    private Papel() { }

    public string Nome { get; private set; } = null!;

    public string? Descricao { get; private set; }

    /// <summary>Papel de sistema não pode ser editado nem removido pelo usuário.</summary>
    public bool DoSistema { get; private set; }

    public IReadOnlyCollection<PapelPermissao> Permissoes => _permissoes.AsReadOnly();

    public static Papel Criar(string nome, string? descricao, bool doSistema = false) => new()
    {
        Nome = nome,
        Descricao = descricao,
        DoSistema = doSistema,
    };
}
