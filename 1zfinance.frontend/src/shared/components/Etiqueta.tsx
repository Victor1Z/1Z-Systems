import type { ReactNode } from 'react'
import clsx from 'clsx'

type TomEtiqueta = 'neutro' | 'positivo' | 'negativo' | 'atencao' | 'informativo'

const TONS: Record<TomEtiqueta, string> = {
  neutro: 'bg-slate-100 text-slate-600 ring-slate-200',
  positivo: 'bg-emerald-50 text-emerald-700 ring-emerald-200',
  negativo: 'bg-red-50 text-red-700 ring-red-200',
  atencao: 'bg-amber-50 text-amber-700 ring-amber-200',
  informativo: 'bg-indigo-50 text-indigo-700 ring-indigo-200',
}

interface EtiquetaProps {
  tom?: TomEtiqueta
  children: ReactNode
  className?: string
}

export function Etiqueta({ tom = 'neutro', children, className }: EtiquetaProps) {
  return (
    <span
      className={clsx(
        'inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ring-1 ring-inset',
        TONS[tom],
        className,
      )}
    >
      {children}
    </span>
  )
}
