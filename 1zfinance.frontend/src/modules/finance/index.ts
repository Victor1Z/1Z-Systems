import type { DefinicaoModulo } from '@/core/modules/tipos'
import { rotasFinance } from './routes'
import { WidgetResumoFinanceiro } from './components/WidgetResumoFinanceiro'

/**
 * Manifesto do 1Z Finance — a **única** superfície que o núcleo enxerga.
 *
 * Tudo o que a plataforma precisa saber sobre este módulo está aqui: rotas,
 * menu, widgets e permissões. Nenhum arquivo do núcleo importa nada de dentro
 * de `modules/finance/` além deste objeto.
 */
export const moduloFinance: DefinicaoModulo = {
  codigo: 'finance',
  nome: '1Z Finance',
  descricao: 'Receitas, despesas, recorrências, contas e relatórios.',
  versao: '0.1.0',
  caminhoBase: 'finance',
  rotas: rotasFinance,

  menu: [
    {
      titulo: 'Financeiro',
      ordem: 10,
      itens: [
        { rotulo: 'Dashboard', para: '/finance', icone: 'grafico', fim: true },
        {
          rotulo: 'Transações',
          para: '/finance/transacoes',
          icone: 'lista',
          permissao: 'finance.transacao.visualizar',
        },
        { rotulo: 'Contas', para: '/finance/contas', icone: 'banco' },
        { rotulo: 'Categorias', para: '/finance/categorias', icone: 'etiqueta' },
        { rotulo: 'Recorrências', para: '/finance/recorrencias', icone: 'repetir' },
        {
          rotulo: 'Importar extrato',
          para: '/finance/importar',
          icone: 'importar',
          permissao: 'finance.importacao.criar',
        },
      ],
    },
  ],

  widgets: [
    {
      id: 'finance.resumo',
      titulo: 'Resumo financeiro',
      colunas: 4,
      ordem: 10,
      componente: WidgetResumoFinanceiro,
    },
  ],

  permissoes: [
    'finance.transacao.visualizar',
    'finance.transacao.criar',
    'finance.transacao.editar',
    'finance.transacao.excluir',
    'finance.conta.visualizar',
    'finance.conta.criar',
    'finance.conta.editar',
    'finance.categoria.visualizar',
    'finance.categoria.criar',
    'finance.recorrencia.visualizar',
    'finance.recorrencia.criar',
    'finance.recorrencia.editar',
    'finance.relatorio.visualizar',
    'finance.importacao.visualizar',
    'finance.importacao.criar',
  ],
}
