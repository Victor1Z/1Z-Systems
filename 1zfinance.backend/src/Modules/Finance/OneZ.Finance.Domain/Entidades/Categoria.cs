using OneZ.Finance.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.categoria</c> — hierarquia de um nível ou mais via <see cref="CategoriaPaiId"/>
/// (Alimentação → Supermercado, Restaurante, Delivery).
/// </summary>
/// <remarks>
/// Não existe <c>LimiteMensal</c> aqui: o limite é por categoria <b>e por mês</b>, então vive em
/// <see cref="Orcamento"/> (divergência C-03 da Análise Crítica, resolvida a favor do orçamento).
/// </remarks>
public class Categoria : EntidadeBase, IPertenceAoUsuario
{
    private readonly List<Categoria> _filhas = [];

    private Categoria() { }

    public Guid UsuarioId { get; private set; }

    public Guid? CategoriaPaiId { get; private set; }

    public Categoria? CategoriaPai { get; private set; }

    public IReadOnlyCollection<Categoria> Filhas => _filhas.AsReadOnly();

    public string Nome { get; private set; } = null!;

    public TipoCategoria TipoCategoria { get; private set; }

    /// <summary>Hexadecimal com <c>#</c>, ex. <c>#2a78d6</c>. Usada nos gráficos por categoria.</summary>
    public string? Cor { get; private set; }

    public string? Icone { get; private set; }

    public bool Ativa { get; private set; } = true;

    public static Categoria Criar(
        Guid usuarioId,
        string nome,
        TipoCategoria tipoCategoria,
        Guid? categoriaPaiId = null,
        string? cor = null,
        string? icone = null)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(nome), "O nome da categoria é obrigatório.");

        return new Categoria
        {
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            TipoCategoria = tipoCategoria,
            CategoriaPaiId = categoriaPaiId,
            Cor = cor,
            Icone = icone,
            Ativa = true,
        };
    }

    public void Atualizar(string nome, string? cor, string? icone)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(nome), "O nome da categoria é obrigatório.");

        Nome = nome.Trim();
        Cor = cor;
        Icone = icone;
    }

    /// <summary>
    /// Move a categoria na árvore. Impede que uma categoria vire filha de si mesma; ciclos mais
    /// longos (A → B → A) dependem de varrer a árvore e ficam na camada de aplicação, que tem
    /// acesso ao repositório.
    /// </summary>
    public void DefinirCategoriaPai(Guid? categoriaPaiId, TipoCategoria? tipoDaCategoriaPai)
    {
        ExcecaoDeDominio.Exigir(categoriaPaiId != Id, "Uma categoria não pode ser pai de si mesma.");

        if (categoriaPaiId is not null && tipoDaCategoriaPai is not null)
        {
            ExcecaoDeDominio.Exigir(
                tipoDaCategoriaPai == TipoCategoria,
                "Subcategoria precisa ter o mesmo tipo (receita/despesa) da categoria pai.");
        }

        CategoriaPaiId = categoriaPaiId;
    }

    public void Inativar() => Ativa = false;

    public void Reativar() => Ativa = true;

    /// <summary>
    /// Regra de integridade de [[01 - 1Z Finance — Conceitos Financeiros]]: categoria de receita
    /// não é usada em despesa. Transferência não tem categoria e por isso não é validada aqui.
    /// </summary>
    public bool AceitaTipoDeTransacao(TipoTransacao tipoTransacao) => tipoTransacao switch
    {
        TipoTransacao.Receita => TipoCategoria == TipoCategoria.Receita,
        TipoTransacao.Despesa => TipoCategoria == TipoCategoria.Despesa,
        _ => false,
    };
}
