using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Application.Tempo;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Repositorios;
using OneZ.Finance.Domain.Servicos;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Finance.Application.CasosDeUso;

/// <summary>
/// Casos de uso de <c>finance.recorrencia</c>: a <b>regra</b> que gera ocorrências, mais a
/// materialização da janela de 12 meses (D-003).
/// </summary>
/// <remarks>
/// Toda a matemática de datas fica em <see cref="MotorDeRecorrencia"/>, que é lógica pura. Este
/// serviço só busca o que o motor precisa (ocorrências já geradas, exceções, feriados) e persiste
/// o que ele decidiu.
/// </remarks>
public sealed class ServicoDeRecorrencias(
    IRepositorioDeRecorrencias recorrencias,
    IRepositorioDeTransacoes transacoes,
    IRepositorioDeContas contas,
    IRepositorioDeCategorias categorias,
    ICalendarioDeFeriados calendarioDeFeriados,
    IUnidadeDeTrabalhoFinance unidadeDeTrabalho,
    IUsuarioAtual usuarioAtual,
    IRelogio relogio)
{
    public async Task<IReadOnlyList<RecorrenciaResposta>> ListarAsync(CancellationToken cancelamento = default)
    {
        var lista = await recorrencias.ListarAsync(cancelamento);

        return [.. lista.Select(RecorrenciaResposta.De)];
    }

    public async Task<RecorrenciaResposta> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        RecorrenciaResposta.De(await ExigirRecorrencia(id, cancelamento));

    public async Task<RecorrenciaResposta> CriarAsync(
        DadosDaRecorrencia dados,
        CancellationToken cancelamento = default)
    {
        await ValidarReferenciasAsync(dados, cancelamento);

        var recorrencia = Recorrencia.Criar(
            ExigirUsuario(),
            dados.ContaId,
            dados.CategoriaId,
            dados.TipoTransacao,
            dados.Descricao,
            dados.ValorPadrao,
            dados.ValorVariavel,
            dados.UnidadeFrequencia,
            dados.IntervaloFrequencia,
            dados.DataInicio,
            dados.TipoEncerramento,
            dados.DataFim,
            dados.QuantidadeOcorrencias,
            dados.RegraDiaInexistente,
            dados.RegraFimDeSemana,
            dados.ConsiderarFeriados,
            dados.FormaPagamento);

        recorrencias.Adicionar(recorrencia);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        // Materializa já na criação: sem isso a série só apareceria na listagem de transações
        // depois de o usuário clicar em "gerar ocorrências", e a tela ficaria sem explicação.
        await GerarOcorrenciasAsync(recorrencia.Id, cancelamento);

        return RecorrenciaResposta.De(await ExigirRecorrencia(recorrencia.Id, cancelamento));
    }

    /// <summary>
    /// Altera a série. O <paramref name="escopo"/> é obrigatório e decide o que acontece com as
    /// ocorrências <b>já materializadas</b> (lacuna L-10) — é a informação que o backend não tem
    /// como adivinhar:
    /// <list type="bullet">
    ///   <item><c>SomenteEsta</c>: a regra não muda; vira uma exceção de valor na próxima ocorrência aberta.</item>
    ///   <item><c>EstaEProximas</c>: a regra muda e as ocorrências abertas <b>a partir de hoje</b> são refeitas.</item>
    ///   <item><c>TodaSerie</c>: a regra muda e <b>toda</b> ocorrência aberta é refeita, inclusive as passadas.</item>
    /// </list>
    /// Em nenhum caso ocorrência liquidada é tocada: o que já foi pago é fato, não previsão.
    /// </summary>
    public async Task<RecorrenciaResposta> AtualizarAsync(
        Guid id,
        DadosDaRecorrencia dados,
        EscopoRecorrencia escopo,
        CancellationToken cancelamento = default)
    {
        var recorrencia = await ExigirRecorrencia(id, cancelamento);

        await ValidarReferenciasAsync(dados, cancelamento);

        var agora = relogio.Agora;
        var hoje = relogio.Hoje(FusoDaPlataforma.Padrao);

        if (escopo == EscopoRecorrencia.SomenteEsta)
        {
            await AlterarSomenteProximaAsync(recorrencia, dados, hoje, agora, cancelamento);

            await unidadeDeTrabalho.SalvarAsync(cancelamento);

            return RecorrenciaResposta.De(recorrencia);
        }

        recorrencia.Atualizar(
            dados.ContaId,
            dados.CategoriaId,
            dados.Descricao,
            dados.ValorPadrao,
            dados.ValorVariavel,
            dados.UnidadeFrequencia,
            dados.IntervaloFrequencia,
            dados.DataInicio,
            dados.TipoEncerramento,
            dados.DataFim,
            dados.QuantidadeOcorrencias,
            dados.RegraDiaInexistente,
            dados.RegraFimDeSemana,
            dados.ConsiderarFeriados,
            dados.FormaPagamento);

        var aPartirDe = escopo == EscopoRecorrencia.EstaEProximas ? hoje : (DateOnly?)null;

        await DescartarOcorrenciasAbertasAsync(
            recorrencia.Id,
            aPartirDe,
            "Série recorrente alterada.",
            agora,
            cancelamento);

        recorrencia.ReabrirGeracao(dados.DataInicio);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        await GerarOcorrenciasAsync(recorrencia.Id, cancelamento);

        return RecorrenciaResposta.De(await ExigirRecorrencia(recorrencia.Id, cancelamento));
    }

    /// <summary>
    /// Encerra a série. O histórico fica: as ocorrências já geradas continuam válidas, inclusive
    /// as futuras ainda não liquidadas — encerrar é "pare de gerar", não "desfaça".
    /// </summary>
    public async Task<RecorrenciaResposta> EncerrarAsync(Guid id, CancellationToken cancelamento = default)
    {
        var recorrencia = await ExigirRecorrencia(id, cancelamento);

        recorrencia.Encerrar();

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return RecorrenciaResposta.De(recorrencia);
    }

    /// <summary>
    /// Exclui a série. Como <c>transacao.recorrencia_id</c> é FK real, a regra não é apagada
    /// enquanto tiver ocorrência liquidada apontando para ela — nesse caso é encerrada, e as
    /// ocorrências abertas do escopo são excluídas logicamente (D-015).
    /// </summary>
    public async Task ExcluirAsync(
        Guid id,
        EscopoRecorrencia escopo,
        CancellationToken cancelamento = default)
    {
        var recorrencia = await ExigirRecorrencia(id, cancelamento);

        var agora = relogio.Agora;
        var hoje = relogio.Hoje(FusoDaPlataforma.Padrao);

        var aPartirDe = escopo switch
        {
            EscopoRecorrencia.SomenteEsta => hoje,
            EscopoRecorrencia.EstaEProximas => hoje,
            _ => (DateOnly?)null,
        };

        var descartadas = await DescartarOcorrenciasAbertasAsync(
            recorrencia.Id,
            aPartirDe,
            "Série recorrente excluída.",
            agora,
            cancelamento,
            // "Somente esta" mexe em uma ocorrência e pronto — a série continua de pé.
            limite: escopo == EscopoRecorrencia.SomenteEsta ? 1 : null);

        if (escopo != EscopoRecorrencia.SomenteEsta)
        {
            recorrencia.Encerrar();

            // Série sem nenhuma ocorrência restante no banco pode sair de vez; do contrário a
            // FK das transações liquidadas quebraria.
            var competencias = await transacoes.ObterCompetenciasDaRecorrenciaAsync(recorrencia.Id, cancelamento);

            if (competencias.Count == 0 && descartadas == 0)
            {
                recorrencias.Remover(recorrencia);
            }
        }

        await unidadeDeTrabalho.SalvarAsync(cancelamento);
    }

    /// <summary>
    /// Materializa a janela de 12 meses. <b>Idempotente</b> (regra de integridade nº 5): o motor
    /// recebe as competências já existentes e o índice único
    /// <c>ux_recorrencia_ocorrencia (recorrencia_id, data_competencia)</c> fecha a corrida entre
    /// duas execuções simultâneas.
    /// </summary>
    public async Task<GeracaoDeOcorrenciasResposta> GerarOcorrenciasAsync(
        Guid id,
        CancellationToken cancelamento = default)
    {
        var recorrencia = await recorrencias.ObterComExcecoesAsync(id, cancelamento)
            ?? throw ExcecaoDeRecursoNaoEncontrado.De("Recorrência");

        if (!recorrencia.Ativa)
        {
            return new GeracaoDeOcorrenciasResposta(0);
        }

        var agora = relogio.Agora;
        var hoje = relogio.Hoje(FusoDaPlataforma.Padrao);

        var competencias = await transacoes.ObterCompetenciasDaRecorrenciaAsync(recorrencia.Id, cancelamento);

        var feriados = recorrencia.ConsiderarFeriados
            ? await calendarioDeFeriados.ObterFeriadosAsync(
                recorrencia.DataInicio.AddDays(-15),
                hoje.AddMonths(MotorDeRecorrencia.MesesDaJanela).AddDays(15),
                cancelamento)
            : new HashSet<DateOnly>();

        var excecoes = recorrencia.Excecoes
            .GroupBy(excecao => excecao.DataOriginal)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.First());

        var plano = MotorDeRecorrencia.Planejar(recorrencia, hoje, competencias, excecoes, feriados);

        var novas = plano.Ocorrencias
            .Select(ocorrencia => MaterializarOcorrencia(recorrencia, ocorrencia, hoje, agora))
            .ToList();

        transacoes.AdicionarVarias(novas);

        recorrencia.RegistrarGeracao(novas.Count, plano.ProximaExecucao);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return new GeracaoDeOcorrenciasResposta(novas.Count);
    }

    /// <summary>
    /// Ocorrência nasce <c>Prevista</c>. Quando a data já passou — caso normal ao cadastrar uma
    /// série com início retroativo — o status é avançado na hora, em vez de esperar o job diário
    /// que ainda não existe. Sem isso o dashboard mostraria como "previsto" um vencimento de
    /// três meses atrás.
    /// </summary>
    private static Transacao MaterializarOcorrencia(
        Recorrencia recorrencia,
        OcorrenciaPlanejada ocorrencia,
        DateOnly hoje,
        DateTimeOffset agora)
    {
        var transacao = Transacao.CriarOcorrenciaDeRecorrencia(
            recorrencia,
            ocorrencia.DataCompetencia,
            ocorrencia.DataVencimento,
            ocorrencia.Valor,
            agora);

        if (transacao.DataVencimento <= hoje)
        {
            transacao.TornarPendente(agora);
        }

        if (transacao.DataVencimento < hoje)
        {
            transacao.MarcarComoAtrasada(agora);
        }

        return transacao;
    }

    /// <summary>
    /// Escopo <c>somenteEsta</c>: a regra fica intacta e só a próxima ocorrência aberta recebe os
    /// novos valores. É o caso da conta de luz que veio diferente neste mês.
    /// </summary>
    private async Task AlterarSomenteProximaAsync(
        Recorrencia recorrencia,
        DadosDaRecorrencia dados,
        DateOnly hoje,
        DateTimeOffset agora,
        CancellationToken cancelamento)
    {
        var abertas = await transacoes.ListarNaoLiquidadasDaRecorrenciaAsync(recorrencia.Id, hoje, cancelamento);
        var proxima = abertas.FirstOrDefault();

        if (proxima is null)
        {
            throw new ExcecaoDeDominio(
                "Não há ocorrência em aberto para alterar. Escolha 'esta e as próximas' ou 'toda a série'.");
        }

        proxima.Atualizar(
            dados.Descricao,
            dados.ValorPadrao,
            proxima.DataCompetencia,
            proxima.DataVencimento,
            dados.CategoriaId,
            dados.FormaPagamento,
            proxima.Essencial,
            proxima.Fixo,
            proxima.EntraNoOrcamento,
            proxima.Observacao,
            proxima.Tags,
            agora);

        // A exceção registrada é o que impede o gerador de "corrigir" a alteração de volta para
        // o valor padrão numa próxima execução.
        recorrencia.RegistrarExcecaoDeValor(proxima.DataCompetencia, dados.ValorPadrao);
    }

    /// <summary>
    /// Exclui logicamente (D-015) as ocorrências ainda não liquidadas da série. Registro
    /// financeiro não é apagado nem quando a série que o criou muda de regra.
    /// </summary>
    private async Task<int> DescartarOcorrenciasAbertasAsync(
        Guid recorrenciaId,
        DateOnly? aPartirDe,
        string motivo,
        DateTimeOffset agora,
        CancellationToken cancelamento,
        int? limite = null)
    {
        var abertas = await transacoes.ListarNaoLiquidadasDaRecorrenciaAsync(recorrenciaId, aPartirDe, cancelamento);

        var alvo = limite is null ? abertas : abertas.Take(limite.Value).ToList();
        var usuarioId = ExigirUsuario();

        foreach (var transacao in alvo)
        {
            transacao.ExcluirLogicamente(usuarioId, motivo, agora);
        }

        return alvo.Count;
    }

    private async Task ValidarReferenciasAsync(DadosDaRecorrencia dados, CancellationToken cancelamento)
    {
        var conta = await contas.ObterAsync(dados.ContaId, cancelamento);

        if (conta is null)
        {
            throw new ExcecaoDeValidacao("contaId", "Conta não encontrada.");
        }

        if (!conta.Ativa)
        {
            throw new ExcecaoDeValidacao("contaId", $"A conta \"{conta.Nome}\" está inativa.");
        }

        if (dados.CategoriaId is null)
        {
            return;
        }

        var categoria = await categorias.ObterAsync(dados.CategoriaId.Value, cancelamento)
            ?? throw new ExcecaoDeValidacao("categoriaId", "Categoria não encontrada.");

        if (!categoria.AceitaTipoDeTransacao(dados.TipoTransacao))
        {
            throw new ExcecaoDeValidacao(
                "categoriaId",
                $"A categoria \"{categoria.Nome}\" é de {categoria.TipoCategoria.ToString().ToLowerInvariant()} e não combina com esta recorrência.");
        }
    }

    private async Task<Recorrencia> ExigirRecorrencia(Guid id, CancellationToken cancelamento) =>
        await recorrencias.ObterAsync(id, cancelamento)
        ?? throw ExcecaoDeRecursoNaoEncontrado.De("Recorrência");

    private Guid ExigirUsuario() =>
        usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");
}
