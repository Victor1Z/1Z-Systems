using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;

namespace OneZ.Finance.Domain.Servicos;

/// <param name="DataCompetencia">Data que a regra produziu — é a chave de idempotência (<c>ux_recorrencia_ocorrencia</c>).</param>
/// <param name="DataVencimento">A mesma data já ajustada por fim de semana e feriado.</param>
/// <param name="Valor">Valor padrão da série, ou o valor da exceção daquela data.</param>
public sealed record OcorrenciaPlanejada(DateOnly DataCompetencia, DateOnly DataVencimento, decimal Valor);

/// <param name="Ocorrencias">O que falta materializar dentro da janela.</param>
/// <param name="ProximaExecucao">Marca d'água: primeira data <b>fora</b> da janela. Nula quando a série terminou.</param>
public sealed record PlanoDeGeracao(IReadOnlyList<OcorrenciaPlanejada> Ocorrencias, DateOnly? ProximaExecucao);

/// <summary>
/// Traduz a regra de uma <see cref="Recorrencia"/> nas datas que ela produz. Lógica pura:
/// sem banco, sem relógio, sem EF — recebe o calendário e as ocorrências já existentes por
/// parâmetro.
/// </summary>
/// <remarks>
/// É a parte mais arriscada do módulo ([[02 - Motor de Recorrência]]), por isso é a que menos
/// depende de infraestrutura: dá para testar dia 31 em fevereiro, feriado em segunda e virada
/// de ano sem subir nada.
///
/// <b>Estratégia híbrida (D-003):</b> materializa só a janela de <see cref="MesesDaJanela"/>
/// meses à frente. A regra continua guardada; ocorrência futura fora da janela não existe
/// como linha ainda.
/// </remarks>
public static class MotorDeRecorrencia
{
    public const int MesesDaJanela = 12;

    /// <summary>Trava de segurança: recorrência diária de 12 meses gera ~365 linhas.</summary>
    private const int LimiteDeIteracoes = 1_000;

    /// <param name="recorrencia">A regra.</param>
    /// <param name="hoje">Data corrente no fuso do usuário — define o fim da janela.</param>
    /// <param name="competenciasJaGeradas">Datas de competência que já existem em <c>transacao</c>. Garante idempotência mesmo em duas execuções simultâneas.</param>
    /// <param name="excecoes">Exceções da série, indexadas pela data original.</param>
    /// <param name="feriados">Feriados nacionais do intervalo. Ignorado quando <c>ConsiderarFeriados</c> é falso.</param>
    public static PlanoDeGeracao Planejar(
        Recorrencia recorrencia,
        DateOnly hoje,
        IReadOnlySet<DateOnly> competenciasJaGeradas,
        IReadOnlyDictionary<DateOnly, RecorrenciaExcecao> excecoes,
        IReadOnlySet<DateOnly> feriados)
    {
        var fimDaJanela = hoje.AddMonths(MesesDaJanela);
        var ocorrencias = new List<OcorrenciaPlanejada>();

        // Contador de ocorrências para o encerramento PorQuantidade. Parte do que já foi gerado:
        // o limite é da série inteira, não desta execução.
        var totalDaSerie = recorrencia.OcorrenciasGeradas;

        DateOnly? proximaExecucao = null;

        for (var indice = 0; indice < LimiteDeIteracoes; indice++)
        {
            var agendada = DataAgendada(recorrencia, indice);

            if (agendada is null)
            {
                // Mês em que o dia configurado não existe e a regra manda ignorar.
                // Não interrompe a série: o mês seguinte pode ter o dia.
                if (PassouDoTermino(recorrencia, DataBaseDoIndice(recorrencia, indice), fimDaJanela, totalDaSerie))
                {
                    break;
                }

                continue;
            }

            if (PassouDoTermino(recorrencia, agendada.Value, fimDaJanela, totalDaSerie))
            {
                break;
            }

            if (agendada > fimDaJanela)
            {
                // Primeira data fora da janela: é exatamente a marca d'água da próxima execução.
                proximaExecucao = agendada;
                break;
            }

            var excecao = excecoes.GetValueOrDefault(agendada.Value);

            if (excecao?.TipoExcecao == TipoExcecaoRecorrencia.Pulada)
            {
                // Ocorrência pulada consome uma posição da série: "12 parcelas, pulei a de julho"
                // não deve gerar uma 13ª no fim.
                totalDaSerie++;
                continue;
            }

            totalDaSerie++;

            if (competenciasJaGeradas.Contains(agendada.Value))
            {
                continue;
            }

            var vencimentoBruto = excecao?.DataAlterada ?? agendada.Value;

            ocorrencias.Add(new OcorrenciaPlanejada(
                agendada.Value,
                AjustarParaDiaUtil(vencimentoBruto, recorrencia, feriados),
                excecao?.ValorAlterado ?? recorrencia.ValorPadrao));
        }

        return new PlanoDeGeracao(ocorrencias, proximaExecucao);
    }

    /// <summary>
    /// Data crua da n-ésima ocorrência. <c>null</c> quando o dia configurado não existe naquele
    /// mês e a regra é <see cref="RegraDiaInexistente.Ignorar"/> ou
    /// <see cref="RegraDiaInexistente.Manual"/> — a segunda pede escolha do usuário, que não
    /// tem tela ainda, e gerar uma data arbitrária seria pior que não gerar.
    /// </summary>
    private static DateOnly? DataAgendada(Recorrencia recorrencia, int indice)
    {
        var passo = recorrencia.IntervaloFrequencia * indice;

        return recorrencia.UnidadeFrequencia switch
        {
            UnidadeFrequencia.Dia => recorrencia.DataInicio.AddDays(passo),
            UnidadeFrequencia.Semana => recorrencia.DataInicio.AddDays(passo * 7),
            UnidadeFrequencia.Mes => ComDiaDoMes(recorrencia, recorrencia.DataInicio.AddMonths(passo)),
            UnidadeFrequencia.Ano => ComDiaDoMes(recorrencia, recorrencia.DataInicio.AddYears(passo)),
            _ => null,
        };
    }

    /// <summary>Data do índice sem o ajuste de dia — usada só para decidir se a série já terminou.</summary>
    private static DateOnly DataBaseDoIndice(Recorrencia recorrencia, int indice)
    {
        var passo = recorrencia.IntervaloFrequencia * indice;

        return recorrencia.UnidadeFrequencia switch
        {
            UnidadeFrequencia.Dia => recorrencia.DataInicio.AddDays(passo),
            UnidadeFrequencia.Semana => recorrencia.DataInicio.AddDays(passo * 7),
            UnidadeFrequencia.Mes => recorrencia.DataInicio.AddMonths(passo),
            _ => recorrencia.DataInicio.AddYears(passo),
        };
    }

    /// <summary>
    /// Aplica o dia-alvo do mês, resolvendo o dia que não existe conforme <b>D-013</b>
    /// (padrão: último dia do mês).
    /// </summary>
    private static DateOnly? ComDiaDoMes(Recorrencia recorrencia, DateOnly referencia)
    {
        var diaDesejado = recorrencia.DiaDoMes ?? recorrencia.DataInicio.Day;
        var diasNoMes = DateTime.DaysInMonth(referencia.Year, referencia.Month);

        if (diaDesejado <= diasNoMes)
        {
            return new DateOnly(referencia.Year, referencia.Month, diaDesejado);
        }

        var ultimoDia = new DateOnly(referencia.Year, referencia.Month, diasNoMes);

        return recorrencia.RegraDiaInexistente switch
        {
            RegraDiaInexistente.UltimoDiaDoMes => ultimoDia,
            RegraDiaInexistente.PrimeiroDiaSeguinte => ultimoDia.AddDays(1),
            _ => null,
        };
    }

    private static bool PassouDoTermino(
        Recorrencia recorrencia,
        DateOnly agendada,
        DateOnly fimDaJanela,
        int totalDaSerie) => recorrencia.TipoEncerramento switch
        {
            TipoEncerramento.AteData => agendada > recorrencia.DataFim,
            TipoEncerramento.PorQuantidade => totalDaSerie >= recorrencia.QuantidadeOcorrencias,
            // Sem término só para quando a janela acaba, e disso quem cuida é o chamador —
            // aqui a trava é só a de iterações.
            _ => agendada > fimDaJanela.AddYears(1),
        };

    /// <summary>
    /// Move o vencimento para um dia útil conforme <see cref="RegraFimDeSemana"/>. Feriado
    /// nacional conta como não útil quando a série pede (<b>D-007</b>) — é o que faz
    /// "salário no último dia útil" cair no lugar certo.
    /// </summary>
    private static DateOnly AjustarParaDiaUtil(
        DateOnly data,
        Recorrencia recorrencia,
        IReadOnlySet<DateOnly> feriados)
    {
        if (recorrencia.RegraFimDeSemana == RegraFimDeSemana.Manter)
        {
            return data;
        }

        var deslocamento = recorrencia.RegraFimDeSemana == RegraFimDeSemana.Antecipar ? -1 : 1;

        // 10 tentativas cobrem qualquer emenda real de feriado com fim de semana.
        for (var tentativa = 0; tentativa < 10 && !EhDiaUtil(data, recorrencia, feriados); tentativa++)
        {
            data = data.AddDays(deslocamento);
        }

        return data;
    }

    private static bool EhDiaUtil(DateOnly data, Recorrencia recorrencia, IReadOnlySet<DateOnly> feriados)
    {
        if (data.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return false;
        }

        return !recorrencia.ConsiderarFeriados || !feriados.Contains(data);
    }
}
