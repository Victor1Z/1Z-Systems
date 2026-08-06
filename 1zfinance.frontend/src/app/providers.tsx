import type { ReactNode } from 'react'
import { QueryClientProvider } from '@tanstack/react-query'
import { queryClient } from '@/core/api/query-client'
import { ProvedorAutenticacao } from '@/core/auth/ProvedorAutenticacao'
import { ProvedorNotificacoes } from '@/core/notifications/ProvedorNotificacoes'
import { LimiteDeErro } from '@/shared/components/LimiteDeErro'

interface ProvedoresProps {
  children: ReactNode
}

/**
 * Ordem importa: notificações são usadas pela autenticação (mensagens de sessão
 * expirada) e pelo TanStack Query (falhas de mutação).
 */
export function Provedores({ children }: ProvedoresProps) {
  return (
    <LimiteDeErro>
      <QueryClientProvider client={queryClient}>
        <ProvedorNotificacoes>
          <ProvedorAutenticacao>{children}</ProvedorAutenticacao>
        </ProvedorNotificacoes>
      </QueryClientProvider>
    </LimiteDeErro>
  )
}
