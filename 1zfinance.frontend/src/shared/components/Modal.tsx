import { useEffect, useRef, type ReactNode } from 'react'
import clsx from 'clsx'
import { Icone } from './Icone'

interface ModalProps {
  aberto: boolean
  aoFechar: () => void
  titulo: string
  descricao?: string
  largura?: 'media' | 'larga'
  children: ReactNode
  rodape?: ReactNode
}

/**
 * Usa `<dialog>` nativo: foco preso, `Esc` e camada de topo vêm do navegador,
 * sem biblioteca de acessibilidade.
 */
export function Modal({
  aberto,
  aoFechar,
  titulo,
  descricao,
  largura = 'media',
  children,
  rodape,
}: ModalProps) {
  const referencia = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const dialogo = referencia.current
    if (!dialogo) return

    if (aberto && !dialogo.open) {
      dialogo.showModal()
    } else if (!aberto && dialogo.open) {
      dialogo.close()
    }
  }, [aberto])

  return (
    <dialog
      ref={referencia}
      onCancel={(evento) => {
        evento.preventDefault()
        aoFechar()
      }}
      onClick={(evento) => {
        // Clique no backdrop atinge o próprio <dialog>, não o conteúdo interno.
        if (evento.target === referencia.current) {
          aoFechar()
        }
      }}
      className={clsx(
        // `m-auto` restaura a centralização nativa do <dialog>, que o Preflight do Tailwind zera ao resetar margin.
        'm-auto w-[calc(100vw-2rem)] rounded-xl bg-superficie p-0 shadow-xl backdrop:bg-sobreposicao',
        largura === 'larga' ? 'max-w-3xl' : 'max-w-lg',
      )}
    >
      <header className="flex items-start justify-between gap-4 border-b border-borda-suave px-5 py-4">
        <div>
          <h2 className="text-base font-semibold text-texto-forte">{titulo}</h2>
          {descricao && <p className="mt-0.5 text-xs text-texto-suave">{descricao}</p>}
        </div>
        <button
          type="button"
          onClick={aoFechar}
          aria-label="Fechar"
          className="rounded-md p-1 text-texto-tenue hover:bg-superficie-forte hover:text-texto"
        >
          <Icone nome="x" tamanho={18} />
        </button>
      </header>

      <div className="max-h-[70vh] overflow-y-auto px-5 py-4">{children}</div>

      {rodape && (
        <footer className="flex justify-end gap-2 border-t border-borda-suave bg-superficie-suave px-5 py-3">
          {rodape}
        </footer>
      )}
    </dialog>
  )
}
