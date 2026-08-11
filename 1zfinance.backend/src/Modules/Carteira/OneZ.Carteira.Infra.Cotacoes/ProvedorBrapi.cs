using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OneZ.Carteira.Domain.Cotacoes;
using OneZ.Carteira.Domain.Enums;

namespace OneZ.Carteira.Infra.Cotacoes;

/// <summary>
/// Preço de ações, FIIs e ETFs pela <c>brapi.dev</c> — <c>GET /api/quote/{tickers}</c>.
/// </summary>
/// <remarks>
/// É a fonte escolhida porque a B3 <b>não publica API de cotação para pessoa física</b>: o
/// catálogo oficial dela é integralmente B2B, contratado por gerente de relacionamento, e cobre
/// custódia e liquidação — não existe endpoint de "preço atual do ativo X". O brapi é não oficial
/// e agrega dados de CVM/BCB.
///
/// Cobre <see cref="TipoAtivo.Acao"/>, <see cref="TipoAtivo.Fii"/> e <see cref="TipoAtivo.Etf"/>
/// nesta entrega (C-01). Cripto e Tesouro Direto têm endpoints próprios no mesmo provedor
/// (<c>/api/v2/crypto</c> e <c>/api/v2/treasury/list</c>, este último exigindo plano pago) e
/// entram como implementações irmãs desta interface, sem alterar nada aqui.
///
/// <b>Nunca lança.</b> Sem token, sem rede ou com a fonte fora do ar, devolve o que conseguiu —
/// possivelmente nada. Quem chama trata ausência de preço como estado normal da tela, e é por
/// isso que a carteira continua utilizável offline.
/// </remarks>
public sealed class ProvedorBrapi(
    HttpClient http,
    IOptions<OpcoesDeCotacoes> opcoes,
    ILogger<ProvedorBrapi> log) : IProvedorDeCotacao
{
    /// <summary>
    /// Trava do aviso de token ausente. Estático porque o cliente tipado é transiente: sem isso o
    /// aviso sairia a cada consolidado, e uma configuração faltando não é um evento recorrente.
    /// </summary>
    private static int _avisouSemToken;

    private readonly OpcoesDoBrapi _opcoes = opcoes.Value.Brapi;

    public string Fonte => "brapi";

    public bool Atende(TipoAtivo tipoAtivo) =>
        tipoAtivo is TipoAtivo.Acao or TipoAtivo.Fii or TipoAtivo.Etf;

    public async Task<IReadOnlyDictionary<string, Cotacao>> ObterAsync(
        IReadOnlyCollection<string> codigos,
        CancellationToken cancelamento = default)
    {
        var encontradas = new Dictionary<string, Cotacao>(StringComparer.OrdinalIgnoreCase);

        if (codigos.Count == 0)
        {
            return encontradas;
        }

        // Sem token a consulta é tentada assim mesmo: o brapi atende requisição anônima, com
        // limites menores. Curto-circuitar aqui deixaria o módulo sem preço nenhum numa situação
        // em que ele funcionaria — a degradação é do provedor, e é ele quem decide recusar.
        // O aviso sai uma vez por processo para não virar ruído a cada consolidado.
        if (string.IsNullOrWhiteSpace(_opcoes.Token) && Interlocked.Exchange(ref _avisouSemToken, 1) == 0)
        {
            log.LogWarning(
                "Token do brapi não configurado (Cotacoes__Brapi__Token). As cotações seguem pelo "
                + "acesso anônimo, sujeito a limites bem menores de requisição.");
        }

        foreach (var lote in DividirEmLotes(codigos, _opcoes.TamanhoDoLote))
        {
            cancelamento.ThrowIfCancellationRequested();

            foreach (var (codigo, cotacao) in await ConsultarLoteAsync(lote, cancelamento))
            {
                encontradas[codigo] = cotacao;
            }
        }

        return encontradas;
    }

    private async Task<IReadOnlyDictionary<string, Cotacao>> ConsultarLoteAsync(
        IReadOnlyList<string> lote,
        CancellationToken cancelamento)
    {
        var vazio = new Dictionary<string, Cotacao>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var resposta = await http.GetAsync($"/api/quote/{string.Join(',', lote)}", cancelamento);

            if (!resposta.IsSuccessStatusCode)
            {
                log.LogWarning(
                    "brapi respondeu {Status} para {Tickers}. Os ativos ficam sem preço atual.",
                    (int)resposta.StatusCode,
                    string.Join(',', lote));

                return vazio;
            }

            var corpo = await resposta.Content.ReadFromJsonAsync<RespostaDeCotacao>(cancelamento);

            if (corpo?.Results is null)
            {
                return vazio;
            }

            return corpo.Results
                .Where(item => item.Symbol is not null && item.RegularMarketPrice is not null)
                .ToDictionary(
                    item => item.Symbol!.ToUpperInvariant(),
                    item => new Cotacao(
                        item.Symbol!.ToUpperInvariant(),
                        item.LongName ?? item.ShortName,
                        item.RegularMarketPrice!.Value,
                        item.RegularMarketChangePercent,
                        item.RegularMarketTime ?? DateTimeOffset.UtcNow),
                    StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception excecao) when (excecao is HttpRequestException or TaskCanceledException)
        {
            // Rede fora, DNS falhando, timeout: nada disso deve derrubar a requisição do usuário.
            // Ver a nota de degradação em IProvedorDeCotacao.
            log.LogWarning(
                excecao,
                "Falha ao consultar o brapi para {Tickers}. Os ativos ficam sem preço atual.",
                string.Join(',', lote));

            return vazio;
        }
    }

    private static IEnumerable<IReadOnlyList<string>> DividirEmLotes(
        IReadOnlyCollection<string> codigos,
        int tamanho) =>
        codigos.Chunk(tamanho).Select(lote => (IReadOnlyList<string>)lote);

    /// <summary>Recorte do payload do brapi — só os campos que o módulo usa.</summary>
    private sealed record RespostaDeCotacao(
        [property: JsonPropertyName("results")] IReadOnlyList<ItemDeCotacao>? Results);

    private sealed record ItemDeCotacao(
        [property: JsonPropertyName("symbol")] string? Symbol,
        [property: JsonPropertyName("shortName")] string? ShortName,
        [property: JsonPropertyName("longName")] string? LongName,
        [property: JsonPropertyName("regularMarketPrice")] decimal? RegularMarketPrice,
        [property: JsonPropertyName("regularMarketChangePercent")] decimal? RegularMarketChangePercent,
        [property: JsonPropertyName("regularMarketTime")] DateTimeOffset? RegularMarketTime);
}
