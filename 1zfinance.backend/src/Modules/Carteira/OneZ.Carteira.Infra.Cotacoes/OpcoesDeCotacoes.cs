using System.ComponentModel.DataAnnotations;

namespace OneZ.Carteira.Infra.Cotacoes;

/// <summary>
/// Configuração das fontes de preço. Seção <c>Cotacoes</c> do appsettings.
/// </summary>
/// <remarks>
/// <b>Sem <c>[Required]</c> no token de propósito.</b> Ao contrário de <c>Keycloak:Authority</c>,
/// que derruba a subida quando falta, cotação ausente degrada em vez de quebrar: a carteira
/// continua respondendo custo, quantidade e preço médio, que são dados próprios. Exigir o token
/// para a API subir tornaria uma integração externa opcional num requisito de implantação.
///
/// E o token nem sequer é necessário para haver cotação: o brapi atende requisição anônima, com
/// limites bem menores. O token melhora o limite, não liga a funcionalidade.
/// </remarks>
public sealed class OpcoesDeCotacoes
{
    public const string Secao = "Cotacoes";

    public OpcoesDoBrapi Brapi { get; init; } = new();

    /// <summary>
    /// Por quanto tempo um preço já buscado é reaproveitado.
    /// </summary>
    /// <remarks>
    /// Cinco minutos porque o dashboard é aberto e reaberto o tempo todo, e o plano gratuito do
    /// brapi tem limite de requisições por mês — sem cache, dez aberturas de tela numa carteira
    /// de vinte papéis consumiriam duzentas chamadas. Preço de fechamento intradiário com cinco
    /// minutos de atraso não muda nenhuma decisão de quem acompanha carteira de longo prazo.
    /// </remarks>
    [Range(0, 3600)]
    public int SegundosDeCache { get; init; } = 300;
}

public sealed class OpcoesDoBrapi
{
    public string Url { get; init; } = "https://brapi.dev";

    /// <summary>
    /// Token do brapi.dev. Vazio desliga a fonte: nenhuma chamada sai, e todo preço vem como
    /// indisponível. Configure por variável de ambiente
    /// (<c>Cotacoes__Brapi__Token</c>) — não é para versionar em appsettings.
    /// </summary>
    public string Token { get; init; } = string.Empty;

    /// <summary>
    /// Quantos tickers por requisição.
    /// </summary>
    /// <remarks>
    /// <b>O padrão é 1 porque o plano gratuito do brapi só aceita um ativo por requisição</b> —
    /// pedir dois devolve <c>QUOTES_PER_REQUEST_EXCEEDED</c> e a carteira inteira fica sem preço.
    /// O endpoint aceita lista separada por vírgula, e planos pagos liberam mais; quem tiver um
    /// pode subir este número e cortar as chamadas na mesma proporção.
    ///
    /// Com lote 1, uma carteira de vinte papéis custa vinte requisições por consolidado — é o
    /// cache de <see cref="OpcoesDeCotacoes.SegundosDeCache"/> que impede isso de se repetir a
    /// cada abertura de tela.
    /// </remarks>
    [Range(1, 50)]
    public int TamanhoDoLote { get; init; } = 1;

    [Range(1, 60)]
    public int SegundosDeTimeout { get; init; } = 10;
}
