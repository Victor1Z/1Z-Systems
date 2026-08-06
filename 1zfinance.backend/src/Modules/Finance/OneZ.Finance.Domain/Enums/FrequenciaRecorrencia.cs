namespace OneZ.Finance.Domain.Enums;

/// <summary>
/// Unidade da frequência. Combinada com o intervalo, cobre todas as periodicidades sem
/// precisar de um valor por nome: "bimestral" é <c>Mes</c> + intervalo 3, "quinzenal" é
/// <c>Dia</c> + intervalo 15 ([[02 - Motor de Recorrência]] §Frequências suportadas).
/// </summary>
public enum UnidadeFrequencia
{
    Dia,
    Semana,
    Mes,
    Ano,
}

/// <summary>Como a série termina.</summary>
public enum TipoEncerramento
{
    /// <summary>Gera indefinidamente. A janela de 12 meses (D-003) é o que impede registros infinitos.</summary>
    SemTermino,
    AteData,
    PorQuantidade,
}

/// <summary>
/// O que fazer quando o dia configurado não existe no mês (dia 31 em fevereiro).
/// Padrão do sistema: <see cref="UltimoDiaDoMes"/> (D-013).
/// </summary>
public enum RegraDiaInexistente
{
    UltimoDiaDoMes,
    PrimeiroDiaSeguinte,
    /// <summary>Não gera ocorrência naquele mês.</summary>
    Ignorar,
    /// <summary>Gera pendência para o usuário escolher a data.</summary>
    Manual,
}

/// <summary>
/// O que fazer quando o vencimento cai em dia não útil. Feriados nacionais contam como
/// não útil já no MVP (D-007) — ver <c>core.feriado</c>.
/// </summary>
public enum RegraFimDeSemana
{
    Manter,
    /// <summary>Move para o dia útil anterior. É o que faz "salário no último dia útil" funcionar.</summary>
    Antecipar,
    /// <summary>Move para o próximo dia útil.</summary>
    Adiar,
}

/// <summary>
/// Tipo de exceção aplicada a uma ocorrência isolada da série, sem quebrá-la.
/// Valores propostos no §"Enums a definir" de [[08 - Checklist de Modelagem do Banco]].
/// </summary>
public enum TipoExcecaoRecorrencia
{
    ValorAlterado,
    DataAlterada,
    /// <summary>A ocorrência daquela data não é gerada.</summary>
    Pulada,
}
