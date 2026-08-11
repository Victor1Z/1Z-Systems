import { Navigate, type RouteObject } from 'react-router-dom'
import { PaginaDashboardFinance } from '../pages/PaginaDashboardFinance'
import { PaginaTransacoes } from '../pages/PaginaTransacoes'
import { PaginaContas } from '../pages/PaginaContas'
import { PaginaCategorias } from '../pages/PaginaCategorias'
import { PaginaRecorrencias } from '../pages/PaginaRecorrencias'
import { PaginaImportacao } from '../pages/PaginaImportacao'

/**
 * Rotas do módulo, relativas a `/finance`. Quem as monta é o roteador do app,
 * a partir da definição do módulo — este arquivo não conhece o caminho base.
 */
export const rotasFinance: RouteObject[] = [
  { index: true, element: <PaginaDashboardFinance /> },
  { path: 'transacoes', element: <PaginaTransacoes /> },
  { path: 'contas', element: <PaginaContas /> },
  { path: 'categorias', element: <PaginaCategorias /> },
  { path: 'recorrencias', element: <PaginaRecorrencias /> },
  { path: 'importar', element: <PaginaImportacao /> },
  // Telas das etapas seguintes do roadmap ainda não existem.
  { path: '*', element: <Navigate to="/finance" replace /> },
]
