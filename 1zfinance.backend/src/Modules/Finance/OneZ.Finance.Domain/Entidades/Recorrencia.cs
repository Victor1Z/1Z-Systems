using OneZ.Finance.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Domain.Entidades;

/// <summary>
/// <c>finance.recorrencia</c> — a <b>regra</b> que gera ocorrências. Não é um lançamento:
/// o lançamento é a <see cref="Transacao"/> que esta regra produz.
/// </summary>
/// <remarks>
/// Estratégia híbrida (D-003): guarda a regra e materializa ocorrências só para a janela de
/// 12 meses à frente. Gerar tudo cria registros infinitos numa recorrência sem término; gerar
/// sob demanda complica toda consulta futura.
///
/// <b>Recorrência ≠ parcelamento.</b> Aqui o número de cobranças pode ser indefinido; no
/// <see cref="Parcelamento"/> é conhecido e limitado. É a decisão funcional nº 1 do projeto.
///
/// <see cref="ContaId"/>, <see cref="CategoriaId"/> e <see cref="FormaPagamento"/> existem porque
/// a ocorrência gerada precisa saber onde cair — sem eles o job não consegue criar a transação.
/// </remarks>
public class Recorrencia : EntidadeBase, IPertenceAoUsuario
{
    private readonly List<RecorrenciaExcecao> _excecoes = [];

    private Recorrencia() { }

    public Guid UsuarioId { get; private set; }

    public Guid ContaId { get; private set; }

    public Conta Conta { get; private set; } = null!;

    public Guid? CategoriaId { get; private set; }

    public Categoria? Categoria { get; private set; }

    public FormaPagamento? FormaPagamento { get; private set; }

    /// <summary>Apenas <c>Receita</c> ou <c>Despesa</c> — transferência recorrente não é modelada.</summary>
    public TipoTransacao TipoTransacao { get; private set; }

    public string Descricao { get; private set; } = null!;

    public decimal ValorPadrao { get; private set; }

    /// <summary>
    /// <c>true</c> = valor estimado (conta de energia): a ocorrência nasce prevista com o valor
    /// padrão e o usuário informa o valor real na liquidação.
    /// </summary>
    public bool ValorVariavel { get; private set; }

    public UnidadeFrequencia UnidadeFrequencia { get; private set; }

    /// <summary>Combinado com a unidade: <c>Mes</c> + 3 = trimestral.</summary>
    public int IntervaloFrequencia { get; private set; } = 1;

    public DateOnly DataInicio { get; private set; }

    public TipoEncerramento TipoEncerramento { get; private set; }

    public DateOnly? DataFim { get; private set; }

    public int? QuantidadeOcorrencias { get; private set; }

    /// <summary>Dia do mês alvo, para frequências mensais/anuais.</summary>
    public int? DiaDoMes { get; private set; }

    /// <summary>Dia da semana alvo (1 = segunda … 7 = domingo, ISO-8601), para frequências semanais.</summary>
    public int? DiaDaSemana { get; private set; }

    public RegraDiaInexistente RegraDiaInexistente { get; private set; } = RegraDiaInexistente.UltimoDiaDoMes;

    public RegraFimDeSemana RegraFimDeSemana { get; private set; } = RegraFimDeSemana.Manter;

    /// <summary>Feriado nacional conta como dia não útil (D-007). Consulta <c>core.feriado</c>.</summary>
    public bool ConsiderarFeriados { get; private set; } = true;

    /// <summary>Marca d'água do job de geração: até onde a série já foi materializada.</summary>
    public DateOnly? ProximaExecucao { get; private set; }

    /// <summary>
    /// Contador de ocorrências já geradas. Necessário para <see cref="TipoEncerramento.PorQuantidade"/>
    /// e para a coluna "ocorrências geradas" da tela de recorrências.
    /// </summary>
    public int OcorrenciasGeradas { get; private set; }

    public bool Ativa { get; private set; } = true;

    public IReadOnlyCollection<RecorrenciaExcecao> Excecoes => _excecoes.AsReadOnly();

    public static Recorrencia Criar(
        Guid usuarioId,
        Guid contaId,
        Guid? categoriaId,
        TipoTransacao tipoTransacao,
        string descricao,
        decimal valorPadrao,
        bool valorVariavel,
        UnidadeFrequencia unidadeFrequencia,
        int intervaloFrequencia,
        DateOnly dataInicio,
        TipoEncerramento tipoEncerramento,
        DateOnly? dataFim,
        int? quantidadeOcorrencias,
        RegraDiaInexistente regraDiaInexistente = RegraDiaInexistente.UltimoDiaDoMes,
        RegraFimDeSemana regraFimDeSemana = RegraFimDeSemana.Manter,
        bool considerarFeriados = true,
        FormaPagamento? formaPagamento = null)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(descricao), "A descrição é obrigatória.");
        ExcecaoDeDominio.Exigir(intervaloFrequencia > 0, "O intervalo da frequência deve ser maior que zero.");
        ExcecaoDeDominio.Exigir(
            tipoTransacao is TipoTransacao.Receita or TipoTransacao.Despesa,
            "Recorrência aceita apenas receita ou despesa — transferência recorrente não é suportada.");

        ValidarEncerramento(tipoEncerramento, dataFim, quantidadeOcorrencias, dataInicio);

        return new Recorrencia
        {
            UsuarioId = usuarioId,
            ContaId = contaId,
            CategoriaId = categoriaId,
            FormaPagamento = formaPagamento,
            TipoTransacao = tipoTransacao,
            Descricao = descricao.Trim(),
            ValorPadrao = valorPadrao,
            ValorVariavel = valorVariavel,
            UnidadeFrequencia = unidadeFrequencia,
            IntervaloFrequencia = intervaloFrequencia,
            DataInicio = dataInicio,
            TipoEncerramento = tipoEncerramento,
            DataFim = dataFim,
            QuantidadeOcorrencias = quantidadeOcorrencias,
            DiaDoMes = unidadeFrequencia is UnidadeFrequencia.Mes or UnidadeFrequencia.Ano ? dataInicio.Day : null,
            DiaDaSemana = unidadeFrequencia == UnidadeFrequencia.Semana ? ParaDiaDaSemanaIso(dataInicio) : null,
            RegraDiaInexistente = regraDiaInexistente,
            RegraFimDeSemana = regraFimDeSemana,
            ConsiderarFeriados = considerarFeriados,
            ProximaExecucao = dataInicio,
            Ativa = true,
        };
    }

    /// <summary>
    /// Altera a regra da série. Não mexe em ocorrência nenhuma: refazer as transações já
    /// materializadas depende do escopo escolhido pelo usuário (<c>somenteEsta</c> ·
    /// <c>estaEProximas</c> · <c>todaSerie</c>, lacuna L-10) e é decisão da camada de aplicação.
    /// </summary>
    /// <remarks>
    /// <see cref="OcorrenciasGeradas"/> é preservado de propósito: é histórico do que a série
    /// já produziu, e zerá-lo faria o encerramento <see cref="TipoEncerramento.PorQuantidade"/>
    /// gerar ocorrências além do limite contratado.
    /// </remarks>
    public void Atualizar(
        Guid contaId,
        Guid? categoriaId,
        string descricao,
        decimal valorPadrao,
        bool valorVariavel,
        UnidadeFrequencia unidadeFrequencia,
        int intervaloFrequencia,
        DateOnly dataInicio,
        TipoEncerramento tipoEncerramento,
        DateOnly? dataFim,
        int? quantidadeOcorrencias,
        RegraDiaInexistente regraDiaInexistente,
        RegraFimDeSemana regraFimDeSemana,
        bool considerarFeriados,
        FormaPagamento? formaPagamento)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(descricao), "A descrição é obrigatória.");
        ExcecaoDeDominio.Exigir(intervaloFrequencia > 0, "O intervalo da frequência deve ser maior que zero.");

        ValidarEncerramento(tipoEncerramento, dataFim, quantidadeOcorrencias, dataInicio);

        ContaId = contaId;
        CategoriaId = categoriaId;
        FormaPagamento = formaPagamento;
        Descricao = descricao.Trim();
        ValorPadrao = valorPadrao;
        ValorVariavel = valorVariavel;
        UnidadeFrequencia = unidadeFrequencia;
        IntervaloFrequencia = intervaloFrequencia;
        DataInicio = dataInicio;
        TipoEncerramento = tipoEncerramento;
        DataFim = dataFim;
        QuantidadeOcorrencias = quantidadeOcorrencias;
        DiaDoMes = unidadeFrequencia is UnidadeFrequencia.Mes or UnidadeFrequencia.Ano ? dataInicio.Day : null;
        DiaDaSemana = unidadeFrequencia == UnidadeFrequencia.Semana ? ParaDiaDaSemanaIso(dataInicio) : null;
        RegraDiaInexistente = regraDiaInexistente;
        RegraFimDeSemana = regraFimDeSemana;
        ConsiderarFeriados = considerarFeriados;
    }

    /// <summary>
    /// Registra que <b>uma</b> ocorrência tem valor diferente do padrão, sem alterar a regra.
    /// É o que sustenta o escopo <c>somenteEsta</c> (L-10) e o caso da conta de energia.
    /// </summary>
    /// <remarks>
    /// Sem a exceção gravada, a alteração feita direto na transação seria desfeita: o gerador
    /// veria a competência como já existente, mas qualquer regeneração posterior voltaria ao
    /// <see cref="ValorPadrao"/>. Uma data tem no máximo uma exceção — a nova substitui a antiga.
    /// </remarks>
    public void RegistrarExcecaoDeValor(DateOnly dataOriginal, decimal valor)
    {
        _excecoes.RemoveAll(excecao => excecao.DataOriginal == dataOriginal);
        _excecoes.Add(RecorrenciaExcecao.AlterarValor(Id, dataOriginal, valor));
    }

    /// <summary>
    /// Devolve a marca d'água ao início da janela para que o gerador reconsidere a série
    /// inteira — necessário depois de uma alteração de regra com escopo <c>todaSerie</c>.
    /// </summary>
    public void ReabrirGeracao(DateOnly proximaExecucao)
    {
        Ativa = true;
        ProximaExecucao = proximaExecucao;
    }

    /// <summary>
    /// <c>DayOfWeek</c> do .NET começa em domingo = 0; a coluna guarda o padrão ISO-8601
    /// (1 = segunda … 7 = domingo), que é o mesmo usado no frontend.
    /// </summary>
    private static int ParaDiaDaSemanaIso(DateOnly data) => ((int)data.DayOfWeek + 6) % 7 + 1;

    private static void ValidarEncerramento(
        TipoEncerramento tipoEncerramento,
        DateOnly? dataFim,
        int? quantidadeOcorrencias,
        DateOnly dataInicio)
    {
        switch (tipoEncerramento)
        {
            case TipoEncerramento.AteData:
                ExcecaoDeDominio.Exigir(dataFim is not null, "Encerramento por data exige a data de fim.");
                ExcecaoDeDominio.Exigir(dataFim >= dataInicio, "A data de fim não pode ser anterior à data de início.");
                break;

            case TipoEncerramento.PorQuantidade:
                ExcecaoDeDominio.Exigir(
                    quantidadeOcorrencias is > 0,
                    "Encerramento por quantidade exige um número de ocorrências maior que zero.");
                break;

            case TipoEncerramento.SemTermino:
                ExcecaoDeDominio.Exigir(
                    dataFim is null && quantidadeOcorrencias is null,
                    "Recorrência sem término não tem data de fim nem quantidade de ocorrências.");
                break;
        }
    }

    /// <summary>
    /// Avança a marca d'água do job após materializar ocorrências. A idempotência não depende
    /// deste contador — quem garante que rodar duas vezes não duplica é o índice único
    /// <c>ux_recorrencia_ocorrencia</c> em <c>(recorrencia_id, data_competencia)</c>.
    /// </summary>
    public void RegistrarGeracao(int quantidadeGerada, DateOnly? proximaExecucao)
    {
        ExcecaoDeDominio.Exigir(quantidadeGerada >= 0, "A quantidade gerada não pode ser negativa.");

        OcorrenciasGeradas += quantidadeGerada;
        ProximaExecucao = proximaExecucao;

        if (AtingiuOLimite())
        {
            Encerrar();
        }
    }

    public bool AtingiuOLimite() => TipoEncerramento switch
    {
        TipoEncerramento.PorQuantidade => OcorrenciasGeradas >= QuantidadeOcorrencias,
        TipoEncerramento.AteData => ProximaExecucao is null || ProximaExecucao > DataFim,
        _ => false,
    };

    /// <summary>Encerra a série mantendo o histórico — as ocorrências já geradas continuam válidas.</summary>
    public void Encerrar()
    {
        Ativa = false;
        ProximaExecucao = null;
    }

    public void Reativar(DateOnly proximaExecucao)
    {
        ExcecaoDeDominio.Exigir(!AtingiuOLimite(), "Recorrência que atingiu o limite não pode ser reativada.");

        Ativa = true;
        ProximaExecucao = proximaExecucao;
    }
}
