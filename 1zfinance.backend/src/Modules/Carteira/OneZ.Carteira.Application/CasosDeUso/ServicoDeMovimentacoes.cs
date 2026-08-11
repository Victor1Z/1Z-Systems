using OneZ.Carteira.Application.Contratos;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Domain.Enums;
using OneZ.Carteira.Domain.Repositorios;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Carteira.Application.CasosDeUso;

/// <summary>
/// Casos de uso de <c>carteira.movimentacao</c> — o fato original de onde todo o resto é
/// derivado.
/// </summary>
/// <remarks>
/// É aqui que mora o <b>cadastro implícito de ativo</b>: a tela de lançamento pede tipo e código
/// do papel, não um ativo escolhido numa lista. Quem lança a primeira compra de PETR4 cria o
/// ativo sem perceber; quem lança a segunda reaproveita o mesmo. Ver <see cref="ResolverAtivo"/>.
/// </remarks>
public sealed class ServicoDeMovimentacoes(
    IRepositorioDeMovimentacoes movimentacoes,
    IRepositorioDeAtivos ativos,
    IRepositorioDeCarteiras carteiras,
    IUnidadeDeTrabalhoCarteira unidadeDeTrabalho,
    SeletorDeCarteira seletor)
{
    public async Task<PaginaDe<MovimentacaoResposta>> ListarAsync(
        FiltroDeMovimentacoes filtro,
        CancellationToken cancelamento = default)
    {
        var carteiraId = await seletor.ResolverAsync(
            filtro.CarteiraId == Guid.Empty ? null : filtro.CarteiraId,
            cancelamento);

        var pagina = await movimentacoes.ListarAsync(filtro with { CarteiraId = carteiraId }, cancelamento);

        return PaginaDe<MovimentacaoResposta>.De(
            [.. pagina.Itens.Select(MovimentacaoResposta.De)],
            pagina.Pagina,
            pagina.TamanhoPagina,
            pagina.Total);
    }

    public async Task<MovimentacaoResposta> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        MovimentacaoResposta.De(await ExigirMovimentacao(id, cancelamento));

    /// <summary>Registra uma compra ou uma venda.</summary>
    public async Task<MovimentacaoResposta> RegistrarNegocioAsync(
        Guid? carteiraId,
        DadosDoNegocio dados,
        CancellationToken cancelamento = default)
    {
        var carteira = await ExigirCarteiraOperavel(carteiraId, cancelamento);
        var ativo = await ResolverAtivo(carteira.Id, dados.Codigo, dados.TipoAtivo, cancelamento);

        if (dados.Tipo is TipoMovimentacao.Venda)
        {
            await ExigirPosicaoSuficiente(ativo, dados.Quantidade, cancelamento);
        }

        var movimentacao = Movimentacao.RegistrarNegocio(
            carteira.Id,
            ativo.Id,
            dados.Tipo,
            dados.Data,
            dados.Quantidade,
            dados.PrecoUnitario,
            dados.OutrosCustos,
            dados.Observacao);

        movimentacoes.Adicionar(movimentacao);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        // A resposta precisa do ativo carregado e o objeto recém-criado só tem o id — recarregar
        // é mais barato e mais honesto que montar a navegação na mão.
        return MovimentacaoResposta.De(await ExigirMovimentacao(movimentacao.Id, cancelamento));
    }

    /// <summary>Registra um dividendo ou JCP recebido (C-02).</summary>
    public async Task<MovimentacaoResposta> RegistrarProventoAsync(
        Guid? carteiraId,
        DadosDoProvento dados,
        CancellationToken cancelamento = default)
    {
        var carteira = await ExigirCarteiraOperavel(carteiraId, cancelamento);
        var ativo = await ResolverAtivo(carteira.Id, dados.Codigo, dados.TipoAtivo, cancelamento);

        var movimentacao = Movimentacao.RegistrarProvento(
            carteira.Id,
            ativo.Id,
            dados.Data,
            dados.Valor,
            dados.Observacao);

        movimentacoes.Adicionar(movimentacao);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return MovimentacaoResposta.De(await ExigirMovimentacao(movimentacao.Id, cancelamento));
    }

    public async Task<MovimentacaoResposta> AtualizarAsync(
        Guid id,
        DadosDeCorrecaoDaMovimentacao dados,
        CancellationToken cancelamento = default)
    {
        var movimentacao = await ExigirMovimentacao(id, cancelamento);

        movimentacao.Atualizar(
            dados.Data,
            dados.Quantidade,
            dados.PrecoUnitario,
            dados.OutrosCustos,
            dados.Observacao);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return MovimentacaoResposta.De(movimentacao);
    }

    /// <summary>
    /// Exclusão <b>física</b>, ao contrário de <c>finance.transacao</c>, que é lógica (D-015).
    /// A diferença é o que cada uma significa: transação excluída continua tendo existido no
    /// extrato e pode voltar numa reimportação, então precisa deixar rastro. Movimentação lançada
    /// errada nunca aconteceu, e mantê-la escondida contaminaria o preço médio de quem consulta
    /// o histórico com o filtro global desligado — um job, uma migração.
    ///
    /// O ativo que fica sem nenhuma movimentação é removido junto: ele só existia como
    /// consequência do lançamento, e um papel com zero lançamentos na lista de ativos é ruído.
    /// </summary>
    public async Task ExcluirAsync(Guid id, CancellationToken cancelamento = default)
    {
        var movimentacao = await ExigirMovimentacao(id, cancelamento);
        var ativoId = movimentacao.AtivoId;

        movimentacoes.Remover(movimentacao);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        if (await movimentacoes.ExisteComAtivoAsync(ativoId, cancelamento))
        {
            return;
        }

        var ativo = await ativos.ObterAsync(ativoId, cancelamento);

        if (ativo is not null)
        {
            ativos.Remover(ativo);

            await unidadeDeTrabalho.SalvarAsync(cancelamento);
        }
    }

    /// <summary>
    /// Encontra o ativo pelo código na carteira, ou cria. É o que sustenta a tela de lançamento
    /// não ter um cadastro de ativo separado.
    /// </summary>
    /// <remarks>
    /// Quando o ativo já existe e o tipo informado diverge do cadastrado, o cadastro <b>vence</b>
    /// e o lançamento é recusado. Aceitar silenciosamente reclassificaria o papel inteiro por
    /// causa de um clique errado num campo, e a meta de alocação por classe (C-04) mudaria de
    /// resultado sem que ninguém tivesse pedido isso.
    /// </remarks>
    private async Task<Ativo> ResolverAtivo(
        Guid carteiraId,
        string codigo,
        TipoAtivo tipoAtivo,
        CancellationToken cancelamento)
    {
        var existente = await ativos.ObterPorCodigoAsync(carteiraId, codigo, cancelamento);

        if (existente is not null)
        {
            ExcecaoDeDominio.Exigir(
                existente.TipoAtivo == tipoAtivo,
                $"O ativo {existente.Codigo} já está cadastrado nesta carteira como {existente.TipoAtivo}. "
                + "Altere o tipo pelo cadastro do ativo antes de lançar a movimentação.");

            return existente;
        }

        var ativo = Ativo.Criar(carteiraId, codigo, tipoAtivo);

        ativos.Adicionar(ativo);

        // Persistido já: a movimentação precisa da FK, e o índice único
        // (carteira_id, codigo) é quem resolve dois lançamentos simultâneos do mesmo papel.
        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return ativo;
    }

    /// <summary>
    /// Venda maior que a posição é erro de digitação, não posição vendida: o módulo é de carteira
    /// de longo prazo e não modela operação a descoberto. Recusar aqui evita uma posição negativa
    /// que faria o preço médio e o percentual da carteira saírem sem significado.
    /// </summary>
    private async Task ExigirPosicaoSuficiente(
        Ativo ativo,
        decimal quantidadeVendida,
        CancellationToken cancelamento)
    {
        var historico = await movimentacoes.ListarDoAtivoAsync(ativo.Id, cancelamento);

        var disponivel = historico
            .Where(item => item.Tipo is TipoMovimentacao.Compra or TipoMovimentacao.Venda)
            .Sum(item => item.Tipo is TipoMovimentacao.Compra ? item.Quantidade : -item.Quantidade);

        ExcecaoDeDominio.Exigir(
            quantidadeVendida <= disponivel,
            $"Quantidade indisponível: a posição em {ativo.Codigo} é de {disponivel:0.########} unidade(s).");
    }

    private async Task<CarteiraDeInvestimentos> ExigirCarteiraOperavel(
        Guid? carteiraId,
        CancellationToken cancelamento)
    {
        var id = await seletor.ResolverAsync(carteiraId, cancelamento);

        var carteira = await carteiras.ObterAsync(id, cancelamento)
            ?? throw ExcecaoDeRecursoNaoEncontrado.De("Carteira");

        ExcecaoDeDominio.Exigir(
            carteira.Ativa,
            "Carteira encerrada não recebe lançamentos. Reative-a para voltar a movimentá-la.");

        return carteira;
    }

    private async Task<Movimentacao> ExigirMovimentacao(Guid id, CancellationToken cancelamento) =>
        await movimentacoes.ObterAsync(id, cancelamento)
        ?? throw ExcecaoDeRecursoNaoEncontrado.De("Movimentação");
}
