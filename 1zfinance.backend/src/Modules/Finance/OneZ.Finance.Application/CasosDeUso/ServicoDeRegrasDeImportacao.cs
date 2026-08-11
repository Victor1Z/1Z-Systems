using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Domain.Repositorios;
using OneZ.Finance.Domain.Servicos;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Application.CasosDeUso;

/// <summary>
/// Casos de uso do de-para <c>MEMO</c> → categoria: o catálogo de fábrica (leitura) e as regras
/// que o usuário cria na tela de prévia (escrita).
/// </summary>
/// <remarks>
/// <b>Global se lê, do usuário se escreve.</b> As regras de fábrica aparecem na listagem para o
/// usuário entender por que uma linha foi classificada de determinada forma, mas nenhuma operação
/// de escrita as alcança — o repositório filtra por <c>UsuarioId != null</c> em toda busca por id,
/// então tentar editar uma global responde "não encontrada" em vez de alterar o catálogo de todos.
/// </remarks>
public sealed class ServicoDeRegrasDeImportacao(
    IRepositorioDeRegrasDeImportacao regras,
    IRepositorioDeCategorias categorias,
    IUnidadeDeTrabalhoFinance unidadeDeTrabalho,
    IUsuarioAtual usuarioAtual)
{
    /// <summary>Tudo o que se aplica ao usuário: as dele e as globais, do mais específico ao mais genérico.</summary>
    public async Task<IReadOnlyList<RegraDeImportacaoResposta>> ListarAsync(
        CancellationToken cancelamento = default)
    {
        var todas = await regras.ListarAplicaveisAsync(cancelamento);

        // Mesma ordem que o classificador usa, para a tela mostrar a precedência real em vez de
        // uma lista alfabética que não explica qual regra ganhou de qual.
        return
        [
            .. todas
                .OrderByDescending(regra => regra.ChaveDePrecedencia.Escopo)
                .ThenByDescending(regra => regra.ChaveDePrecedencia.Prioridade)
                .ThenByDescending(regra => regra.ChaveDePrecedencia.Tamanho)
                .Select(RegraDeImportacaoResposta.De),
        ];
    }

    public async Task<RegraDeImportacaoResposta> CriarAsync(
        DadosDaRegraDeImportacao dados,
        CancellationToken cancelamento = default)
    {
        await ValidarCategoriaAsync(dados.Classificacao, dados.CategoriaId, cancelamento);
        await ExigirPadraoInedito(dados.Padrao, dados.TipoCorrespondencia, ignorandoId: null, cancelamento);

        var regra = RegraDeImportacao.CriarDoUsuario(
            ExigirUsuario(),
            dados.Padrao,
            dados.TipoCorrespondencia,
            dados.Classificacao,
            dados.CategoriaId,
            descricao: dados.Descricao);

        regras.Adicionar(regra);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return RegraDeImportacaoResposta.De(await ExigirRegra(regra.Id, cancelamento));
    }

    /// <summary>
    /// Altera classificação, categoria e situação. <b>Padrão e tipo de correspondência não são
    /// editáveis</b>: mudá-los produz outra regra, e reaproveitar a linha esconderia isso do
    /// histórico. Para trocar o padrão, apaga-se e cria-se de novo.
    /// </summary>
    public async Task<RegraDeImportacaoResposta> AtualizarAsync(
        Guid id,
        DadosDaRegraDeImportacao dados,
        CancellationToken cancelamento = default)
    {
        var regra = await ExigirRegra(id, cancelamento);

        await ValidarCategoriaAsync(dados.Classificacao, dados.CategoriaId, cancelamento);

        regra.Atualizar(dados.Classificacao, dados.CategoriaId, dados.Ativa, dados.Descricao);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return RegraDeImportacaoResposta.De(await ExigirRegra(regra.Id, cancelamento));
    }

    /// <summary>
    /// Remoção física, e não exclusão lógica. Regra de importação não é registro financeiro: ela
    /// não entra em saldo nem em relatório, e as transações que ela ajudou a classificar já estão
    /// gravadas e não mudam. D-015 protege o lançamento, não o atalho que o sugeriu.
    /// </summary>
    public async Task ExcluirAsync(Guid id, CancellationToken cancelamento = default)
    {
        regras.Remover(await ExigirRegra(id, cancelamento));

        await unidadeDeTrabalho.SalvarAsync(cancelamento);
    }

    private async Task ExigirPadraoInedito(
        string padrao,
        TipoCorrespondencia tipoCorrespondencia,
        Guid? ignorandoId,
        CancellationToken cancelamento)
    {
        // Normaliza antes de comparar: é a forma em que a regra é gravada, e comparar o texto cru
        // deixaria "Uber" e "UBER" passarem como padrões diferentes para o mesmo casamento.
        var normalizado = NormalizadorDeTexto.Normalizar(padrao);

        if (await regras.ExisteDoUsuarioAsync(normalizado, tipoCorrespondencia, ignorandoId, cancelamento))
        {
            throw new ExcecaoDeValidacao("padrao", $"Você já tem uma regra para \"{normalizado}\".");
        }
    }

    /// <summary>
    /// Categoria de receita não classifica despesa e vice-versa — mesma regra de
    /// <c>ServicoDeTransacoes</c>, aplicada uma etapa antes para o erro aparecer no cadastro da
    /// regra em vez de na gravação do lote.
    /// </summary>
    private async Task ValidarCategoriaAsync(
        ClassificacaoDeImportacao classificacao,
        Guid? categoriaId,
        CancellationToken cancelamento)
    {
        if (categoriaId is null)
        {
            return;
        }

        if (classificacao == ClassificacaoDeImportacao.TransferenciaInterna)
        {
            throw new ExcecaoDeValidacao(
                "categoriaId",
                "Regra de transferência interna não recebe categoria: transferência não é receita nem despesa.");
        }

        var categoria = await categorias.ObterAsync(categoriaId.Value, cancelamento)
            ?? throw new ExcecaoDeValidacao("categoriaId", "Categoria não encontrada.");

        var tipoEsperado = classificacao == ClassificacaoDeImportacao.Receita
            ? TipoCategoria.Receita
            : TipoCategoria.Despesa;

        if (categoria.TipoCategoria != tipoEsperado)
        {
            throw new ExcecaoDeValidacao(
                "categoriaId",
                $"A categoria \"{categoria.Nome}\" é de {categoria.TipoCategoria.ToString().ToLowerInvariant()} e não combina com esta regra.");
        }
    }

    private async Task<RegraDeImportacao> ExigirRegra(Guid id, CancellationToken cancelamento) =>
        await regras.ObterDoUsuarioAsync(id, cancelamento)
        ?? throw ExcecaoDeRecursoNaoEncontrado.De("Regra de importação");

    private Guid ExigirUsuario() =>
        usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");
}
