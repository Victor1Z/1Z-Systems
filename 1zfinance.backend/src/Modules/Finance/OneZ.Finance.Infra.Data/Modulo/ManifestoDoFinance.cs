using Microsoft.EntityFrameworkCore;
using OneZ.Finance.Domain.Entidades;
using OneZ.Finance.Domain.Enums;
using OneZ.Finance.Infra.Data.Persistencia;
using OneZ.SharedKernel.Modulos;

namespace OneZ.Finance.Infra.Data.Modulo;

/// <summary>
/// O que o 1Z Finance publica para o núcleo: identidade, permissões e os dados iniciais de um
/// usuário novo.
/// </summary>
/// <remarks>
/// Contraparte de <c>moduloFinance</c> em <c>1zfinance.frontend/src/modules/finance/index.ts</c>.
/// Os <b>códigos</b> são os mesmos dos dois lados — o frontend esconde botões por eles —, mas o
/// mapa de perfil só existe aqui: quem decide o que um perfil abre é o backend, e o frontend nunca
/// autoriza nada.
///
/// Vive no <c>Infra.Data</c> porque preparar o usuário grava categorias; o Core só conhece a
/// interface no SharedKernel e nunca a string <c>"finance"</c>.
/// </remarks>
public sealed class ManifestoDoFinance(FinanceDbContext contexto) : IModuloDaPlataforma
{
    public string Codigo => "finance";

    public string Nome => "1Z Finance";

    public string Descricao => "Receitas, despesas, recorrências, contas e relatórios.";

    public string Versao => "0.1.0";

    /// <summary>
    /// Tudo o que o Finance faz hoje cabe em <c>acesso-basico</c>: são as operações do dono da
    /// própria conta, que é o cenário da v1. Funcionalidade que exigir perfil distinto — fechamento
    /// contábil, conta compartilhada somente-leitura — se declara com
    /// <c>new PermissaoDoModulo(codigo, PerfisDeAcesso.OutroPerfil)</c>.
    /// </summary>
    public IReadOnlyCollection<PermissaoDoModulo> Permissoes =>
    [
        PermissaoDoModulo.Basica("finance.transacao.visualizar"),
        PermissaoDoModulo.Basica("finance.transacao.criar"),
        PermissaoDoModulo.Basica("finance.transacao.editar"),
        PermissaoDoModulo.Basica("finance.transacao.excluir"),
        PermissaoDoModulo.Basica("finance.conta.visualizar"),
        PermissaoDoModulo.Basica("finance.conta.criar"),
        PermissaoDoModulo.Basica("finance.conta.editar"),
        PermissaoDoModulo.Basica("finance.categoria.visualizar"),
        PermissaoDoModulo.Basica("finance.categoria.criar"),
        PermissaoDoModulo.Basica("finance.recorrencia.visualizar"),
        PermissaoDoModulo.Basica("finance.recorrencia.criar"),
        PermissaoDoModulo.Basica("finance.recorrencia.editar"),
        PermissaoDoModulo.Basica("finance.relatorio.visualizar"),
        PermissaoDoModulo.Basica("finance.importacao.visualizar"),
        PermissaoDoModulo.Basica("finance.importacao.criar"),
    ];

    /// <summary>
    /// Cria as categorias padrão. <b>Idempotente</b>: usuário que já tem categoria não recebe
    /// nada — o cadastro pode ser repetido sem duplicar a árvore.
    /// </summary>
    /// <remarks>
    /// Conta não é criada aqui de propósito. Categoria errada é irrelevante (renomeia-se);
    /// conta com saldo inicial errado contamina todo cálculo de saldo e patrimônio, e é a
    /// primeira coisa que o usuário deve informar por conta própria.
    /// </remarks>
    public async Task PrepararUsuarioAsync(Guid usuarioId, CancellationToken cancelamento = default)
    {
        var jaTemCategorias = await contexto.Categorias
            .IgnoreQueryFilters()
            .AnyAsync(categoria => categoria.UsuarioId == usuarioId, cancelamento);

        if (jaTemCategorias)
        {
            return;
        }

        foreach (var (nome, tipo, cor, filhas) in CategoriasPadrao.Arvore)
        {
            var pai = Categoria.Criar(usuarioId, nome, tipo, categoriaPaiId: null, cor);

            contexto.Categorias.Add(pai);

            foreach (var nomeDaFilha in filhas)
            {
                // Subcategoria herda a cor do pai: no gráfico de gastos por categoria, "Alimentação"
                // e "Supermercado" precisam ler como a mesma família.
                var filha = Categoria.Criar(usuarioId, nomeDaFilha, tipo, categoriaPaiId: null, cor);
                filha.DefinirCategoriaPai(pai.Id, tipo);

                contexto.Categorias.Add(filha);
            }
        }

        await contexto.SaveChangesAsync(cancelamento);
    }
}

/// <summary>
/// Árvore de categorias de [[01 - 1Z Finance — Conceitos Financeiros]].
/// </summary>
/// <remarks>
/// As cores vêm da paleta categórica validada do frontend (mesma ordem de
/// <c>base-simulada.ts</c>), o que mantém as fatias do gráfico distinguíveis inclusive para
/// daltonismo.
/// </remarks>
internal static class CategoriasPadrao
{
    internal static readonly IReadOnlyList<(string Nome, TipoCategoria Tipo, string Cor, string[] Filhas)> Arvore =
    [
        ("Moradia", TipoCategoria.Despesa, "#2a78d6", ["Aluguel ou financiamento", "Contas de consumo", "Manutenção"]),
        ("Alimentação", TipoCategoria.Despesa, "#eb6834", ["Supermercado", "Restaurante", "Delivery"]),
        ("Transporte", TipoCategoria.Despesa, "#1baf7a", ["Combustível", "Transporte público", "Manutenção do veículo"]),
        ("Saúde", TipoCategoria.Despesa, "#eda100", ["Plano de saúde", "Farmácia", "Consultas e exames"]),
        ("Educação", TipoCategoria.Despesa, "#4a3aa7", ["Cursos", "Material"]),
        ("Lazer", TipoCategoria.Despesa, "#e87ba4", ["Viagens", "Cultura e entretenimento"]),
        ("Assinaturas", TipoCategoria.Despesa, "#008300", ["Streaming", "Aplicativos"]),
        ("Cuidados pessoais", TipoCategoria.Despesa, "#e34948", []),
        ("Impostos e taxas", TipoCategoria.Despesa, "#7a5c3e", []),
        ("Outras despesas", TipoCategoria.Despesa, "#94a3b8", []),

        ("Salário", TipoCategoria.Receita, "#4a3aa7", ["Décimo terceiro", "Férias"]),
        ("Trabalho autônomo", TipoCategoria.Receita, "#1baf7a", ["Freelance"]),
        ("Rendimentos", TipoCategoria.Receita, "#2a78d6", ["Investimentos", "Aluguéis recebidos"]),
        // Entrada que não é renda: acerto de conta, rateio, devolução. Já era citada como exemplo
        // de receita em [[01 - 1Z Finance — Conceitos Financeiros]] e passou a ser necessária de
        // fato com a importação de extratos — é onde o Pix recebido de terceiro cai por padrão,
        // para não inflar o indicador de renda do dashboard com dinheiro que só passou pela conta.
        ("Reembolsos", TipoCategoria.Receita, "#e87ba4", []),
        ("Outras receitas", TipoCategoria.Receita, "#eda100", []),
    ];
}
