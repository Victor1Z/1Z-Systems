import { QueryClient } from '@tanstack/react-query'
import { ErroApi } from './erros'

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      gcTime: 5 * 60 * 1000,
      refetchOnWindowFocus: false,
      retry: (tentativa, erro) => {
        // 4xx é problema do pedido, não de instabilidade — repetir não ajuda.
        if (erro instanceof ErroApi && erro.status >= 400 && erro.status < 500) {
          return false
        }
        return tentativa < 2
      },
    },
    mutations: {
      retry: false,
    },
  },
})

/** Chaves de cache centralizadas — evita invalidação por string solta nas telas. */
export const chaves = {
  core: {
    usuario: ['core', 'usuario'] as const,
    modulos: ['core', 'modulos'] as const,
    notificacoes: ['core', 'notificacoes'] as const,
  },
  finance: {
    raiz: ['finance'] as const,
    contas: () => ['finance', 'contas'] as const,
    conta: (id: string) => ['finance', 'contas', id] as const,
    saldoConta: (id: string) => ['finance', 'contas', id, 'saldo'] as const,
    categorias: () => ['finance', 'categorias'] as const,
    transacoes: (filtros?: unknown) => ['finance', 'transacoes', filtros ?? {}] as const,
    transacao: (id: string) => ['finance', 'transacoes', id] as const,
    recorrencias: () => ['finance', 'recorrencias'] as const,
    recorrencia: (id: string) => ['finance', 'recorrencias', id] as const,
    parcelamentos: () => ['finance', 'parcelamentos'] as const,
    dashboardResumo: (mes: string) => ['finance', 'dashboard', 'resumo', mes] as const,
    fluxoCaixa: (mes: string) => ['finance', 'dashboard', 'fluxo-caixa', mes] as const,
    gastosPorCategoria: (mes: string) =>
      ['finance', 'dashboard', 'gastos-por-categoria', mes] as const,
    importacoes: () => ['finance', 'importacoes'] as const,
    importacao: (id: string) => ['finance', 'importacoes', id] as const,
    // Fora do prefixo `importacoes` de propósito: invalidar um lote não deve
    // derrubar o cache do catálogo de regras, que muda por outro motivo.
    regrasImportacao: () => ['finance', 'regras-importacao'] as const,
  },
}
