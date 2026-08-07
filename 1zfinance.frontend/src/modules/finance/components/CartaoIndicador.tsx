import clsx from 'clsx'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { ValorMonetario } from './ValorMonetario'
import type { Decimal } from '../types'

interface CartaoIndicadorProps {
  rotulo: string
  valor: Decimal | null | undefined
  /** Linha secundária: comparação com o previsto, contagem, contexto. */
  apoio?: string
  tom?: 'neutro' | 'receita' | 'despesa' | 'alerta'
  carregando?: boolean
}

const BARRA = {
  neutro: 'bg-borda-forte',
  receita: 'bg-emerald-500',
  despesa: 'bg-red-500',
  alerta: 'bg-amber-500',
}

/**
 * Número-título. Um valor isolado não vira gráfico: a leitura é o próprio
 * número, e o gráfico só adicionaria ruído.
 */
export function CartaoIndicador({
  rotulo,
  valor,
  apoio,
  tom = 'neutro',
  carregando = false,
}: CartaoIndicadorProps) {
  return (
    <div className="relative overflow-hidden rounded-xl border border-borda bg-superficie p-4">
      <span className={clsx('absolute inset-y-0 left-0 w-1', BARRA[tom])} aria-hidden="true" />

      <p className="text-xs font-medium tracking-wide text-texto-suave uppercase">{rotulo}</p>

      {carregando ? (
        <Esqueleto className="mt-2 h-8 w-32" />
      ) : (
        <p className="mt-1">
          <ValorMonetario valor={valor} tamanho="grande" colorirPorSinal />
        </p>
      )}

      {apoio && <p className="mt-1 text-xs text-texto-suave">{apoio}</p>}
    </div>
  )
}
