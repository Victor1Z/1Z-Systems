using OneZ.Carteira.Application.Contratos;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Domain.Repositorios;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Carteira.Application.CasosDeUso;

/// <summary>
/// Metas de alocação por classe de ativo (C-04) — o insumo do indicador "Comprar?".
/// </summary>
public sealed class ServicoDeAlocacao(
    IRepositorioDeAlocacoesIdeais alocacoes,
    IRepositorioDeCarteiras carteiras,
    IUnidadeDeTrabalhoCarteira unidadeDeTrabalho,
    SeletorDeCarteira seletor)
{
    public async Task<IReadOnlyList<MetaDaClasse>> ListarAsync(
        Guid? carteiraId,
        CancellationToken cancelamento = default)
    {
        var id = await seletor.ResolverAsync(carteiraId, cancelamento);

        var lista = await alocacoes.ListarDaCarteiraAsync(id, cancelamento);

        return [.. lista.Select(meta => new MetaDaClasse(meta.TipoAtivo, meta.PercentualIdeal))];
    }

    /// <summary>
    /// Substitui a alocação inteira da carteira. Classe ausente da lista tem a meta removida;
    /// classe presente é criada ou atualizada.
    /// </summary>
    /// <remarks>
    /// A soma dos percentuais <b>não</b> é obrigada a fechar 100%. Exigir isso travaria o
    /// cadastro no meio — quem quer definir só "30% em FIIs" e pensar no resto depois seria
    /// impedido de salvar. O aviso de soma diferente de 100 é da tela; o banco aceita.
    ///
    /// Percentual zero é tratado como remoção, não como meta de 0%: são a mesma intenção na
    /// prática, e guardar a linha faria a classe aparecer no dashboard com "Comprar? não" para
    /// sempre.
    /// </remarks>
    public async Task<IReadOnlyList<MetaDaClasse>> DefinirAsync(
        Guid? carteiraId,
        DadosDaAlocacao dados,
        CancellationToken cancelamento = default)
    {
        var id = await seletor.ResolverAsync(carteiraId, cancelamento);

        _ = await carteiras.ObterAsync(id, cancelamento)
            ?? throw ExcecaoDeRecursoNaoEncontrado.De("Carteira");

        var duplicadas = dados.Metas
            .GroupBy(meta => meta.TipoAtivo)
            .Where(grupo => grupo.Count() > 1)
            .Select(grupo => grupo.Key.ToString())
            .ToList();

        ExcecaoDeDominio.Exigir(
            duplicadas.Count == 0,
            $"Classe de ativo repetida na alocação: {string.Join(", ", duplicadas)}.");

        var existentes = await alocacoes.ListarDaCarteiraAsync(id, cancelamento);
        var informadas = dados.Metas.Where(meta => meta.PercentualIdeal > 0).ToList();
        var tiposInformados = informadas.Select(meta => meta.TipoAtivo).ToHashSet();

        foreach (var obsoleta in existentes.Where(meta => !tiposInformados.Contains(meta.TipoAtivo)))
        {
            alocacoes.Remover(obsoleta);
        }

        foreach (var meta in informadas)
        {
            var existente = existentes.FirstOrDefault(atual => atual.TipoAtivo == meta.TipoAtivo);

            if (existente is null)
            {
                alocacoes.Adicionar(AlocacaoIdeal.Criar(id, meta.TipoAtivo, meta.PercentualIdeal));
            }
            else
            {
                existente.DefinirPercentual(meta.PercentualIdeal);
            }
        }

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return [.. informadas.OrderBy(meta => meta.TipoAtivo)];
    }
}
