namespace OneZ.Carteira.Domain.Enums;

/// <summary>
/// O que a movimentação fez com a posição (C-02).
/// </summary>
/// <remarks>
/// Eventos societários — desdobramento, grupamento, bonificação — ficam fora desta entrega.
/// Eles alteram quantidade e preço médio <b>sem</b> dinheiro entrando ou saindo, e por isso não
/// cabem em nenhum dos três valores abaixo: exigem um tipo próprio e uma regra própria na
/// <c>CalculadoraDePosicao</c>, não um <c>if</c> a mais.
/// </remarks>
public enum TipoMovimentacao
{
    /// <summary>Aumenta a quantidade e o custo total. Os custos de corretagem entram no custo de aquisição.</summary>
    Compra,

    /// <summary>
    /// Reduz a quantidade e baixa o custo pelo <b>preço médio</b>, não pelo preço de venda —
    /// é o que mantém o preço médio da posição remanescente inalterado (método do custo médio).
    /// </summary>
    Venda,

    /// <summary>
    /// Dividendo ou JCP. Não altera quantidade nem custo: entra na rentabilidade como retorno
    /// realizado. Sem isso, a rentabilidade de quem tem FII fica sistematicamente subestimada.
    /// </summary>
    Provento,
}
