using Microsoft.EntityFrameworkCore;
using OneZ.Carteira.Domain.Entidades;
using OneZ.Carteira.Infra.Data.Persistencia;
using OneZ.SharedKernel.Modulos;

namespace OneZ.Carteira.Infra.Data.Modulo;

/// <summary>
/// O que o 1Z Carteira publica para o núcleo: identidade, permissões e os dados iniciais de um
/// usuário novo.
/// </summary>
/// <remarks>
/// Contraparte de <c>moduloCarteira</c> em
/// <c>1zfinance.frontend/src/modules/carteira/index.ts</c>. Os <b>códigos</b> são os mesmos dos
/// dois lados — o frontend esconde botões por eles —, mas o mapa de perfil só existe aqui.
///
/// Vive no <c>Infra.Data</c> porque preparar o usuário grava uma carteira; o Core só conhece a
/// interface no SharedKernel e nunca a string <c>"carteira"</c>.
/// </remarks>
public sealed class ManifestoDaCarteira(CarteiraDbContext contexto) : IModuloDaPlataforma
{
    /// <summary>Nome da carteira criada no primeiro acesso. O usuário renomeia à vontade depois.</summary>
    private const string NomeDaCarteiraInicial = "Minha carteira";

    public string Codigo => "carteira";

    public string Nome => "1Z Carteira";

    public string Descricao => "Carteira de investimentos: ativos, movimentações, rentabilidade e alocação.";

    public string Versao => "0.1.0";

    /// <summary>
    /// Tudo o que o 1Z Carteira faz hoje cabe em <c>acesso-basico</c>: são as operações do dono
    /// da própria carteira. Funcionalidade que exigir perfil distinto — carteira compartilhada
    /// somente-leitura, por exemplo — se declara com
    /// <c>new PermissaoDoModulo(codigo, PerfisDeAcesso.OutroPerfil)</c>.
    /// </summary>
    public IReadOnlyCollection<PermissaoDoModulo> Permissoes =>
    [
        PermissaoDoModulo.Basica("carteira.carteira.visualizar"),
        PermissaoDoModulo.Basica("carteira.carteira.criar"),
        PermissaoDoModulo.Basica("carteira.carteira.editar"),
        PermissaoDoModulo.Basica("carteira.carteira.excluir"),
        PermissaoDoModulo.Basica("carteira.ativo.visualizar"),
        PermissaoDoModulo.Basica("carteira.ativo.editar"),
        PermissaoDoModulo.Basica("carteira.movimentacao.visualizar"),
        PermissaoDoModulo.Basica("carteira.movimentacao.criar"),
        PermissaoDoModulo.Basica("carteira.movimentacao.editar"),
        PermissaoDoModulo.Basica("carteira.movimentacao.excluir"),
        PermissaoDoModulo.Basica("carteira.alocacao.visualizar"),
        PermissaoDoModulo.Basica("carteira.alocacao.editar"),
        PermissaoDoModulo.Basica("carteira.relatorio.visualizar"),
    ];

    /// <summary>
    /// Cria uma carteira vazia. <b>Idempotente</b>: quem já tem carteira não recebe outra.
    /// </summary>
    /// <remarks>
    /// Ao contrário do Finance — que de propósito <b>não</b> cria conta, porque saldo inicial
    /// errado contamina todo cálculo —, aqui a carteira inicial é criada. A diferença é que ela
    /// não carrega nenhum número: é um recipiente vazio, e renomeá-la não altera resultado
    /// nenhum. Sem ela, o usuário abriria o módulo num estado em que absolutamente nada pode ser
    /// feito antes de um cadastro — todo lançamento exige uma carteira selecionada.
    /// </remarks>
    public async Task PrepararUsuarioAsync(Guid usuarioId, CancellationToken cancelamento = default)
    {
        var jaTemCarteira = await contexto.Carteiras
            .IgnoreQueryFilters()
            .AnyAsync(carteira => carteira.UsuarioId == usuarioId, cancelamento);

        if (jaTemCarteira)
        {
            return;
        }

        contexto.Carteiras.Add(CarteiraDeInvestimentos.Criar(usuarioId, NomeDaCarteiraInicial, descricao: null));

        await contexto.SaveChangesAsync(cancelamento);
    }
}
