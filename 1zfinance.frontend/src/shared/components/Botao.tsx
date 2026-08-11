import { forwardRef, type ButtonHTMLAttributes, type ReactNode } from 'react'
import clsx from 'clsx'
import { Icone } from './Icone'
import type { NomeIcone } from '@/core/modules/tipos'

type Variante = 'primario' | 'secundario' | 'discreto' | 'perigo'
type Tamanho = 'pequeno' | 'medio' | 'grande'

const VARIANTES: Record<Variante, string> = {
  // O desabilitado clareia no tema claro e escurece no escuro — nos dois casos
  // ele precisa recuar em relação ao botão ativo, e recuar é sempre na direção
  // do fundo.
  primario:
    'bg-marca-700 text-white hover:bg-marca-800 disabled:bg-marca-300 dark:disabled:bg-marca-900 dark:disabled:text-marca-300',
  secundario:
    'bg-superficie text-texto ring-1 ring-inset ring-borda-forte hover:bg-superficie-suave disabled:text-texto-tenue',
  discreto: 'text-texto hover:bg-superficie-forte disabled:text-texto-tenue',
  perigo:
    'bg-red-600 text-white hover:bg-red-700 disabled:bg-red-300 dark:disabled:bg-red-900 dark:disabled:text-red-300',
}

const TAMANHOS: Record<Tamanho, string> = {
  pequeno: 'h-8 px-3 text-sm gap-1.5',
  medio: 'h-10 px-4 text-sm gap-2',
  grande: 'h-11 px-5 text-base gap-2',
}

interface BotaoProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variante?: Variante
  tamanho?: Tamanho
  icone?: NomeIcone
  carregando?: boolean
  children?: ReactNode
}

export const Botao = forwardRef<HTMLButtonElement, BotaoProps>(function Botao(
  {
    variante = 'primario',
    tamanho = 'medio',
    icone,
    carregando = false,
    disabled,
    className,
    children,
    type = 'button',
    ...resto
  },
  ref,
) {
  return (
    <button
      ref={ref}
      type={type}
      disabled={disabled || carregando}
      aria-busy={carregando}
      className={clsx(
        'inline-flex items-center justify-center rounded-lg font-medium transition-colors',
        'disabled:cursor-not-allowed',
        VARIANTES[variante],
        TAMANHOS[tamanho],
        className,
      )}
      {...resto}
    >
      {carregando ? <Girador /> : icone ? <Icone nome={icone} tamanho={16} /> : null}
      {children}
    </button>
  )
})

function Girador() {
  return (
    <svg className="size-4 animate-spin" viewBox="0 0 24 24" fill="none" aria-hidden="true">
      <circle cx="12" cy="12" r="9" stroke="currentColor" strokeOpacity="0.25" strokeWidth="3" />
      <path d="M21 12a9 9 0 0 0-9-9" stroke="currentColor" strokeWidth="3" strokeLinecap="round" />
    </svg>
  )
}
