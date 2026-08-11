using OneZ.SharedKernel.Entidades;
using OneZ.SharedKernel.Excecoes;

namespace OneZ.Carteira.Domain.Entidades;

/// <summary>
/// <c>carteira.carteira</c> — entidade de topo do módulo.
/// </summary>
/// <remarks>
/// O usuário pode ter <b>várias</b> carteiras e alternar entre elas; cada uma tem o seu próprio
/// conjunto de ativos e movimentações, isolados entre si. É um nível a mais de isolamento do que
/// o resto da plataforma usa: <c>usuário → carteira → ativo/movimentação</c>. Por isso
/// <see cref="Ativo"/> e <see cref="Movimentacao"/> referenciam <c>carteira_id</c>, e não
/// <c>usuario_id</c> direto.
///
/// A carteira <b>selecionada</b> não é guardada aqui (C-06): é preferência do usuário, vive em
/// <c>core.preferencia_usuario</c> sob a chave <c>carteira.carteiraSelecionada</c>. Guardá-la
/// nesta tabela como um booleano exigiria desmarcar a anterior a cada troca — duas escritas onde
/// uma basta, e um estado inconsistente possível no meio.
///
/// O nome da classe não é <c>Carteira</c> porque isso colidiria com o namespace
/// <c>OneZ.Carteira</c>: o compilador resolveria o identificador para o namespace, não para a
/// entidade. A tabela continua sendo <c>carteira.carteira</c>.
/// </remarks>
public class CarteiraDeInvestimentos : EntidadeBase, IPertenceAoUsuario
{
    private CarteiraDeInvestimentos() { }

    public Guid UsuarioId { get; private set; }

    public string Nome { get; private set; } = null!;

    public string? Descricao { get; private set; }

    /// <summary>
    /// Carteira encerrada sai do seletor sem perder histórico — mesmo princípio de
    /// <c>finance.conta</c>: apagar invalidaria todo o custo acumulado.
    /// </summary>
    public bool Ativa { get; private set; } = true;

    public ICollection<Ativo> Ativos { get; private set; } = [];

    public ICollection<AlocacaoIdeal> AlocacoesIdeais { get; private set; } = [];

    public static CarteiraDeInvestimentos Criar(Guid usuarioId, string nome, string? descricao)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(nome), "O nome da carteira é obrigatório.");

        return new CarteiraDeInvestimentos
        {
            UsuarioId = usuarioId,
            Nome = nome.Trim(),
            Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim(),
            Ativa = true,
        };
    }

    public void Atualizar(string nome, string? descricao)
    {
        ExcecaoDeDominio.Exigir(!string.IsNullOrWhiteSpace(nome), "O nome da carteira é obrigatório.");

        Nome = nome.Trim();
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
    }

    public void Inativar() => Ativa = false;

    public void Reativar() => Ativa = true;
}
