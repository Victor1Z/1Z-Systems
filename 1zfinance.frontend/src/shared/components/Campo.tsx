import {
  forwardRef,
  useId,
  type InputHTMLAttributes,
  type ReactNode,
  type SelectHTMLAttributes,
  type TextareaHTMLAttributes,
} from 'react'
import clsx from 'clsx'

const BASE_CONTROLE =
  'w-full rounded-lg border border-borda-forte bg-superficie px-3 py-2 text-sm text-texto-forte ' +
  'placeholder:text-texto-tenue transition-colors ' +
  'focus:border-marca-600 focus:ring-2 focus:ring-marca-600/20 focus:outline-none ' +
  'disabled:bg-superficie-forte disabled:text-texto-suave ' +
  'aria-[invalid=true]:border-red-500 aria-[invalid=true]:focus:ring-red-500/20'

interface EnvelopeProps {
  id: string
  rotulo: string
  erro?: string
  dica?: string
  obrigatorio?: boolean
  children: ReactNode
}

function Envelope({ id, rotulo, erro, dica, obrigatorio, children }: EnvelopeProps) {
  return (
    <div className="flex flex-col gap-1.5">
      <label htmlFor={id} className="text-sm font-medium text-texto">
        {rotulo}
        {obrigatorio && <span className="ml-0.5 text-red-600 dark:text-red-400">*</span>}
      </label>
      {children}
      {erro ? (
        <p id={`${id}-erro`} role="alert" className="text-xs text-red-600 dark:text-red-400">
          {erro}
        </p>
      ) : dica ? (
        <p id={`${id}-dica`} className="text-xs text-texto-suave">
          {dica}
        </p>
      ) : null}
    </div>
  )
}

interface CampoTextoProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'id'> {
  rotulo: string
  erro?: string
  dica?: string
}

export const CampoTexto = forwardRef<HTMLInputElement, CampoTextoProps>(function CampoTexto(
  { rotulo, erro, dica, required, className, ...resto },
  ref,
) {
  const id = useId()
  return (
    <Envelope id={id} rotulo={rotulo} erro={erro} dica={dica} obrigatorio={required}>
      <input
        ref={ref}
        id={id}
        aria-invalid={erro ? true : undefined}
        aria-describedby={erro ? `${id}-erro` : dica ? `${id}-dica` : undefined}
        className={clsx(BASE_CONTROLE, className)}
        {...resto}
      />
    </Envelope>
  )
})

interface CampoSelecaoProps extends Omit<SelectHTMLAttributes<HTMLSelectElement>, 'id'> {
  rotulo: string
  erro?: string
  dica?: string
  opcoes: { valor: string; rotulo: string }[]
  placeholder?: string
}

export const CampoSelecao = forwardRef<HTMLSelectElement, CampoSelecaoProps>(
  function CampoSelecao(
    { rotulo, erro, dica, opcoes, placeholder, required, className, ...resto },
    ref,
  ) {
    const id = useId()
    return (
      <Envelope id={id} rotulo={rotulo} erro={erro} dica={dica} obrigatorio={required}>
        <select
          ref={ref}
          id={id}
          aria-invalid={erro ? true : undefined}
          aria-describedby={erro ? `${id}-erro` : undefined}
          className={clsx(BASE_CONTROLE, 'pr-8', className)}
          {...resto}
        >
          {placeholder && <option value="">{placeholder}</option>}
          {opcoes.map((opcao) => (
            <option key={opcao.valor} value={opcao.valor}>
              {opcao.rotulo}
            </option>
          ))}
        </select>
      </Envelope>
    )
  },
)

interface CampoAreaProps extends Omit<TextareaHTMLAttributes<HTMLTextAreaElement>, 'id'> {
  rotulo: string
  erro?: string
  dica?: string
}

export const CampoArea = forwardRef<HTMLTextAreaElement, CampoAreaProps>(function CampoArea(
  { rotulo, erro, dica, required, className, ...resto },
  ref,
) {
  const id = useId()
  return (
    <Envelope id={id} rotulo={rotulo} erro={erro} dica={dica} obrigatorio={required}>
      <textarea
        ref={ref}
        id={id}
        rows={3}
        aria-invalid={erro ? true : undefined}
        className={clsx(BASE_CONTROLE, 'resize-y', className)}
        {...resto}
      />
    </Envelope>
  )
})

interface CampoInterruptorProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'id' | 'type'> {
  rotulo: string
  descricao?: string
}

export const CampoInterruptor = forwardRef<HTMLInputElement, CampoInterruptorProps>(
  function CampoInterruptor({ rotulo, descricao, className, ...resto }, ref) {
    const id = useId()
    return (
      <label
        htmlFor={id}
        className={clsx(
          'flex cursor-pointer items-start gap-3 rounded-lg border border-borda p-3 hover:bg-superficie-suave',
          className,
        )}
      >
        <input
          ref={ref}
          id={id}
          type="checkbox"
          className="mt-0.5 size-4 rounded border-borda-forte text-marca-texto focus:ring-marca-600"
          {...resto}
        />
        <span className="flex flex-col">
          <span className="text-sm font-medium text-texto">{rotulo}</span>
          {descricao && <span className="text-xs text-texto-suave">{descricao}</span>}
        </span>
      </label>
    )
  },
)
