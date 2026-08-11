import { useId } from 'react'
import { Controller, type Control, type FieldValues, type Path } from 'react-hook-form'
import clsx from 'clsx'
import { mascararDinheiro } from '@/shared/formatting/dinheiro'

interface CampoDinheiroProps<T extends FieldValues> {
  control: Control<T>
  nome: Path<T>
  rotulo: string
  erro?: string
  dica?: string
  autoFocus?: boolean
}

/**
 * Campo de valor com máscara `1.234,56`.
 *
 * O estado do campo é **texto**, nunca `number` — D-014 proíbe representar
 * dinheiro em ponto flutuante. A conversão para o decimal da API acontece só no
 * envio, via `paraDecimalDaApi`.
 */
export function CampoDinheiro<T extends FieldValues>({
  control,
  nome,
  rotulo,
  erro,
  dica,
  autoFocus,
}: CampoDinheiroProps<T>) {
  const id = useId()

  return (
    <Controller
      control={control}
      name={nome}
      render={({ field }) => (
        <div className="flex flex-col gap-1.5">
          <label htmlFor={id} className="text-sm font-medium text-texto">
            {rotulo}
            <span className="ml-0.5 text-red-600 dark:text-red-400">*</span>
          </label>

          <div className="relative">
            <span className="pointer-events-none absolute inset-y-0 left-3 flex items-center text-sm text-texto-tenue">
              R$
            </span>
            <input
              id={id}
              inputMode="numeric"
              autoFocus={autoFocus}
              placeholder="0,00"
              aria-invalid={erro ? true : undefined}
              aria-describedby={erro ? `${id}-erro` : undefined}
              value={(field.value as string) ?? ''}
              onChange={(evento) => field.onChange(mascararDinheiro(evento.target.value))}
              onBlur={field.onBlur}
              ref={field.ref}
              className={clsx(
                'tabular w-full rounded-lg border border-borda-forte bg-superficie py-2 pr-3 pl-10 text-right text-sm',
                'focus:border-marca-600 focus:ring-2 focus:ring-marca-600/20 focus:outline-none',
                erro && 'border-red-500 focus:ring-red-500/20',
              )}
            />
          </div>

          {erro ? (
            <p id={`${id}-erro`} role="alert" className="text-xs text-red-600 dark:text-red-400">
              {erro}
            </p>
          ) : dica ? (
            <p className="text-xs text-texto-suave">{dica}</p>
          ) : null}
        </div>
      )}
    />
  )
}
