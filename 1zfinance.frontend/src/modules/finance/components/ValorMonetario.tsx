import clsx from 'clsx'
import { formatarDinheiro, formatarDinheiroComSinal } from '@/shared/formatting/dinheiro'
import { movimentoDoTipo } from '../utils/rotulos'
import type { Decimal, TipoTransacao } from '../types'

interface ValorMonetarioProps {
  valor: Decimal | number | null | undefined
  /** Quando informado, aplica sinal e cor conforme o movimento do dinheiro. */
  tipo?: TipoTransacao
  /** Colore por sinal do próprio número (saldo positivo/negativo). */
  colorirPorSinal?: boolean
  tamanho?: 'pequeno' | 'medio' | 'grande'
  className?: string
}

const TAMANHOS = {
  pequeno: 'text-xs',
  medio: 'text-sm',
  grande: 'text-2xl font-semibold',
}

export function ValorMonetario({
  valor,
  tipo,
  colorirPorSinal = false,
  tamanho = 'medio',
  className,
}: ValorMonetarioProps) {
  const movimento = tipo ? movimentoDoTipo(tipo) : null
  const numero = Number(valor ?? 0)

  // Os tokens de `globais.css`, não `emerald-600`/`red-600` crus: no tema escuro
  // eles sobem de tom sozinhos, e verde-escuro sobre fundo escuro é ilegível.
  const cor = movimento
    ? {
        entrada: 'text-receita',
        saida: 'text-despesa',
        // Transferência não é receita nem despesa (D-011) — sem cor de sinal.
        neutro: 'text-transferencia',
      }[movimento]
    : colorirPorSinal
      ? numero < 0
        ? 'text-despesa'
        : 'text-texto-forte'
      : 'text-texto-forte'

  return (
    <span className={clsx('tabular whitespace-nowrap', TAMANHOS[tamanho], cor, className)}>
      {movimento ? formatarDinheiroComSinal(valor ?? 0, movimento) : formatarDinheiro(valor)}
    </span>
  )
}
