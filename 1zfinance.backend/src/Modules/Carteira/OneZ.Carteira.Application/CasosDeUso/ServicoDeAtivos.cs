using OneZ.Carteira.Application.Contratos;
using OneZ.Carteira.Domain.Cotacoes;
using OneZ.Carteira.Domain.Enums;
using OneZ.Carteira.Domain.Repositorios;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Carteira.Application.CasosDeUso;

/// <summary>
/// Casos de uso de <c>carteira.ativo</c>. Não há criação: o ativo nasce da primeira movimentação
/// (ver <see cref="ServicoDeMovimentacoes"/>), e não há exclusão: ele morre com a última.
/// </summary>
public sealed class ServicoDeAtivos(
    IRepositorioDeAtivos ativos,
    IUnidadeDeTrabalhoCarteira unidadeDeTrabalho,
    SeletorDeCarteira seletor)
{
    public async Task<IReadOnlyList<AtivoResposta>> ListarAsync(
        Guid? carteiraId,
        CancellationToken cancelamento = default)
    {
        var id = await seletor.ResolverAsync(carteiraId, cancelamento);

        var lista = await ativos.ListarDaCarteiraAsync(id, cancelamento);

        return [.. lista.Select(AtivoResposta.De)];
    }

    public async Task<AtivoResposta> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        AtivoResposta.De(await ExigirAtivo(id, cancelamento));

    /// <summary>
    /// Corrige a classificação e o nome do papel. O <b>código não muda</b> — ver
    /// <c>Ativo.Atualizar</c>: ele é a identidade do papel e a chave da cotação.
    /// </summary>
    public async Task<AtivoResposta> AtualizarAsync(
        Guid id,
        TipoAtivo tipoAtivo,
        string? nome,
        CancellationToken cancelamento = default)
    {
        var ativo = await ExigirAtivo(id, cancelamento);

        ativo.Atualizar(tipoAtivo, nome);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return AtivoResposta.De(ativo);
    }

    private async Task<Domain.Entidades.Ativo> ExigirAtivo(Guid id, CancellationToken cancelamento) =>
        await ativos.ObterAsync(id, cancelamento)
        ?? throw ExcecaoDeRecursoNaoEncontrado.De("Ativo");
}

/// <summary>
/// Preço sugerido na tela de nova movimentação — o campo que a especificação descreve como
/// "vindo da API, podendo ser alterado manualmente".
/// </summary>
/// <remarks>
/// Endpoint separado do lançamento de propósito: o preço é preenchido enquanto o usuário digita o
/// código, muito antes de haver o que salvar. Devolver ausência de preço é resposta normal, não
/// erro — a tela deixa o campo em branco e o usuário digita o valor da nota de corretagem, que
/// aliás é o número correto para um negócio já executado.
/// </remarks>
public sealed class ServicoDeCotacoes(IConsultaDeCotacoes cotacoes)
{
    public async Task<CotacaoResposta> ObterAsync(
        string codigo,
        TipoAtivo tipoAtivo,
        CancellationToken cancelamento = default)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(codigo), "Informe o código do ativo.");

        var normalizado = codigo.Trim().ToUpperInvariant();

        var encontradas = await cotacoes.ObterAsync([(normalizado, tipoAtivo)], cancelamento);

        return encontradas.TryGetValue(normalizado, out var cotacao)
            ? new CotacaoResposta(
                cotacao.Codigo,
                cotacao.Nome,
                cotacao.Preco,
                cotacao.VariacaoPercentualNoDia,
                cotacao.AtualizadoEm)
            : new CotacaoResposta(normalizado, null, null, null, null);
    }
}
