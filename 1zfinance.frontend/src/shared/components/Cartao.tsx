import type { ReactNode } from 'react'
import clsx from 'clsx'

interface CartaoProps {
  children: ReactNode
  className?: string
}

export function Cartao({ children, className }: CartaoProps) {
  return (
    <section
      className={clsx(
        'rounded-xl border border-slate-200 bg-white shadow-sm shadow-slate-200/50',
        className,
      )}
    >
      {children}
    </section>
  )
}

interface CabecalhoCartaoProps {
  titulo: string
  descricao?: string
  acao?: ReactNode
}

export function CabecalhoCartao({ titulo, descricao, acao }: CabecalhoCartaoProps) {
  return (
    <header className="flex items-start justify-between gap-4 border-b border-slate-100 px-5 py-4">
      <div>
        <h2 className="text-sm font-semibold text-slate-900">{titulo}</h2>
        {descricao && <p className="mt-0.5 text-xs text-slate-500">{descricao}</p>}
      </div>
      {acao}
    </header>
  )
}

export function CorpoCartao({ children, className }: CartaoProps) {
  return <div className={clsx('p-5', className)}>{children}</div>
}
