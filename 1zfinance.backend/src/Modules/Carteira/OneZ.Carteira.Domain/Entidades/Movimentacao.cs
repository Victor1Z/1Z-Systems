using OneZ.Carteira.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Carteira.Domain.Entidades;

/// <summary>
/// <c>carteira.movimentacao</c> — o fato original. Tudo o que a tela mostra (quantidade, preço
/// médio, saldo, rentabilidade) é derivado daqui e de mais nada.
/// </summary>
/// <remarks>
/// O par <see cref="Ativo"/> × <see cref="Movimentacao"/> repete o princípio de D-018: não
/// armazenar dado derivado como se fosse dado original. Três compras do mesmo papel são três
/// linhas; o preço médio é uma conta, não uma coluna.
///
/// <b>Provento cabe no mesmo formato</b> em vez de ganhar colunas próprias: registra-se
/// <c>Quantidade = 1</c> e <c>PrecoUnitario = valor recebido</c>, o que faz
/// <see cref="ValorBruto"/> ser exatamente o valor do provento. Ver
/// <see cref="RegistrarProvento"/> — o serviço nunca monta isso à mão. A alternativa seria uma
/// coluna <c>valor_total</c> anulável usada por um único tipo, o que deixaria as outras duas
/// operações com um campo permanentemente vazio.
/// </remarks>
public class Movimentacao : EntidadeBase
{
    private Movimentacao() { }

    /// <summary>
    /// Redundante em relação a <c>Ativo.CarteiraId</c> e mantido de propósito: é o que permite
    /// filtrar, isolar e somar movimentações por carteira sem passar por <c>ativo</c> em toda
    /// consulta. A coerência é garantida por FK composta na configuração do EF.
    /// </summary>
    public Guid CarteiraId { get; private set; }

    public CarteiraDeInvestimentos Carteira { get; private set; } = null!;

    public Guid AtivoId { get; private set; }

    public Ativo Ativo { get; private set; } = null!;

    public TipoMovimentacao Tipo { get; private set; }

    /// <summary>Data do negócio (ou do crédito, no caso de provento) — não a data do lançamento no sistema.</summary>
    public DateOnly Data { get; private set; }

    /// <summary>Fracionária de propósito: cripto se compra em frações, e 0,00000001 BTC é uma posição válida.</summary>
    public decimal Quantidade { get; private set; }

    /// <summary>Preço por unidade. Sugerido pelo provedor de cotação na tela, sempre sobrescrevível pelo usuário.</summary>
    public decimal PrecoUnitario { get; private set; }

    /// <summary>Corretagem, emolumentos, taxa de custódia. Sempre positivo — o sinal é dado pelo <see cref="Tipo"/>.</summary>
    public decimal OutrosCustos { get; private set; }

    public string? Observacao { get; private set; }

    /// <summary>Quantidade × preço, sem custos. Em provento, é o valor recebido.</summary>
    public decimal ValorBruto => Quantidade * PrecoUnitario;

    /// <summary>
    /// O que efetivamente saiu ou entrou do bolso: compra soma os custos ao valor, venda os
    /// subtrai do que foi recebido, provento não tem custo a considerar.
    /// </summary>
    public decimal ValorLiquido => Tipo switch
    {
        TipoMovimentacao.Compra => ValorBruto + OutrosCustos,
        TipoMovimentacao.Venda => ValorBruto - OutrosCustos,
        _ => ValorBruto,
    };

    public static Movimentacao RegistrarNegocio(
        Guid carteiraId,
        Guid ativoId,
        TipoMovimentacao tipo,
        DateOnly data,
        decimal quantidade,
        decimal precoUnitario,
        decimal outrosCustos,
        string? observacao = null)
    {
        ExcecaoDeDominio.Exigir(
            tipo is TipoMovimentacao.Compra or TipoMovimentacao.Venda,
            "Provento é registrado por RegistrarProvento, que não tem quantidade nem preço unitário.");

        ExcecaoDeDominio.Exigir(quantidade > 0, "A quantidade deve ser maior que zero.");
        ExcecaoDeDominio.Exigir(precoUnitario > 0, "O preço unitário deve ser maior que zero.");
        ExcecaoDeDominio.Exigir(outrosCustos >= 0, "Outros custos não podem ser negativos.");

        return new Movimentacao
        {
            CarteiraId = carteiraId,
            AtivoId = ativoId,
            Tipo = tipo,
            Data = data,
            Quantidade = quantidade,
            PrecoUnitario = precoUnitario,
            OutrosCustos = outrosCustos,
            Observacao = LimparObservacao(observacao),
        };
    }

    /// <summary>
    /// Dividendo ou JCP recebido. O usuário informa um valor só — quem traduz isso para o formato
    /// uniforme de <see cref="Movimentacao"/> é este método, e é o único lugar onde a convenção
    /// <c>Quantidade = 1</c> aparece.
    /// </summary>
    public static Movimentacao RegistrarProvento(
        Guid carteiraId,
        Guid ativoId,
        DateOnly data,
        decimal valor,
        string? observacao = null)
    {
        ExcecaoDeDominio.Exigir(valor > 0, "O valor do provento deve ser maior que zero.");

        return new Movimentacao
        {
            CarteiraId = carteiraId,
            AtivoId = ativoId,
            Tipo = TipoMovimentacao.Provento,
            Data = data,
            Quantidade = 1,
            PrecoUnitario = valor,
            OutrosCustos = 0,
            Observacao = LimparObservacao(observacao),
        };
    }

    /// <summary>
    /// Corrige os dados do lançamento. <b>Não muda o tipo nem o ativo</b>: passar uma compra a
    /// venda, ou movê-la para outro papel, reescreve o significado do histórico inteiro —
    /// o caminho correto é excluir e lançar de novo.
    /// </summary>
    public void Atualizar(
        DateOnly data,
        decimal quantidade,
        decimal precoUnitario,
        decimal outrosCustos,
        string? observacao)
    {
        if (Tipo is TipoMovimentacao.Provento)
        {
            ExcecaoDeDominio.Exigir(precoUnitario > 0, "O valor do provento deve ser maior que zero.");

            Data = data;
            PrecoUnitario = precoUnitario;
            Observacao = LimparObservacao(observacao);

            return;
        }

        ExcecaoDeDominio.Exigir(quantidade > 0, "A quantidade deve ser maior que zero.");
        ExcecaoDeDominio.Exigir(precoUnitario > 0, "O preço unitário deve ser maior que zero.");
        ExcecaoDeDominio.Exigir(outrosCustos >= 0, "Outros custos não podem ser negativos.");

        Data = data;
        Quantidade = quantidade;
        PrecoUnitario = precoUnitario;
        OutrosCustos = outrosCustos;
        Observacao = LimparObservacao(observacao);
    }

    private static string? LimparObservacao(string? observacao) =>
        string.IsNullOrWhiteSpace(observacao) ? null : observacao.Trim();
}
