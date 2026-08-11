namespace OneZ.Carteira.Domain.Enums;

/// <summary>
/// Classe do ativo. É por este eixo que a meta de alocação e o indicador "Comprar?" operam
/// (C-04) — a meta é por classe, não por papel.
/// </summary>
/// <remarks>
/// É também o eixo de roteamento do provedor de cotação: cada tipo tem uma fonte de preço
/// diferente, e nenhuma cobre os cinco. Na primeira entrega (C-01) apenas
/// <see cref="Acao"/>, <see cref="Fii"/> e <see cref="Etf"/> têm provedor; os demais aceitam
/// cadastro e cálculo de custo, mas ficam sem preço atual até o provedor correspondente entrar.
///
/// Gravado como <c>varchar</c> + <c>CHECK</c> com o nome em PascalCase — mesma string no banco,
/// no C# e no JSON do frontend.
/// </remarks>
public enum TipoAtivo
{
    Acao,
    Fii,
    Etf,
    Cripto,
    RendaFixa,
    Outro,
}
