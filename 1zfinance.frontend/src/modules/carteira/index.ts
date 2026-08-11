import type { DefinicaoModulo } from '@/core/modules/tipos'
import { rotasCarteira } from './routes'
import { WidgetResumoDaCarteira } from './components/WidgetResumoDaCarteira'

/**
 * Manifesto do 1Z Carteira — a **única** superfície que o núcleo enxerga.
 *
 * Contraparte de `ManifestoDaCarteira` no backend
 * (`OneZ.Carteira.Infra.Data/Modulo/ManifestoDaCarteira.cs`). Os códigos de
 * permissão são os mesmos dos dois lados, mas quem decide o que um perfil abre é
 * o backend: aqui eles só escondem botão.
 */
export const moduloCarteira: DefinicaoModulo = {
  codigo: 'carteira',
  nome: '1Z Carteira',
  descricao: 'Carteira de investimentos: ativos, movimentações, rentabilidade e alocação.',
  versao: '0.1.0',
  caminhoBase: 'carteira',
  rotas: rotasCarteira,

  menu: [
    {
      titulo: 'Investimentos',
      ordem: 20,
      itens: [
        { rotulo: 'Carteira', para: '/carteira', icone: 'carteira', fim: true },
        {
          rotulo: 'Ativos',
          para: '/carteira/ativos',
          icone: 'lista',
          permissao: 'carteira.ativo.visualizar',
        },
        {
          rotulo: 'Movimentações',
          para: '/carteira/movimentacoes',
          icone: 'repetir',
          permissao: 'carteira.movimentacao.visualizar',
        },
        {
          rotulo: 'Alocação',
          para: '/carteira/alocacao',
          icone: 'grafico',
          permissao: 'carteira.alocacao.visualizar',
        },
        { rotulo: 'Minhas carteiras', para: '/carteira/carteiras', icone: 'banco' },
      ],
    },
  ],

  widgets: [
    {
      id: 'carteira.resumo',
      titulo: 'Carteira',
      colunas: 4,
      ordem: 20,
      componente: WidgetResumoDaCarteira,
    },
  ],

  permissoes: [
    'carteira.carteira.visualizar',
    'carteira.carteira.criar',
    'carteira.carteira.editar',
    'carteira.carteira.excluir',
    'carteira.ativo.visualizar',
    'carteira.ativo.editar',
    'carteira.movimentacao.visualizar',
    'carteira.movimentacao.criar',
    'carteira.movimentacao.editar',
    'carteira.movimentacao.excluir',
    'carteira.alocacao.visualizar',
    'carteira.alocacao.editar',
    'carteira.relatorio.visualizar',
  ],
}
