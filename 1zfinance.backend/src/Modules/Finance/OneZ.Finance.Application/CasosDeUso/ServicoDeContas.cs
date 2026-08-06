using OneZ.Finance.Application.Contratos;
using OneZ.Finance.Application.Tempo;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Repositorios;
using OneZ.SharedKernel.Autenticacao;
using OneZ.SharedKernel.Excecoes;
using OneZ.SharedKernel.Tempo;

namespace OneZ.Finance.Application.CasosDeUso;

/// <summary>
/// Casos de uso de <c>finance.conta</c> — um por método público.
/// </summary>
/// <remarks>
/// Agrupados por recurso, e não uma classe por método, porque compartilham exatamente as mesmas
/// dependências e as mesmas invariantes: seis classes com o mesmo construtor não separariam nada
/// que já não esteja separado pelo nome do método.
/// </remarks>
public sealed class ServicoDeContas(
    IRepositorioDeContas contas,
    IRepositorioDeTransacoes transacoes,
    IConsultasFinanceiras consultas,
    IUnidadeDeTrabalhoFinance unidadeDeTrabalho,
    IUsuarioAtual usuarioAtual,
    IRelogio relogio)
{
    public async Task<IReadOnlyList<ContaResposta>> ListarAsync(CancellationToken cancelamento = default)
    {
        var lista = await contas.ListarAsync(cancelamento);

        return [.. lista.Select(ContaResposta.De)];
    }

    public async Task<ContaResposta> ObterAsync(Guid id, CancellationToken cancelamento = default) =>
        ContaResposta.De(await ExigirConta(id, cancelamento));

    public async Task<ContaResposta> CriarAsync(DadosDaConta dados, CancellationToken cancelamento = default)
    {
        var conta = Conta.Criar(
            ExigirUsuario(),
            dados.Nome,
            dados.TipoConta,
            dados.Instituicao,
            dados.SaldoInicial,
            dados.DataSaldoInicial,
            dados.ConsiderarNoPatrimonio);

        if (!dados.Ativa)
        {
            conta.Inativar();
        }

        contas.Adicionar(conta);

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return ContaResposta.De(conta);
    }

    public async Task<ContaResposta> AtualizarAsync(
        Guid id,
        DadosDaConta dados,
        CancellationToken cancelamento = default)
    {
        var conta = await ExigirConta(id, cancelamento);

        conta.Atualizar(
            dados.Nome,
            dados.TipoConta,
            dados.Instituicao,
            dados.SaldoInicial,
            dados.DataSaldoInicial,
            dados.ConsiderarNoPatrimonio);

        // `Ativa` não entra em Conta.Atualizar: ativar e inativar são transições de estado com
        // efeito próprio, não campo de formulário.
        if (dados.Ativa)
        {
            conta.Reativar();
        }
        else
        {
            conta.Inativar();
        }

        await unidadeDeTrabalho.SalvarAsync(cancelamento);

        return ContaResposta.De(conta);
    }

    /// <summary>
    /// "Excluir" uma conta é <b>inativá-la</b> quando ela já tem histórico. É o que a própria
    /// entidade documenta: apagar a linha invalidaria o saldo de todo período passado e deixaria
    /// transações órfãs. Conta sem nenhuma transação é apagada de fato — aí não há histórico a
    /// proteger, e um cadastro errado não precisa virar lixo permanente na lista.
    /// </summary>
    public async Task ExcluirAsync(Guid id, CancellationToken cancelamento = default)
    {
        var conta = await ExigirConta(id, cancelamento);

        if (await transacoes.ExisteComContaAsync(id, cancelamento))
        {
            conta.Inativar();
        }
        else
        {
            contas.Remover(conta);
        }

        await unidadeDeTrabalho.SalvarAsync(cancelamento);
    }

    /// <summary>
    /// Saldo sempre calculado (D-018), nunca lido de uma coluna. Devolve os dois números
    /// separados: atual (só liquidado) e projetado (com previstos e pendentes).
    /// </summary>
    public async Task<SaldoContaResposta> ObterSaldoAsync(Guid id, CancellationToken cancelamento = default)
    {
        var conta = await ExigirConta(id, cancelamento);
        var hoje = relogio.Hoje(FusoDaPlataforma.Padrao);

        var saldo = await consultas.ObterSaldoDaContaAsync(conta.Id, hoje, cancelamento)
            ?? throw ExcecaoDeRecursoNaoEncontrado.De("Conta");

        return SaldoContaResposta.De(saldo);
    }

    private async Task<Conta> ExigirConta(Guid id, CancellationToken cancelamento) =>
        await contas.ObterAsync(id, cancelamento)
        ?? throw ExcecaoDeRecursoNaoEncontrado.De("Conta");

    private Guid ExigirUsuario() =>
        usuarioAtual.Id ?? throw new ExcecaoDeDominio("Requisição sem usuário autenticado.");
}
