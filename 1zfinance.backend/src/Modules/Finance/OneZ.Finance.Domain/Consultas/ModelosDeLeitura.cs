using OneZ.Finance.Domain.Enums;

namespace OneZ.Finance.Domain.Consultas;

/// <summary>
/// Modelos de leitura das consultas agregadas: saldo, resumo do mês, fluxo de caixa e gasto por
/// categoria. São conceitos do domínio financeiro, não formatos de tela — o DTO da API é montado
/// a partir daqui.
/// </summary>
/// <remarks>
/// Ficam no <c>Domain</c> por um motivo estrutural: quem os produz é o <c>Infra.Data</c> (são
/// agregações em SQL, não laços em memória), e o <c>Infra.Data</c> não referencia a
/// <c>Application</c>. Este é o vocabulário comum das duas pontas.
/// </remarks>

/// <param name="SaldoAtual">Saldo inicial + apenas o que foi liquidado. É o dinheiro que existe (D-018).</param>
/// <param name="SaldoProjetado">Inclui previstos, pendentes e atrasados. É outro número, e não pode ser confundido com o primeiro.</param>
public sealed record SaldoCalculado(Guid ContaId, decimal SaldoAtual, decimal SaldoProjetado, DateOnly DataReferencia);

/// <param name="Realizado">Somente <c>Paga</c>/<c>Recebida</c>, pelo valor efetivo.</param>
/// <param name="Previsto">Todo status ativo, pelo efetivo quando existe e pelo previsto quando não.</param>
public sealed record TotaisPorTipo(TipoTransacao TipoTransacao, decimal Realizado, decimal Previsto);

/// <param name="Data">Dia do mês.</param>
/// <param name="Projetado">Verdadeiro a partir de hoje — daí para frente é projeção, não extrato.</param>
public sealed record PontoDeFluxo(DateOnly Data, decimal Entradas, decimal Saidas, decimal SaldoAcumulado, bool Projetado);

/// <param name="CategoriaId">Nulo agrupa as despesas sem categoria, que existem (import de extrato, por exemplo).</param>
public sealed record GastoDeCategoria(Guid? CategoriaId, string? CategoriaNome, string? Cor, decimal Valor);

/// <param name="QuantidadeAtrasadas">Contagem de <c>Atrasada</c> do mês — o número que abre o dashboard.</param>
public sealed record AtrasosDoMes(int QuantidadeAtrasadas, decimal ValorAtrasado);
