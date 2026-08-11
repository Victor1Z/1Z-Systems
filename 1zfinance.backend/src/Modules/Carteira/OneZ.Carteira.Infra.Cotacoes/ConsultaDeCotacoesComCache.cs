using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using OneZ.Carteira.Domain.Cotacoes;
using OneZ.Carteira.Domain.Enums;

namespace OneZ.Carteira.Infra.Cotacoes;

/// <summary>
/// Ponto único de consulta de preço: resolve o cache, agrupa o que sobrou por tipo de ativo e
/// pergunta ao provedor de cada grupo.
/// </summary>
/// <remarks>
/// O cache é <b>global, não por usuário</b>: o preço de PETR4 é o mesmo para todo mundo, e
/// segmentá-lo por usuário multiplicaria as chamadas externas pelo número de pessoas usando o
/// sistema sem nenhum ganho — cotação não é dado pessoal.
///
/// A chave inclui a fonte porque dois provedores podem cobrir o mesmo código com preços de
/// origens diferentes (por exemplo, um ETF listado que também apareça numa fonte de cripto): sem
/// isso, qual dos dois responde dependeria de quem chegou primeiro ao cache.
/// </remarks>
public sealed class ConsultaDeCotacoesComCache(
    IEnumerable<IProvedorDeCotacao> provedores,
    IMemoryCache cache,
    IOptions<OpcoesDeCotacoes> opcoes) : IConsultaDeCotacoes
{
    private readonly IReadOnlyList<IProvedorDeCotacao> _provedores = [.. provedores];

    public async Task<IReadOnlyDictionary<string, Cotacao>> ObterAsync(
        IReadOnlyCollection<(string Codigo, TipoAtivo TipoAtivo)> ativos,
        CancellationToken cancelamento = default)
    {
        var resultado = new Dictionary<string, Cotacao>(StringComparer.OrdinalIgnoreCase);

        if (ativos.Count == 0)
        {
            return resultado;
        }

        var validade = TimeSpan.FromSeconds(opcoes.Value.SegundosDeCache);

        // Um mesmo código pode aparecer em várias carteiras do mesmo consolidado; distinct evita
        // pedir o mesmo ticker duas vezes na mesma requisição.
        var pendentesPorProvedor = new Dictionary<IProvedorDeCotacao, HashSet<string>>();

        foreach (var (codigo, tipoAtivo) in ativos.DistinctBy(ativo => ativo.Codigo.ToUpperInvariant()))
        {
            var provedor = _provedores.FirstOrDefault(candidato => candidato.Atende(tipoAtivo));

            // Classe sem provedor nesta entrega (cripto, renda fixa, outros) sai em silêncio: não
            // é falha, é escopo. A tela mostra a posição sem preço atual.
            if (provedor is null)
            {
                continue;
            }

            var normalizado = codigo.ToUpperInvariant();

            if (cache.TryGetValue(MontarChave(provedor.Fonte, normalizado), out Cotacao? emCache) && emCache is not null)
            {
                resultado[normalizado] = emCache;
                continue;
            }

            if (!pendentesPorProvedor.TryGetValue(provedor, out var pendentes))
            {
                pendentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                pendentesPorProvedor[provedor] = pendentes;
            }

            pendentes.Add(normalizado);
        }

        foreach (var (provedor, pendentes) in pendentesPorProvedor)
        {
            var cotacoes = await provedor.ObterAsync([.. pendentes], cancelamento);

            foreach (var (codigo, cotacao) in cotacoes)
            {
                // Só o que voltou entra no cache. Código inexistente não é memorizado como
                // "sem preço": um ticker recém-listado passaria a nunca mais ser consultado.
                cache.Set(MontarChave(provedor.Fonte, codigo), cotacao, validade);

                resultado[codigo] = cotacao;
            }
        }

        return resultado;
    }

    private static string MontarChave(string fonte, string codigo) => $"cotacao:{fonte}:{codigo}";
}
