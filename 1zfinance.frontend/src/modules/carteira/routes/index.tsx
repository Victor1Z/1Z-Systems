import { Navigate, type RouteObject } from 'react-router-dom'
import { PaginaAlocacao } from '../pages/PaginaAlocacao'
import { PaginaAtivos } from '../pages/PaginaAtivos'
import { PaginaCarteiras } from '../pages/PaginaCarteiras'
import { PaginaDashboardCarteira } from '../pages/PaginaDashboardCarteira'
import { PaginaMovimentacoes } from '../pages/PaginaMovimentacoes'

/**
 * Rotas do módulo, relativas a `/carteira`. Quem as monta é o roteador do app,
 * a partir da definição do módulo — este arquivo não conhece o caminho base.
 */
export const rotasCarteira: RouteObject[] = [
  { index: true, element: <PaginaDashboardCarteira /> },
  { path: 'ativos', element: <PaginaAtivos /> },
  { path: 'movimentacoes', element: <PaginaMovimentacoes /> },
  { path: 'alocacao', element: <PaginaAlocacao /> },
  { path: 'carteiras', element: <PaginaCarteiras /> },
  // Notas de corretagem são um sistema à parte e ficam fora desta entrega.
  { path: '*', element: <Navigate to="/carteira" replace /> },
]
