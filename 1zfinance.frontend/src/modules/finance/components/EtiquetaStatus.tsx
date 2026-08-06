import { Etiqueta } from '@/shared/components/Etiqueta'
import { ROTULO_STATUS } from '../utils/rotulos'
import type { StatusTransacao } from '../types'

/**
 * Os 6 status de D-019. `Prevista` é cinza de propósito: previsto não é
 * realizado e não pode competir visualmente com o que já aconteceu.
 */
const TONS = {
  Prevista: 'neutro',
  Pendente: 'atencao',
  Paga: 'positivo',
  Recebida: 'positivo',
  Atrasada: 'negativo',
  Cancelada: 'neutro',
} as const

interface EtiquetaStatusProps {
  status: StatusTransacao
}

export function EtiquetaStatus({ status }: EtiquetaStatusProps) {
  return (
    <Etiqueta tom={TONS[status]} className={status === 'Cancelada' ? 'line-through' : undefined}>
      {ROTULO_STATUS[status]}
    </Etiqueta>
  )
}
