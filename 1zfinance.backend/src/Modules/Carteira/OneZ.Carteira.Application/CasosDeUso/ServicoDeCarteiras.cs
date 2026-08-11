using OneZ.Carteira.Application.Contratos;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Domain.Repositorios;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Carteira.Application.CasosDeUso;

/// <summary>
/// Casos de uso de <c>carteira.carteira</c> — o seletor de carteira da interface.
/// </summary>
public sealed class ServicoDeCarteiras(
    IRepositorioDeCarteiras carteiras,
    IRepositorioDeMovimentacoes movimentacoes,
    IUnidadeDeTrabalhoCarteira unidadeDeTrabalho,
    SeletorDeCarteira seletor,
    IUsuarioAtual usuarioAtual)
{
    public async Task<IReadOnlyList<CarteiraResposta>> ListarAsync(CancellationToken cancelamento = default)
    {
        var lista = await carteiras.ListarAsync(cancelamento);
        var selecionada = await seletor.ObterSelecionadaAsync(cancelamento);

        return [.. lista.Select(carteira => CarteiraResposta.De(carteira, carteira.Id == selecionada))];
    }

    public async Task<CarteiraResposta> ObterAsync(Guid id, CancellationToken cancelamento = default)
    {
        var carteira = await ExigirCarteira(id, cancelamento);
        var selecionada = await seletor.ObterSelecionadaAsync(cancelamento);

        return CarteiraResposta.De(carteira, carteira.Id == selecionada);
    }

    /// <summary>
    /// A carteira recém-criada passa a ser a selecionada. Criar uma carteira é sempre o começo de
    /// um trabalho nela — deixar o usuário no contexto anterior obrigaria a um segundo clique que
    /// não tem nenhum caso de uso legítimo.
    /// </summary>
    public async Task<CarteiraResposta> CriarAsync(
        DadosDaCarteira dados,
        CancellationToken cancelamento = default)
    {
        var carteira = CarteiraDeInvestimentos.Criar(ExigirUsuario(), dados.Nome, dados.Descricao);

        if (!dados.Ativa)
        {
            carteira.Inativar();
        }

        carteiras.Adicionar(carteira);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);
        await seletor.SelecionarAsync(carteira.Id, cancelamento);

        return CarteiraResposta.De(carteira, selecionada: true);
    }

    public async Task<CarteiraResposta> AtualizarAsync(
        Guid id,
        DadosDaCarteira dados,
        CancellationToken cancelamento = default)
    {
        var carteira = await ExigirCarteira(id, cancelamento);

        carteira.Atualizar(dados.Nome, dados.Descricao);

        // Ativar e inativar são transições de estado, não campo de formulário — mesma separação
        // feita em ServicoDeContas do Finance.
        if (dados.Ativa)
        {
            carteira.Reativar();
        }
        else
        {
            carteira.Inativar();
        }

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        var selecionada = await seletor.ObterSelecionadaAsync(cancelamento);

        return CarteiraResposta.De(carteira, carteira.Id == selecionada);
    }

    /// <summary>
    /// Carteira com histórico é <b>inativada</b>, não apagada — apagá-la levaria junto todo o
    /// custo, todas as movimentações e a rentabilidade apurada, que é exatamente o registro que
    /// justifica o módulo existir. Carteira sem nenhuma movimentação é removida de fato: aí não
    /// há histórico a proteger, e um cadastro errado não precisa poluir o seletor para sempre.
    /// </summary>
    public async Task ExcluirAsync(Guid id, CancellationToken cancelamento = default)
    {
        var carteira = await ExigirCarteira(id, cancelamento);

        if (await movimentacoes.ExisteNaCarteiraAsync(id, cancelamento))
        {
            carteira.Inativar();
        }
        else
        {
            carteiras.Remover(carteira);
        }

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        // A preferência não pode continuar apontando para o que acabou de sair de circulação.
        // Limpar em vez de escolher outra: quem resolve a ausência é o seletor, que já cai na
        // primeira carteira disponível.
        var selecionada = await seletor.ObterSelecionadaAsync(cancelamento);

        if (selecionada == id)
        {
            await seletor.LimparSelecaoAsync(cancelamento);
        }
    }

    /// <summary>Troca a carteira ativa do usuário. Ver <see cref="SeletorDeCarteira"/>.</summary>
    public async Task<CarteiraResposta> SelecionarAsync(Guid id, CancellationToken cancelamento = default)
    {
        var carteira = await ExigirCarteira(id, cancelamento);

        ExcecaoDeDominio.Exigir(carteira.Ativa, "Não é possível selecionar uma carteira encerrada.");

        await seletor.SelecionarAsync(carteira.Id, cancelamento);

        return CarteiraResposta.De(carteira, selecionada: true);
    }

    private async Task<CarteiraDeInvestimentos> ExigirCarteira(Guid id, CancellationToken cancelamento) =>
        await carteiras.ObterAsync(id, cancelamento)
        ?? throw ExcecaoDeRecursoNaoEncontrado.De("Carteira");

    private Guid ExigirUsuario() =>
        usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");
}
