using OneZ.Carteira.Domain.Enums;

namespace OneZ.Carteira.Domain.Cotacoes;

/// <summary>
/// Preço de um papel numa data-hora, como veio da fonte externa.
/// </summary>
/// <param name="Codigo">Ticker consultado, normalizado em maiúsculas.</param>
/// <param name="Nome">Nome do papel, quando a fonte devolve. Serve para completar <c>ativo.nome</c>.</param>
/// <param name="Preco">Último preço negociado, em BRL. Sem multimoeda no MVP (D-020).</param>
/// <param name="VariacaoPercentualNoDia">Variação do dia em pontos percentuais, quando a fonte devolve.</param>
/// <param name="AtualizadoEm">Momento a que o preço se refere, segundo a fonte — não a hora da consulta.</param>
public sealed record Cotacao(
    string Codigo,
    string? Nome,
    decimal Preco,
    decimal? VariacaoPercentualNoDia,
    DateTimeOffset AtualizadoEm);

/// <summary>
/// Fonte de preço para uma classe de ativo.
/// </summary>
/// <remarks>
/// Uma interface e vários implementadores porque <b>nenhuma fonte cobre os cinco tipos</b>: a B3
/// não publica API de cotação para pessoa física (o catálogo oficial é integralmente B2B), então
/// ações/FIIs/ETFs vêm do brapi, cripto viria de outro endpoint do mesmo provedor e Tesouro
/// Direto de um CSV do Tesouro Transparente. Cada um tem formato, autenticação e cadência
/// próprios.
///
/// Mesmo desenho de <c>ILeitorDeExtrato</c> no Finance: cada implementação declara o que
/// reconhece em <see cref="Atende"/>, o roteador pergunta a todas, e suportar uma classe nova é
/// acrescentar uma linha no registro — nem o roteador nem os casos de uso mudam.
///
/// <b>Falha de provedor não é falha de requisição.</b> Todo método devolve ausência em vez de
/// lançar: sem internet, sem token ou com a fonte fora do ar, a carteira continua respondendo com
/// custo, quantidade e preço médio, que são dados próprios. Só o preço atual e o que depende dele
/// aparecem vazios.
/// </remarks>
public interface IProvedorDeCotacao
{
    /// <summary>Nome curto da fonte, para log e diagnóstico. Ex.: <c>brapi</c>.</summary>
    string Fonte { get; }

    bool Atende(TipoAtivo tipoAtivo);

    /// <summary>
    /// Consulta em lote — o dashboard precisa do preço de todos os papéis da carteira de uma vez,
    /// e uma chamada HTTP por ativo estouraria qualquer limite de uso na primeira carteira real.
    /// Códigos que a fonte não conhecer simplesmente não aparecem no resultado.
    /// </summary>
    Task<IReadOnlyDictionary<string, Cotacao>> ObterAsync(
        IReadOnlyCollection<string> codigos,
        CancellationToken cancelamento = default);
}

/// <summary>
/// Ponto único de consulta de preço para os casos de uso: agrupa os códigos por tipo, pergunta ao
/// provedor de cada um e devolve tudo num mapa só.
/// </summary>
/// <remarks>
/// Contrato declarado no <c>Domain</c> e implementado em <c>OneZ.Carteira.Infra.Cotacoes</c> —
/// a <c>Application</c> não conhece HTTP, token nem cache.
/// </remarks>
public interface IConsultaDeCotacoes
{
    /// <param name="ativos">Pares de código e tipo. Tipo sem provedor registrado é ignorado em silêncio.</param>
    /// <returns>Mapa por código, sem entrada para o que não pôde ser cotado.</returns>
    Task<IReadOnlyDictionary<string, Cotacao>> ObterAsync(
        IReadOnlyCollection<(string Codigo, TipoAtivo TipoAtivo)> ativos,
        CancellationToken cancelamento = default);
}
