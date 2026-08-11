import type { ReactNode } from 'react'
import clsx from 'clsx'

type TomEtiqueta = 'neutro' | 'positivo' | 'negativo' | 'atencao' | 'informativo'

/*
 * No escuro a receita do tom claro não se inverte: o fundo vira a mesma cor com
 * pouca opacidade sobre a superfície escura, e a tinta sobe para o tom 300 —
 * assim a etiqueta continua sendo um realce, não um bloco aceso.
 */
const TONS: Record<TomEtiqueta, string> = {
  neutro: 'bg-superficie-forte text-texto ring-borda',
  positivo:
    'bg-emerald-50 text-emerald-700 ring-emerald-200 dark:bg-emerald-500/12 dark:text-emerald-300 dark:ring-emerald-500/30',
  negativo:
    'bg-red-50 text-red-700 ring-red-200 dark:bg-red-500/12 dark:text-red-300 dark:ring-red-500/30',
  atencao:
    'bg-amber-50 text-amber-700 ring-amber-200 dark:bg-amber-500/12 dark:text-amber-300 dark:ring-amber-500/30',
  informativo:
    'bg-indigo-50 text-indigo-700 ring-indigo-200 dark:bg-indigo-500/15 dark:text-indigo-300 dark:ring-indigo-500/30',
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
