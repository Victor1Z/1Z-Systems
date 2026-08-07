import { useEffect } from 'react'
import { Outlet } from 'react-router-dom'
import { TelaCarregando } from '@/shared/components/TelaCarregando'
import { useAutenticacao } from './usar-auth'

/**
 * Barreira de autenticação do frontend. É conveniência de navegação, não segurança: a autorização
 * real é do backend, que valida o token e o dono do registro em toda consulta
 * ([[05 - Modelo de Dados]] §Isolamento por usuário).
 *
 * Não existe mais rota `/login` para onde redirecionar — a tela de entrada é do Keycloak. Chegar
 * anônimo numa rota protegida dispara o redirecionamento para lá, e o `redirectUri` traz o
 * usuário de volta exatamente à página que ele tentou abrir.
 */
export function RotaProtegida() {
  const { estado, entrar } = useAutenticacao()

  useEffect(() => {
    if (estado === 'anonimo') {
      entrar()
    }
  }, [estado, entrar])

  if (estado === 'autenticado') {
    return <Outlet />
  }

  return (
    <TelaCarregando
      mensagem={estado === 'carregando' ? 'Restaurando sua sessão…' : 'Redirecionando para o login…'}
    />
  )
}
