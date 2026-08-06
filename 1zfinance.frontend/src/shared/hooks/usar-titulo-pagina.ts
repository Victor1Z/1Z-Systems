import { useEffect } from 'react'
import { configuracao } from '@/app/configuration'

export function useTituloPagina(titulo: string): void {
  useEffect(() => {
    const anterior = document.title
    document.title = `${titulo} · ${configuracao.produto.nome}`
    return () => {
      document.title = anterior
    }
  }, [titulo])
}
