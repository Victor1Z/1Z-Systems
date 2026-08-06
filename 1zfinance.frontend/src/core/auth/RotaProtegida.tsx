import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { TelaCarregando } from '@/shared/components/TelaCarregando'
import { useAutenticacao } from './usar-auth'

/**
 * Barreira de autenticação do frontend. É conveniência de navegação, não
 * segurança: a autorização real é do backend, que valida o token e o dono do
 * registro em toda consulta ([[05 - Modelo de Dados]] §Isolamento por usuário).
 */
export function RotaProtegida() {
  const { estado } = useAutenticacao()
  const localizacao = useLocation()

  if (estado === 'carregando') {
    return <TelaCarregando mensagem="Restaurando sua sessão…" />
  }

  if (estado === 'anonimo') {
    return <Navigate to="/login" replace state={{ de: localizacao.pathname }} />
  }

  return <Outlet />
}
