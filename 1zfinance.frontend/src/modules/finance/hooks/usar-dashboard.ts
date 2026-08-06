import { useQuery } from '@tanstack/react-query'
import { chaves } from '@/core/api/query-client'
import { dashboardApi } from '../api'

export function useResumoMensal(mesReferencia: string) {
  return useQuery({
    queryKey: chaves.finance.dashboardResumo(mesReferencia),
    queryFn: () => dashboardApi.resumo(mesReferencia),
  })
}

export function useFluxoCaixa(mesReferencia: string) {
  return useQuery({
    queryKey: chaves.finance.fluxoCaixa(mesReferencia),
    queryFn: () => dashboardApi.fluxoCaixa(mesReferencia),
  })
}

export function useGastosPorCategoria(mesReferencia: string) {
  return useQuery({
    queryKey: chaves.finance.gastosPorCategoria(mesReferencia),
    queryFn: () => dashboardApi.gastosPorCategoria(mesReferencia),
  })
}
