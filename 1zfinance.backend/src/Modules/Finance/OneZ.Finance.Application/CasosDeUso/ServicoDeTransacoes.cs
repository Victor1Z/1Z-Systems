using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Application.Tempo;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Domain.Repositorios;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Finance.Application.CasosDeUso;

/// <summary>
/// Casos de uso de <c>finance.transacao</c> — a ocorrência financeira, entidade central do
/// sistema (D-010). Ver a nota de agrupamento em <see cref="ServicoDeContas"/>.
/// </summary>
/// <remarks>
/// As transições de estado (liquidar, estornar, cancelar, reabrir) são endpoints próprios e não
/// <c>PATCH status</c>: cada uma tem pré-condição e efeito colateral distintos, e a máquina de
/// estados do D-019 vive na entidade — este serviço só a aciona.
/// </remarks>
public sealed class ServicoDeTransacoes(
    IRepositorioDeTransacoes transacoes,
    IRepositorioDeContas contas,
    IRepositorioDeCategorias categorias,
    IUnidadeDeTrabalhoFinance unidadeDeTrabalho,
    IUsuarioAtual usuarioAtual,
    IRelogio relogio)
{
    public async Task<PaginaDe<TransacaoResposta>> ListarAsync(
        FiltroDeTransacoes filtro,
        CancellationToken cancelamento = default)
    {
        var pagina = await transacoes.ListarAsync(filtro, cancelamento);

        return pagina.ParaResposta();
    }

    public async Task<TransacaoResposta> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        TransacaoResposta.De(await ExigirTransacao(id, cancelamento));

    public async Task<TransacaoResposta> CriarAsync(
        DadosDaTransacao dados,
        CancellationToken cancelamento = default)
    {
        var agora = relogio.Agora;

        await ValidarOrigemAsync(dados.ContaId, dados.CartaoId, cancelamento);
        await ValidarCategoriaAsync(dados.CategoriaId, dados.TipoTransacao, cancelamento);

        var transacao = Transacao.Criar(
            ExigirUsuario(),
            dados.TipoTransacao,
            dados.Descricao,
            dados.ValorPrevisto,
            dados.DataCompetencia,
            dados.DataVencimento,
            agora,
            dados.ContaId,
            dados.CartaoId,
            dados.CategoriaId,
            dados.FormaPagamento,
            status: StatusTransacao.Pendente,
            dados.Essencial,
            dados.Fixo,
            dados.EntraNoOrcamento,
            dados.Observacao,
            dados.Tags);

        // Lançamento cadastrado com vencimento no passado já nasce atrasado. Sem isto o
        // indicador de atraso do dashboard só reagiria na próxima execução do job diário.
        if (transacao.DataVencimento < relogio.Hoje(FusoDaPlataforma.Padrao))
        {
            transacao.MarcarComoAtrasada(agora);
        }

        transacoes.Adicionar(transacao);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return await RecarregarAsync(transacao.Id, cancelamento);
    }

    public async Task<TransacaoResposta> AtualizarAsync(
        Guid id,
        DadosDaTransacao dados,
        CancellationToken cancelamento = default)
    {
        var transacao = await ExigirTransacao(id, cancelamento);

        await ValidarCategoriaAsync(dados.CategoriaId, transacao.TipoTransacao, cancelamento);

        // Conta, cartão e tipo não são editáveis: mudar a conta de um lançamento liquidado
        // reescreveria o saldo de duas contas de uma vez. Para isso, cancela-se e relança.
        transacao.Atualizar(
            dados.Descricao,
            dados.ValorPrevisto,
            dados.DataCompetencia,
            dados.DataVencimento,
            dados.CategoriaId,
            dados.FormaPagamento,
            dados.Essencial,
            dados.Fixo,
            dados.EntraNoOrcamento,
            dados.Observacao,
            dados.Tags,
            relogio.Agora);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return await RecarregarAsync(transacao.Id, cancelamento);
    }

    /// <summary>Exclusão lógica (D-015): o registro sai das consultas e permanece na tabela com o rastro completo.</summary>
    public async Task ExcluirAsync(Guid id, string? motivo, CancellationToken cancelamento = default)
    {
        var transacao = await ExigirTransacao(id, cancelamento);

        transacao.ExcluirLogicamente(ExigirUsuario(), motivo, relogio.Agora);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);
    }

    /// <summary>Liquidação é sempre do valor total (D-004) e é a única coisa que mexe no saldo atual.</summary>
    public async Task<TransacaoResposta> LiquidarAsync(
        Guid id,
        DadosDeLiquidacao dados,
        CancellationToken cancelamento = default)
    {
        var transacao = await ExigirTransacao(id, cancelamento);

        transacao.Liquidar(dados.DataLiquidacao, dados.ValorEfetivo, relogio.Agora, dados.FormaPagamento);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return await RecarregarAsync(transacao.Id, cancelamento);
    }

    /// <summary>Estorno: <c>Paga</c>/<c>Recebida</c> volta a <c>Pendente</c> (D-019).</summary>
    public async Task<TransacaoResposta> EstornarAsync(Guid id, CancellationToken cancelamento = default) =>
        await AplicarTransicaoAsync(id, (transacao, agora) => transacao.Estornar(agora), cancelamento);

    /// <summary>
    /// Cancela. É também como se pula <b>uma</b> ocorrência de recorrência sem encerrar a série
    /// — D-019 fundiu o antigo status <c>Ignorada</c> aqui.
    /// </summary>
    public async Task<TransacaoResposta> CancelarAsync(
        Guid id,
        string? motivo,
        CancellationToken cancelamento = default)
    {
        var transacao = await ExigirTransacao(id, cancelamento);

        transacao.Cancelar(relogio.Agora, motivo);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return await RecarregarAsync(transacao.Id, cancelamento);
    }

    /// <summary>Reabertura: <c>Cancelada</c> volta a <c>Pendente</c> — cancelada não é estado terminal (D-019).</summary>
    public async Task<TransacaoResposta> ReabrirAsync(Guid id, CancellationToken cancelamento = default) =>
        await AplicarTransicaoAsync(id, (transacao, agora) => transacao.Reabrir(agora), cancelamento);

    /// <summary>
    /// Transferência entre contas: cria o <b>par</b> de linhas (D-017), na mesma transação de
    /// banco. Persistir uma ponta sem a outra deixaria o saldo de uma das contas errado.
    /// </summary>
    public async Task<IReadOnlyList<TransacaoResposta>> CriarTransferenciaAsync(
        DadosDaTransferencia dados,
        CancellationToken cancelamento = default)
    {
        await ExigirContaAtiva(dados.ContaOrigemId, "contaOrigemId", cancelamento);
        await ExigirContaAtiva(dados.ContaDestinoId, "contaDestinoId", cancelamento);

        var (saida, entrada) = Transacao.CriarParDeTransferencia(
            ExigirUsuario(),
            dados.ContaOrigemId,
            dados.ContaDestinoId,
            dados.Valor,
            dados.Descricao,
            dados.DataCompetencia,
            dados.DataVencimento,
            relogio.Agora,
            dados.Observacao);

        transacoes.AdicionarVarias([saida, entrada]);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return
        [
            await RecarregarAsync(saida.Id, cancelamento),
            await RecarregarAsync(entrada.Id, cancelamento),
        ];
    }

    private async Task<TransacaoResposta> AplicarTransicaoAsync(
        Guid id,
        Action<Transacao, DateTimeOffset> transicao,
        CancellationToken cancelamento)
    {
        var transacao = await ExigirTransacao(id, cancelamento);

        transicao(transacao, relogio.Agora);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return await RecarregarAsync(transacao.Id, cancelamento);
    }

    /// <summary>
    /// Relê depois de gravar para a resposta sair com <c>contaNome</c>, <c>categoriaNome</c> e
    /// <c>categoriaCor</c> preenchidos — a tabela de transações do frontend depende deles, e um
    /// deles nulo faria a linha recém-criada aparecer sem categoria até o próximo refetch.
    /// </summary>
    private async Task<TransacaoResposta> RecarregarAsync(Guid id, CancellationToken cancelamento) =>
        TransacaoResposta.De(await ExigirTransacao(id, cancelamento));

    private async Task<Transacao> ExigirTransacao(Guid id, CancellationToken cancelamento) =>
        await transacoes.ObterAsync(id, cancelamento)
        ?? throw ExcecaoDeRecursoNaoEncontrado.De("Transação");

    /// <summary>
    /// Exatamente um entre conta e cartão (regra da entidade e <c>CHECK</c> no banco). Cartão é
    /// Etapa 3 (D-016) e ainda não tem cadastro — aceitar <c>cartaoId</c> aqui criaria transação
    /// apontando para uma linha que não existe.
    /// </summary>
    private async Task ValidarOrigemAsync(Guid? contaId, Guid? cartaoId, CancellationToken cancelamento)
    {
        if (cartaoId is not null)
        {
            throw new ExcecaoDeValidacao(
                "cartaoId",
                "Lançamento em cartão de crédito ainda não está disponível. Informe uma conta.");
        }

        if (contaId is null)
        {
            throw new ExcecaoDeValidacao("contaId", "Informe a conta do lançamento.");
        }

        await ExigirContaAtiva(contaId.Value, "contaId", cancelamento);
    }

    private async Task ExigirContaAtiva(Guid contaId, string campo, CancellationToken cancelamento)
    {
        var conta = await contas.ObterAsync(contaId, cancelamento);

        if (conta is null)
        {
            throw new ExcecaoDeValidacao(campo, "Conta não encontrada.");
        }

        if (!conta.Ativa)
        {
            throw new ExcecaoDeValidacao(campo, $"A conta \"{conta.Nome}\" está inativa.");
        }
    }

    /// <summary>
    /// Categoria de receita não entra em despesa e vice-versa; transferência não tem categoria
    /// nenhuma (D-011) — categorizá-la a faria aparecer como gasto no relatório.
    /// </summary>
    private async Task ValidarCategoriaAsync(
        Guid? categoriaId,
        TipoTransacao tipoTransacao,
        CancellationToken cancelamento)
    {
        var ehTransferencia = tipoTransacao
            is TipoTransacao.TransferenciaSaida
            or TipoTransacao.TransferenciaEntrada;

        if (categoriaId is null)
        {
            return;
        }

        if (ehTransferencia)
        {
            throw new ExcecaoDeValidacao("categoriaId", "Transferência entre contas não recebe categoria.");
        }

        var categoria = await categorias.ObterAsync(categoriaId.Value, cancelamento)
            ?? throw new ExcecaoDeValidacao("categoriaId", "Categoria não encontrada.");

        if (!categoria.AceitaTipoDeTransacao(tipoTransacao))
        {
            throw new ExcecaoDeValidacao(
                "categoriaId",
                $"A categoria \"{categoria.Nome}\" é de {categoria.TipoCategoria.ToString().ToLowerInvariant()} e não pode ser usada neste lançamento.");
        }
    }

    private Guid ExigirUsuario() =>
        usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");
}
