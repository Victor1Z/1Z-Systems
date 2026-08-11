using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;

namespace OneZ.Finance.Domain.Servicos;

/// <summary>
/// Aplica as regras de <c>MEMO</c> a uma linha de extrato, produzindo classificação e categoria
/// sugeridas — os passos "classificar" e "sugerir categoria" do fluxo do Campo 9.
/// </summary>
/// <remarks>
/// Lógica pura, sem banco e sem I/O: recebe as regras e as categorias já carregadas. É o que
/// torna o comportamento testável linha a linha, e é a peça de maior valor de teste desta
/// funcionalidade — o equivalente ao <c>MotorDeRecorrencia</c> no módulo.
///
/// <b>Regra de resolução de categoria.</b> Regra do usuário aponta para a linha de
/// <c>finance.categoria</c> por id; regra global aponta por <b>nome</b>, e o nome é resolvido
/// contra a árvore daquele usuário. Nome que não casa com categoria nenhuma deixa a linha sem
/// categoria em vez de escolher uma parecida — sugerir "Transporte" para um gasto de saúde é pior
/// do que não sugerir nada, porque a prévia existe para revisar, e o que já vem preenchido é
/// exatamente o que ninguém revisa.
/// </remarks>
public sealed class ClassificadorDeImportacao
{
    private readonly IReadOnlyList<RegraDeImportacao> _regras;
    private readonly IReadOnlyDictionary<string, Guid> _categoriasPorNome;

    /// <param name="regras">Regras globais e do usuário, misturadas — a precedência já as separa.</param>
    /// <param name="categoriasDoUsuario">Árvore do usuário, para resolver o nome das regras globais.</param>
    public ClassificadorDeImportacao(
        IEnumerable<RegraDeImportacao> regras,
        IEnumerable<Categoria> categoriasDoUsuario)
    {
        // Ordena uma vez, na construção: o classificador roda uma vez por linha do extrato, e
        // reordenar 70 vezes a mesma lista seria desperdício silencioso.
        _regras = [.. regras
            .Where(regra => regra.Ativa)
            .OrderByDescending(regra => regra.ChaveDePrecedencia.Escopo)
            .ThenByDescending(regra => regra.ChaveDePrecedencia.Prioridade)
            .ThenByDescending(regra => regra.ChaveDePrecedencia.Tamanho)];

        // Nome normalizado como chave: a regra global escreve "Alimentação" e a categoria do
        // usuário pode ter sido renomeada para "ALIMENTACAO" — as duas têm de casar.
        var indice = new Dictionary<string, Guid>(StringComparer.Ordinal);

        foreach (var categoria in categoriasDoUsuario.Where(categoria => categoria.Ativa))
        {
            // A primeira vence: subcategoria homônima de outra árvore não sobrescreve a original.
            indice.TryAdd(NormalizadorDeTexto.Normalizar(categoria.Nome), categoria.Id);
        }

        _categoriasPorNome = indice;
    }

    /// <summary>
    /// Classifica o item <b>no lugar</b>, aplicando a primeira regra que casar.
    /// </summary>
    /// <remarks>
    /// Nenhuma regra casou? O item mantém o que veio do banco — crédito é receita, débito é
    /// despesa (Campo 7) — e fica sem categoria, para o usuário resolver na prévia.
    ///
    /// A regra vencedora pode <b>reclassificar a direção do negócio, nunca a do dinheiro</b>: uma
    /// regra de transferência aplicada a um débito produz <c>TransferenciaSaida</c>, e aplicada a
    /// um crédito produz <c>TransferenciaEntrada</c>. É o <see cref="ItemDeImportacao.TipoTransacao"/>
    /// que faz essa combinação — aqui só se decide a natureza.
    /// </remarks>
    public void Classificar(ItemDeImportacao item)
    {
        var regra = _regras.FirstOrDefault(regra => regra.Casa(item.MemoNormalizado));

        if (regra is null)
        {
            return;
        }

        // Uma regra de despesa que casa um crédito é engano de padrão, não uma receita virando
        // despesa: a direção do extrato manda. Só a transferência atravessa as duas direções,
        // porque ela existe nas duas pontas por definição (D-017).
        if (regra.Classificacao != ClassificacaoDeImportacao.TransferenciaInterna
            && EhDirecaoIncompativel(regra.Classificacao, item.EhCredito))
        {
            return;
        }

        item.AplicarSugestao(regra.Classificacao, ResolverCategoria(regra), regra.Id);
    }

    private static bool EhDirecaoIncompativel(ClassificacaoDeImportacao classificacao, bool ehCredito) =>
        classificacao == ClassificacaoDeImportacao.Receita != ehCredito;

    private Guid? ResolverCategoria(RegraDeImportacao regra)
    {
        if (regra.CategoriaId is not null)
        {
            return regra.CategoriaId;
        }

        if (regra.NomeCategoria is null)
        {
            return null;
        }

        return _categoriasPorNome.TryGetValue(
            NormalizadorDeTexto.Normalizar(regra.NomeCategoria),
            out var categoriaId)
            ? categoriaId
            : null;
    }
}
