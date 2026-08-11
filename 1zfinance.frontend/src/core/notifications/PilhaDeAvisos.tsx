import clsx from 'clsx'
import { Icone } from '@/shared/components/Icone'
import type { Aviso, TipoAviso } from './contexto'
import type { NomeIcone } from '@/core/modules/tipos'

const ESTILOS: Record<TipoAviso, string> = {
  sucesso:
    'border-emerald-200 bg-emerald-50 text-emerald-900 dark:border-emerald-500/30 dark:bg-emerald-950 dark:text-emerald-100',
  erro: 'border-red-200 bg-red-50 text-red-900 dark:border-red-500/30 dark:bg-red-950 dark:text-red-100',
  atencao:
    'border-amber-200 bg-amber-50 text-amber-900 dark:border-amber-500/30 dark:bg-amber-950 dark:text-amber-100',
  informacao: 'border-borda bg-superficie text-texto-forte',
}

const ICONES: Record<TipoAviso, NomeIcone> = {
  sucesso: 'check',
  erro: 'alerta',
  atencao: 'alerta',
  informacao: 'sino',
}

interface PilhaDeAvisosProps {
  avisos: Aviso[]
  aoDescartar: (id: string) => void
}

export function PilhaDeAvisos({ avisos, aoDescartar }: PilhaDeAvisosProps) {
  if (avisos.length === 0) return null

  return (
    <div
      role="region"
      aria-label="Avisos"
      aria-live="polite"
      className="pointer-events-none fixed right-4 bottom-4 z-50 flex w-full max-w-sm flex-col gap-2"
    >
      {avisos.map((aviso) => (
        <div
          key={aviso.id}
          className={clsx(
            'pointer-events-auto flex items-start gap-3 rounded-lg border p-3 shadow-lg',
            ESTILOS[aviso.tipo],
          )}
        >
          <Icone nome={ICONES[aviso.tipo]} tamanho={18} className="mt-0.5 shrink-0" />
          <div className="min-w-0 flex-1">
            <p className="text-sm font-medium">{aviso.titulo}</p>
            {aviso.detalhe && <p className="mt-0.5 text-xs opacity-80">{aviso.detalhe}</p>}
          </div>
          <button
            type="button"
            onClick={() => aoDescartar(aviso.id)}
            aria-label="Descartar aviso"
            className="shrink-0 rounded p-0.5 opacity-60 hover:opacity-100"
          >
            <Icone nome="x" tamanho={16} />
          </button>
        </div>
      ))}
    </div>
  )
}
