using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Domain.Servicos;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.regra_de_importacao</c> — o "de-para" <c>MEMO</c> → classificação/categoria que o
/// import usa para sugerir tipo e categoria de cada linha do extrato.
/// </summary>
/// <remarks>
/// <b>Uma tabela, dois escopos</b>, distinguidos por <see cref="UsuarioId"/>:
/// <list type="bullet">
///   <item><c>NULL</c> — <b>regra global</b> do sistema. Semeada por <c>RegrasGlobaisDeImportacao</c>,
///         vale para todos e não é editável pela API.</item>
///   <item>preenchido — <b>regra do usuário</b>, criada por ele na tela de prévia. Nunca é
///         compartilhada com outro usuário.</item>
/// </list>
/// Duas tabelas separadas foram descartadas: o casamento de texto e a ordenação por
/// especificidade seriam idênticos nas duas, e é duplicando isso que as duas divergem com o tempo.
///
/// Por não ter <c>UsuarioId</c> obrigatório, esta entidade <b>não</b> implementa
/// <see cref="IPertenceAoUsuario"/> — o filtro global do <c>FinanceDbContext</c> a trata como
/// caso próprio: cada usuário enxerga as regras dele <b>mais</b> as globais.
///
/// <b>Por que a regra global aponta para categoria por <see cref="NomeCategoria"/>, e não por id:</b>
/// cada usuário tem a sua própria árvore em <c>finance.categoria</c> (linhas e ids distintos),
/// semeada por <c>ManifestoDoFinance</c>. Uma regra compartilhada não tem como referenciar o
/// <c>Guid</c> de ninguém — resolve pelo nome no momento do import. A regra do usuário, essa sim,
/// aponta para a linha real via <see cref="CategoriaId"/>.
///
/// Isto <b>não</b> antecipa a Etapa 6 do roadmap (categorização que aprende sozinha): aqui não há
/// aprendizado, só um de-para explícito — que é o que o Campo 6 da análise pede enquanto a
/// automação não existe.
/// </remarks>
public class RegraDeImportacao : EntidadeBase
{
    /// <summary>
    /// Regra nova do usuário nasce acima de qualquer regra global (que vai até 100), para uma
    /// correção dele valer imediatamente sobre o padrão de fábrica que a motivou.
    /// </summary>
    public const int PrioridadePadraoDoUsuario = 500;

    private RegraDeImportacao() { }

    /// <summary>Nulo em regra global do sistema; preenchido em regra criada pelo usuário.</summary>
    public Guid? UsuarioId { get; private set; }

    /// <summary>Trecho procurado no <c>MEMO</c>, já normalizado (maiúsculas, sem acento).</summary>
    public string Padrao { get; private set; } = null!;

    public TipoCorrespondencia TipoCorrespondencia { get; private set; }

    public ClassificacaoDeImportacao Classificacao { get; private set; }

    /// <summary>Categoria sugerida em regra de usuário. Sempre nulo em regra global.</summary>
    public Guid? CategoriaId { get; private set; }

    public Categoria? Categoria { get; private set; }

    /// <summary>
    /// Nome da categoria sugerida em regra global, resolvido contra a árvore do usuário no
    /// momento do import. Nome que não casa com nenhuma categoria dele deixa a linha sem
    /// categoria — o usuário escolhe na prévia, o que é melhor do que chutar a errada.
    /// </summary>
    public string? NomeCategoria { get; private set; }

    /// <summary>
    /// Desempate entre regras que casam o mesmo <c>MEMO</c>: <b>maior vence</b>. Regra de usuário
    /// já ganha da global por escopo, então isto só ordena dentro do mesmo escopo.
    /// </summary>
    public int Prioridade { get; private set; }

    public bool Ativa { get; private set; } = true;

    /// <summary>Rótulo curto do que a regra reconhece ("Uber", "Pix recebido"). Aparece na prévia.</summary>
    public string? Descricao { get; private set; }

    /// <summary>
    /// Ordem de aplicação: regra do usuário primeiro, depois maior prioridade, depois padrão mais
    /// longo. O último critério é o que faz <c>"UBER EATS"</c> ganhar de <c>"UBER"</c> sem exigir
    /// que o usuário acerte a prioridade na mão.
    /// </summary>
    public (int Escopo, int Prioridade, int Tamanho) ChaveDePrecedencia =>
        (UsuarioId is null ? 0 : 1, Prioridade, Padrao.Length);

    /// <summary>Regra do catálogo do sistema — vale para todos e não é editável pela API.</summary>
    public static RegraDeImportacao CriarGlobal(
        string padrao,
        TipoCorrespondencia tipoCorrespondencia,
        ClassificacaoDeImportacao classificacao,
        string? nomeCategoria,
        int prioridade,
        string? descricao = null)
    {
        var categoria = string.IsNullOrWhiteSpace(nomeCategoria) ? null : nomeCategoria.Trim();

        ExigirCategoriaCompativel(classificacao, categoria is not null);

        var regra = Montar(padrao, tipoCorrespondencia, classificacao, prioridade, descricao);

        regra.NomeCategoria = categoria;

        return regra;
    }

    /// <summary>Regra criada pelo usuário na tela de prévia. Privada dele.</summary>
    public static RegraDeImportacao CriarDoUsuario(
        Guid usuarioId,
        string padrao,
        TipoCorrespondencia tipoCorrespondencia,
        ClassificacaoDeImportacao classificacao,
        Guid? categoriaId,
        int prioridade = PrioridadePadraoDoUsuario,
        string? descricao = null)
    {
        ExigirCategoriaCompativel(classificacao, categoriaId is not null);

        var regra = Montar(padrao, tipoCorrespondencia, classificacao, prioridade, descricao);

        regra.UsuarioId = usuarioId;
        regra.CategoriaId = categoriaId;

        return regra;
    }

    public void Atualizar(
        ClassificacaoDeImportacao classificacao,
        Guid? categoriaId,
        bool ativa,
        string? descricao)
    {
        ExcecaoDeDominio.Exigir(UsuarioId is not null, "Regra global do sistema não pode ser alterada.");
        ExigirCategoriaCompativel(classificacao, categoriaId is not null);

        Classificacao = classificacao;
        CategoriaId = categoriaId;
        Ativa = ativa;
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
    }

    /// <summary>
    /// Casa a regra contra um <c>MEMO</c> <b>já normalizado</b>. Passar o texto cru aqui não
    /// casaria nada — normalizar é responsabilidade de quem lê o extrato.
    /// </summary>
    public bool Casa(string memoNormalizado) =>
        Ativa && TipoCorrespondencia switch
        {
            TipoCorrespondencia.Exato => memoNormalizado == Padrao,
            TipoCorrespondencia.Prefixo => memoNormalizado.StartsWith(Padrao, StringComparison.Ordinal),
            _ => memoNormalizado.Contains(Padrao, StringComparison.Ordinal),
        };

    private static RegraDeImportacao Montar(
        string padrao,
        TipoCorrespondencia tipoCorrespondencia,
        ClassificacaoDeImportacao classificacao,
        int prioridade,
        string? descricao)
    {
        var normalizado = NormalizadorDeTexto.Normalizar(padrao);

        ExcecaoDeDominio.Exigir(normalizado.Length >= 2, "O padrão precisa ter ao menos 2 caracteres.");

        return new RegraDeImportacao
        {
            Padrao = normalizado,
            TipoCorrespondencia = tipoCorrespondencia,
            Classificacao = classificacao,
            Prioridade = prioridade,
            Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim(),
            Ativa = true,
        };
    }

    /// <summary>
    /// Transferência não tem categoria (D-011) — categorizá-la a faria aparecer como gasto no
    /// relatório. É a mesma regra do <c>CHECK</c> de <c>transacao</c>, aplicada uma etapa antes
    /// para o erro surgir no cadastro da regra e não na gravação do lote.
    /// </summary>
    private static void ExigirCategoriaCompativel(ClassificacaoDeImportacao classificacao, bool temCategoria)
    {
        if (classificacao == ClassificacaoDeImportacao.TransferenciaInterna && temCategoria)
        {
            throw new ExcecaoDeValidacao(
                "categoriaId",
                "Regra de transferência interna não recebe categoria: transferência não é receita nem despesa.");
        }
    }
}
