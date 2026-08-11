using System.Security.Cryptography;
using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Domain.Extratos;
using OneZ.Finance.Domain.Repositorios;
using OneZ.Finance.Domain.Servicos;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Finance.Application.CasosDeUso;

/// <summary>
/// Importação automática de extratos bancários — os cinco passos obrigatórios de
/// [[05 - Modelo de Dados]]: prévia, mapeamento, duplicidade, sugestão de categoria e confirmação.
/// </summary>
/// <remarks>
/// A responsabilidade está dividida em três peças, e nenhuma sabe da outra:
/// <list type="number">
///   <item><c>RoteadorDeLeitoresDeExtrato</c> traduz bytes em <c>ExtratoLido</c> — só formato.</item>
///   <item><c>ClassificadorDeImportacao</c> aplica o de-para de <c>MEMO</c> — só regra de texto.</item>
///   <item>este serviço orquestra, deduplica contra o banco e grava — só fluxo.</item>
/// </list>
/// É o que permite suportar um banco novo mexendo em uma peça só, que é o pedido do Campo 6.
///
/// <b>Nada é gravado em <c>finance.transacao</c> na prévia.</b> O lote fica pendente até o
/// usuário confirmar, e é na confirmação que os ajustes dele são aplicados e as transações
/// nascem — de uma vez, numa transação de banco só.
/// </remarks>
public sealed class ServicoDeImportacao(
    IRepositorioDeImportacoes importacoes,
    IRepositorioDeRegrasDeImportacao regras,
    IRepositorioDeContas contas,
    IRepositorioDeCategorias categorias,
    IRepositorioDeTransacoes transacoes,
    RoteadorDeLeitoresDeExtrato roteador,
    IUnidadeDeTrabalhoFinance unidadeDeTrabalho,
    IUsuarioAtual usuarioAtual,
    IRelogio relogio)
{
    /// <summary>Moeda única no MVP (D-020). Ver a validação em <see cref="ExigirMoedaSuportada"/>.</summary>
    private const string MoedaSuportada = "BRL";

    public async Task<IReadOnlyList<ImportacaoResposta>> ListarAsync(CancellationToken cancelamento = default) =>
        [.. (await importacoes.ListarAsync(cancelamento)).Select(ImportacaoResposta.De)];

    public async Task<PreviaDeImportacaoResposta> ObterAsync(Guid id, CancellationToken cancelamento = default)
    {
        var importacao = await ExigirImportacao(id, cancelamento);

        return await MontarPreviaAsync(importacao, arquivoJaEnviado: false, cancelamento);
    }

    /// <summary>
    /// Passos 1 a 4: lê o arquivo, classifica, marca duplicidades e grava o lote <b>pendente</b>.
    /// </summary>
    public async Task<PreviaDeImportacaoResposta> GerarPreviaAsync(
        DadosDaPreviaDeImportacao dados,
        CancellationToken cancelamento = default)
    {
        var conta = await ExigirContaAtiva(dados.ContaId, cancelamento);
        var agora = relogio.Agora;

        var extrato = roteador.Ler(dados.Conteudo);

        ExigirMoedaSuportada(extrato.Moeda);

        var hash = Convert.ToHexStringLower(SHA256.HashData(dados.Conteudo));

        // Aviso, não bloqueio — ver a nota de PreviaDeImportacaoResposta.ArquivoJaEnviado.
        var lotePendenteDoMesmoArquivo = await importacoes.ObterPendentePorHashAsync(conta.Id, hash, cancelamento);

        var importacao = ImportacaoDeExtrato.Criar(
            ExigirUsuario(),
            conta.Id,
            dados.NomeDoArquivo,
            hash,
            extrato.Formato,
            extrato.Instituicao,
            extrato.IdentificadorDaInstituicao,
            extrato.ContaNoBanco,
            extrato.PeriodoInicio,
            extrato.PeriodoFim,
            extrato.SaldoInformado,
            agora);

        var classificador = new ClassificadorDeImportacao(
            await regras.ListarAplicaveisAsync(cancelamento),
            await categorias.ListarAsync(cancelamento));

        var jaImportados = await importacoes.ObterIdentificadoresJaImportadosAsync(
            conta.Id,
            [.. extrato.Linhas.Select(linha => linha.IdentificadorExterno)],
            cancelamento);

        var ordem = 0;

        foreach (var linha in extrato.Linhas)
        {
            var item = ItemDeImportacao.Criar(
                linha.IdentificadorExterno,
                ordem++,
                linha.DataMovimento,
                linha.ValorComSinal,
                linha.TipoOriginal,
                linha.Memo);

            classificador.Classificar(item);

            // Depois de classificar: duplicado é situação terminal na prévia e não deve ser
            // sobrescrita pela transição de transferência que o classificador dispara.
            if (jaImportados.Contains(item.IdentificadorExterno))
            {
                item.MarcarComoDuplicado();
            }

            importacao.AdicionarItem(item);
        }

        importacoes.Adicionar(importacao);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        var gravada = await ExigirImportacao(importacao.Id, cancelamento);

        return await MontarPreviaAsync(gravada, lotePendenteDoMesmoArquivo is not null, cancelamento);
    }

    /// <summary>
    /// Passo 5: aplica os ajustes da prévia e grava as transações do lote.
    /// </summary>
    /// <remarks>
    /// Tudo numa única chamada a <c>SalvarAsync</c> — logo, numa única transação de banco. É o
    /// que garante que um par de transferência (D-017) nunca seja persistido pela metade, o que
    /// deixaria o saldo de uma das contas errado.
    /// </remarks>
    public async Task<ConfirmacaoDeImportacaoResposta> ConfirmarAsync(
        Guid id,
        DadosDaConfirmacaoDeImportacao dados,
        CancellationToken cancelamento = default)
    {
        var importacao = await ExigirImportacao(id, cancelamento);
        var usuarioId = ExigirUsuario();
        var agora = relogio.Agora;

        await AplicarAjustesAsync(importacao, dados.Ajustes, cancelamento);

        var pendentesDeConta = importacao.Itens.Count(item => item.Situacao == SituacaoDoItem.RequerContaDestino);

        if (pendentesDeConta > 0)
        {
            throw new ExcecaoDeValidacao(
                "itens",
                $"{pendentesDeConta} transferência(s) ainda sem a conta da outra ponta. Escolha a conta ou marque a linha para não ser importada.");
        }

        var aImportar = importacao.Itens.Where(item => item.PodeSerImportado).ToList();

        var novasTransacoes = new List<Transacao>(aImportar.Count);

        foreach (var item in aImportar)
        {
            var descricao = MontarDescricao(item.Memo);

            if (item.EhTransferencia)
            {
                var (noExtrato, contrapartida) = Transacao.CriarParDeTransferenciaImportada(
                    usuarioId,
                    importacao.ContaId,
                    item.ContaContrapartidaId!.Value,
                    importacao.Id,
                    item.IdentificadorExterno,
                    item.EhCredito,
                    descricao,
                    item.Valor,
                    item.DataMovimento,
                    agora,
                    dados.LancarComoLiquidada);

                novasTransacoes.Add(noExtrato);
                novasTransacoes.Add(contrapartida);

                item.MarcarComoImportado(noExtrato.Id, contrapartida.Id);

                continue;
            }

            var transacao = Transacao.CriarDeImportacao(
                usuarioId,
                importacao.ContaId,
                importacao.Id,
                item.IdentificadorExterno,
                item.TipoTransacao,
                descricao,
                item.Valor,
                item.DataMovimento,
                agora,
                item.CategoriaId,
                // Sem forma de pagamento inferida do MEMO: o texto sugere ("Compra no débito",
                // "Pix"), mas errar aqui contamina relatório por forma de pagamento em silêncio,
                // e o extrato não afirma isso de maneira estruturada em campo nenhum.
                formaPagamento: null,
                jaLiquidada: dados.LancarComoLiquidada);

            novasTransacoes.Add(transacao);

            item.MarcarComoImportado(transacao.Id);
        }

        transacoes.AdicionarVarias(novasTransacoes);

        importacao.Confirmar(aImportar.Count, agora);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return new ConfirmacaoDeImportacaoResposta(
            importacao.Id,
            aImportar.Count,
            novasTransacoes.Count,
            importacao.Itens.Count - aImportar.Count);
    }

    /// <summary>Descarta o lote sem gravar nada. O histórico do arquivo lido permanece.</summary>
    public async Task<ImportacaoResposta> DescartarAsync(Guid id, CancellationToken cancelamento = default)
    {
        var importacao = await ExigirImportacao(id, cancelamento);

        importacao.Descartar(relogio.Agora);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return ImportacaoResposta.De(importacao);
    }

    /// <summary>
    /// Aplica os ajustes da prévia sobre os itens do lote.
    /// </summary>
    /// <remarks>
    /// Item sem ajuste correspondente fica <b>como está</b>: a tela pode enviar só o que o
    /// usuário mexeu, e um ajuste ausente não significa "ignorar". Ajuste apontando para item de
    /// outro lote é recusado — o filtro global protege contra ler o lote alheio, mas não contra
    /// misturar ids do próprio usuário.
    /// </remarks>
    private async Task AplicarAjustesAsync(
        ImportacaoDeExtrato importacao,
        IReadOnlyList<AjusteDeItemDeImportacao> ajustes,
        CancellationToken cancelamento)
    {
        if (ajustes.Count == 0)
        {
            return;
        }

        var itensPorId = importacao.Itens.ToDictionary(item => item.Id);

        // Valida as contas de contrapartida de uma vez: uma consulta por linha de transferência
        // seria uma ida ao banco por item num lote que pode ter dezenas delas.
        var contasReferenciadas = ajustes
            .Where(ajuste => ajuste.Incluir && ajuste.ContaContrapartidaId is not null)
            .Select(ajuste => ajuste.ContaContrapartidaId!.Value)
            .ToHashSet();

        foreach (var contaId in contasReferenciadas)
        {
            var conta = await ExigirContaAtiva(contaId, cancelamento);

            if (conta.Id == importacao.ContaId)
            {
                throw new ExcecaoDeValidacao(
                    "contaContrapartidaId",
                    "A outra ponta da transferência precisa ser uma conta diferente da conta do extrato.");
            }
        }

        var categoriasReferenciadas = ajustes
            .Where(ajuste => ajuste.Incluir && ajuste.CategoriaId is not null)
            .Select(ajuste => ajuste.CategoriaId!.Value)
            .ToHashSet();

        foreach (var categoriaId in categoriasReferenciadas)
        {
            _ = await categorias.ObterAsync(categoriaId, cancelamento)
                ?? throw new ExcecaoDeValidacao("categoriaId", "Categoria não encontrada.");
        }

        foreach (var ajuste in ajustes)
        {
            if (!itensPorId.TryGetValue(ajuste.ItemId, out var item))
            {
                throw new ExcecaoDeValidacao("itens", "Há um ajuste apontando para uma linha que não é deste extrato.");
            }

            if (!ajuste.Incluir)
            {
                item.Ignorar();

                continue;
            }

            item.Ajustar(ajuste.Classificacao, ajuste.CategoriaId, ajuste.ContaContrapartidaId);
        }
    }

    private async Task<PreviaDeImportacaoResposta> MontarPreviaAsync(
        ImportacaoDeExtrato importacao,
        bool arquivoJaEnviado,
        CancellationToken cancelamento)
    {
        // Rótulo da regra que classificou cada linha, para a prévia poder explicar o "por quê".
        // Uma consulta só, e não uma por item.
        var rotulos = (await regras.ListarAplicaveisAsync(cancelamento))
            .ToDictionary(regra => regra.Id, regra => regra.Descricao ?? regra.Padrao);

        return new PreviaDeImportacaoResposta(
            ImportacaoResposta.De(importacao),
            [.. importacao.Itens
                .OrderBy(item => item.Ordem)
                .Select(item => ItemDeImportacaoResposta.De(
                    item,
                    item.RegraAplicadaId is not null && rotulos.TryGetValue(item.RegraAplicadaId.Value, out var rotulo)
                        ? rotulo
                        : null))],
            arquivoJaEnviado);
    }

    /// <summary>
    /// O <c>MEMO</c> vira a descrição do lançamento, truncado ao limite da coluna.
    /// </summary>
    /// <remarks>
    /// Sem tentar extrair "o nome do estabelecimento" do meio do texto: o <c>MEMO</c> mistura
    /// tipo de operação e contraparte sem padrão fixo (é a constatação do resumo da análise), e um
    /// recorte por heurística acertaria em uns bancos e destruiria a informação em outros. Texto
    /// completo é feio e verdadeiro; recorte errado é bonito e perde dado que ninguém recupera.
    /// </remarks>
    private static string MontarDescricao(string memo)
    {
        const int LimiteDaColuna = 160;

        var descricao = memo.Trim();

        return descricao.Length <= LimiteDaColuna
            ? descricao
            : descricao[..(LimiteDaColuna - 1)].TrimEnd() + "…";
    }

    /// <summary>
    /// D-020 tirou multimoeda do MVP, então importar um extrato em outra moeda gravaria valores
    /// numa unidade que o sistema inteiro trata como real. Recusar é a única resposta correta —
    /// converter exigiria taxa de câmbio na data, que é justamente o que o MVP não tem.
    /// </summary>
    private static void ExigirMoedaSuportada(string? moeda)
    {
        if (moeda is not null && !moeda.Equals(MoedaSuportada, StringComparison.OrdinalIgnoreCase))
        {
            throw new ExcecaoDeValidacao(
                "arquivo",
                $"O extrato está em {moeda.ToUpperInvariant()} e o sistema trabalha apenas com reais.");
        }
    }

    private async Task<ImportacaoDeExtrato> ExigirImportacao(Guid id, CancellationToken cancelamento) =>
        await importacoes.ObterComItensAsync(id, cancelamento)
        ?? throw ExcecaoDeRecursoNaoEncontrado.De("Importação");

    private async Task<Conta> ExigirContaAtiva(Guid contaId, CancellationToken cancelamento)
    {
        var conta = await contas.ObterAsync(contaId, cancelamento)
            ?? throw new ExcecaoDeValidacao("contaId", "Conta não encontrada.");

        if (!conta.Ativa)
        {
            throw new ExcecaoDeValidacao("contaId", $"A conta \"{conta.Nome}\" está inativa.");
        }

        return conta;
    }

    private Guid ExigirUsuario() =>
        usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");
}
