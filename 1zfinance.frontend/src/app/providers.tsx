import type { ReactNode } from 'react'
import { QueryClientProvider } from '@tanstack/react-query'
import { queryClient } from '@/core/api/query-client'
import { ProvedorAutenticacao } from '@/core/auth/ProvedorAutenticacao'
import { ProvedorNotificacoes } from '@/core/notifications/ProvedorNotificacoes'
import { ProvedorTema } from '@/core/theme/ProvedorTema'
import { LimiteDeErro } from '@/shared/components/LimiteDeErro'

interface ProvedoresProps {
  children: ReactNode
}

/**
 * Ordem importa: notificações são usadas pela autenticação (mensagens de sessão
 * expirada) e pelo TanStack Query (falhas de mutação).
 *
 * O tema fica por fora de tudo — não depende de sessão nem de rede, e precisa
 * valer inclusive na tela de erro do `LimiteDeErro`.
 */
export function Provedores({ children }: ProvedoresProps) {
  return (
    <ProvedorTema>
      <LimiteDeErro>
        <QueryClientProvider client={queryClient}>
          <ProvedorNotificacoes>
            <ProvedorAutenticacao>{children}</ProvedorAutenticacao>
          </ProvedorNotificacoes>
        </QueryClientProvider>
      </LimiteDeErro>
    </ProvedorTema>
  )
}
