using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Domain.Repositorios;

namespace OneZ.Finance.Application.CasosDeUso;

/// <summary>
/// Casos de uso de <c>finance.parcelamento</c> — compra ou receita dividida em número
/// <b>determinado</b> de parcelas (diferente de recorrência, que pode não ter fim).
/// </summary>
/// <remarks>
/// <b>Escopo parcial, e deliberado:</b> só a listagem existe. Criar parcelamento e antecipar
/// parcelas são Etapa 3 junto com cartão (D-016), e a antecipação em particular tem regra em
/// aberto (L-03/L-04: o que acontece com juros e com a fatura já fechada). Implementar um
/// palpite aqui produziria número errado em dinheiro — pior que não ter o endpoint.
/// </remarks>
public sealed class ServicoDeParcelamentos(IRepositorioDeParcelamentos parcelamentos)
{
    public async Task<IReadOnlyList<ParcelamentoResposta>> ListarAsync(CancellationToken cancelamento = default)
    {
        var lista = await parcelamentos.ListarComProgressoAsync(cancelamento);

        return [.. lista.Select(item => ParcelamentoResposta.De(item.Parcelamento, item.ParcelasPagas))];
    }
}
