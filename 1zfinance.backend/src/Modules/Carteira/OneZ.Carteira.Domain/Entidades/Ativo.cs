using OneZ.Carteira.Domain.Enums;
using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Carteira.Domain.Entidades;

/// <summary>
/// <c>carteira.ativo</c> — um papel dentro de uma carteira (PETR4, HGLG11, BTC…).
/// </summary>
/// <remarks>
/// <b>Não guarda quantidade, preço médio nem saldo</b>, pelo mesmo motivo que <c>finance.conta</c>
/// não guarda <c>SaldoAtual</c> (D-018): tudo isso é derivado das movimentações e se
/// dessincroniza no primeiro lançamento retroativo ou na primeira correção de uma compra antiga.
/// Quem calcula é a <c>CalculadoraDePosicao</c>, sempre a partir do histórico completo.
///
/// O que sobra aqui é o que <i>não</i> é derivável: a identidade do papel e a classe a que ele
/// pertence. O ativo nasce implicitamente na primeira movimentação — o usuário informa tipo e
/// código na tela de lançamento, não num cadastro separado.
/// </remarks>
public class Ativo : EntidadeBase
{
    private Ativo() { }

    public Guid CarteiraId { get; private set; }

    public CarteiraDeInvestimentos Carteira { get; private set; } = null!;

    /// <summary>
    /// Ticker normalizado em maiúsculas (<c>PETR4</c>, <c>HGLG11</c>). É a chave que vai ao
    /// provedor de cotação, e é única dentro da carteira.
    /// </summary>
    public string Codigo { get; private set; } = null!;

    public TipoAtivo TipoAtivo { get; private set; }

    /// <summary>Razão social ou nome do papel, preenchido pelo provedor quando ele devolve. Puramente exibição.</summary>
    public string? Nome { get; private set; }

    public ICollection<Movimentacao> Movimentacoes { get; private set; } = [];

    public static Ativo Criar(Guid carteiraId, string codigo, TipoAtivo tipoAtivo, string? nome = null)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(codigo), "O código do ativo é obrigatório.");

        return new Ativo
        {
            CarteiraId = carteiraId,
            Codigo = NormalizarCodigo(codigo),
            TipoAtivo = tipoAtivo,
            Nome = string.IsNullOrWhiteSpace(nome) ? null : nome.Trim(),
        };
    }

    /// <summary>
    /// O código <b>não</b> é alterável: ele é a identidade do papel e a chave usada no provedor de
    /// cotação. Trocar PETR4 por VALE3 num ativo com histórico reescreveria o significado de todas
    /// as movimentações já lançadas — o caminho certo é cadastrar o outro papel.
    /// </summary>
    public void Atualizar(TipoAtivo tipoAtivo, string? nome)
    {
        TipoAtivo = tipoAtivo;
        Nome = string.IsNullOrWhiteSpace(nome) ? null : nome.Trim();
    }

    /// <summary>Preenche o nome vindo do provedor sem sobrescrever o que o usuário já tenha informado.</summary>
    public void CompletarNome(string? nomeDoProvedor)
    {
        if (Nome is null && !string.IsNullOrWhiteSpace(nomeDoProvedor))
        {
            Nome = nomeDoProvedor.Trim();
        }
    }

    public static string NormalizarCodigo(string codigo) => codigo.Trim().ToUpperInvariant();
}
