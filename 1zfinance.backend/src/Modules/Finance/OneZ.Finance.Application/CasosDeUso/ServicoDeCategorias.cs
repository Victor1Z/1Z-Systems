using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Repositorios;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Finance.Application.CasosDeUso;

/// <summary>Casos de uso de <c>finance.categoria</c>. Ver a nota de agrupamento em <see cref="ServicoDeContas"/>.</summary>
public sealed class ServicoDeCategorias(
    IRepositorioDeCategorias categorias,
    IRepositorioDeTransacoes transacoes,
    IUnidadeDeTrabalhoFinance unidadeDeTrabalho,
    IUsuarioAtual usuarioAtual)
{
    public async Task<IReadOnlyList<CategoriaResposta>> ListarAsync(CancellationToken cancelamento = default)
    {
        var lista = await categorias.ListarAsync(cancelamento);

        return [.. lista.Select(CategoriaResposta.De)];
    }

    public async Task<CategoriaResposta> CriarAsync(
        DadosDaCategoria dados,
        CancellationToken cancelamento = default)
    {
        var categoria = Categoria.Criar(
            ExigirUsuario(),
            dados.Nome,
            dados.TipoCategoria,
            categoriaPaiId: null,
            dados.Cor,
            dados.Icone);

        // Passa pelo setter de hierarquia em vez do parâmetro do Criar: é ele que valida
        // "subcategoria tem o mesmo tipo do pai" e "categoria não é pai de si mesma".
        await DefinirPaiAsync(categoria, dados.CategoriaPaiId, cancelamento);

        if (!dados.Ativa)
        {
            categoria.Inativar();
        }

        categorias.Adicionar(categoria);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return CategoriaResposta.De(categoria);
    }

    public async Task<CategoriaResposta> AtualizarAsync(
        Guid id,
        DadosDaCategoria dados,
        CancellationToken cancelamento = default)
    {
        var categoria = await ExigirCategoria(id, cancelamento);

        categoria.Atualizar(dados.Nome, dados.Cor, dados.Icone);

        await DefinirPaiAsync(categoria, dados.CategoriaPaiId, cancelamento);

        if (dados.Ativa)
        {
            categoria.Reativar();
        }
        else
        {
            categoria.Inativar();
        }

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return CategoriaResposta.De(categoria);
    }

    /// <summary>
    /// Categoria em uso é inativada, não apagada: apagá-la deixaria transações antigas sem
    /// classificação e mudaria relatório de período já fechado. Sem uso e sem filhas, é
    /// removida de fato.
    /// </summary>
    public async Task ExcluirAsync(Guid id, CancellationToken cancelamento = default)
    {
        var categoria = await ExigirCategoria(id, cancelamento);

        var emUso = await transacoes.ExisteComCategoriaAsync(id, cancelamento)
            || await categorias.TemFilhasAsync(id, cancelamento);

        if (emUso)
        {
            categoria.Inativar();
        }
        else
        {
            categorias.Remover(categoria);
        }

        await unidadeDeTrabalho.SalvarAsync(cancelamento);
    }

    /// <summary>
    /// Fecha o ciclo longo que a entidade não consegue enxergar sozinha (A → B → A): a
    /// <see cref="Categoria"/> valida "pai de si mesma", mas percorrer a árvore exige
    /// repositório, e por isso a verificação mora aqui.
    /// </summary>
    private async Task DefinirPaiAsync(Categoria categoria, Guid? paiId, CancellationToken cancelamento)
    {
        if (paiId is null)
        {
            categoria.DefinirCategoriaPai(null, null);
            return;
        }

        var pai = await categorias.ObterAsync(paiId.Value, cancelamento);

        if (pai is null)
        {
            throw new ExcecaoDeValidacao("categoriaPaiId", "Categoria pai não encontrada.");
        }

        await ExigirSemCiclo(categoria.Id, pai, cancelamento);

        categoria.DefinirCategoriaPai(pai.Id, pai.TipoCategoria);
    }

    private async Task ExigirSemCiclo(Guid idDaCategoria, Categoria pai, CancellationToken cancelamento)
    {
        var atual = pai;

        // A profundidade real é de 2 ou 3 níveis; a trava de 20 existe só para o caso de o banco
        // já conter um ciclo gravado antes desta validação existir.
        for (var nivel = 0; nivel < 20 && atual is not null; nivel++)
        {
            if (atual.Id == idDaCategoria)
            {
                throw new ExcecaoDeValidacao(
                    "categoriaPaiId",
                    "Esta categoria é ancestral da categoria pai escolhida — isso criaria um ciclo.");
            }

            atual = atual.CategoriaPaiId is null
                ? null
                : await categorias.ObterAsync(atual.CategoriaPaiId.Value, cancelamento);
        }
    }

    private async Task<Categoria> ExigirCategoria(Guid id, CancellationToken cancelamento) =>
        await categorias.ObterAsync(id, cancelamento)
        ?? throw ExcecaoDeRecursoNaoEncontrado.De("Categoria");

    private Guid ExigirUsuario() =>
        usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");
}
