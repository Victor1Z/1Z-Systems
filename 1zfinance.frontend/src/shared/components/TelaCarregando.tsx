import clsx from 'clsx'

interface TelaCarregandoProps {
  mensagem?: string
  /** `embutido` ocupa só a área do conteúdo; `tela` ocupa a viewport inteira. */
  modo?: 'tela' | 'embutido'
}

export function TelaCarregando({ mensagem = 'Carregando…', modo = 'tela' }: TelaCarregandoProps) {
  return (
    <div
      role="status"
      aria-live="polite"
      className={clsx(
        'flex flex-col items-center justify-center gap-3 text-slate-500',
        modo === 'tela' ? 'min-h-screen' : 'min-h-64',
      )}
    >
      <svg className="size-7 animate-spin text-marca-700" viewBox="0 0 24 24" fill="none">
        <circle cx="12" cy="12" r="9" stroke="currentColor" strokeOpacity="0.2" strokeWidth="3" />
        <path d="M21 12a9 9 0 0 0-9-9" stroke="currentColor" strokeWidth="3" strokeLinecap="round" />
      </svg>
      <p className="text-sm">{mensagem}</p>
    </div>
  )
}

/** Placeholder de conteúdo enquanto uma consulta ainda não respondeu. */
export function Esqueleto({ className }: { className?: string }) {
  return <div className={clsx('animate-pulse rounded bg-slate-200', className)} aria-hidden="true" />
}
