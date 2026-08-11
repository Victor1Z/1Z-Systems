import clsx from 'clsx'
import { formatarDinheiro } from '@/shared/formatting/dinheiro'
import type { Decimal } from '../types'

const TAMANHOS = {
  pequeno: 'text-xs',
  medio: 'text-sm',
  grande: 'text-2xl font-semibold',
}

interface ValorDaCarteiraProps {
  valor: Decimal | number | null | undefined
  /** Colore por sinal — verde no lucro, vermelho no prejuízo. */
  colorirPorSinal?: boolean
  tamanho?: keyof typeof TAMANHOS
  className?: string
}

/**
 * Dinheiro numa tela da carteira.
 *
 * Componente próprio, e não o `ValorMonetario` do 1Z Finance, porque um módulo
 * não importa de dentro de outro (princípio arquitetural nº 1) — e porque o que
 * eles precisam colorir é diferente: lá é receita × despesa, aqui é lucro ×
 * prejuízo.
 *
 * **Ausência não é zero.** `null` vira "—", nunca `R$ 0,00`: preço indisponível
 * (fonte fora do ar, classe ainda sem provedor) mostrado como zero faria o
 * usuário acreditar que a posição perdeu todo o valor.
 */
export function ValorDaCarteira({
  valor,
  colorirPorSinal = false,
  tamanho = 'medio',
  className,
}: ValorDaCarteiraProps) {
  if (valor === null || valor === undefined) {
    return (
      <span
        className={clsx('tabular text-texto-tenue', TAMANHOS[tamanho], className)}
        title="Cotação indisponível"
      >
        —
      </span>
    )
  }

  const numero = Number(valor)

  // Tokens de `globais.css`, não cores cruas: no tema escuro eles sobem de tom
  // sozinhos, e verde-escuro sobre fundo escuro é ilegível.
  const cor = colorirPorSinal
    ? numero < 0
      ? 'text-despesa'
      : numero > 0
        ? 'text-receita'
        : 'text-texto-forte'
    : 'text-texto-forte'

  return (
    <span className={clsx('tabular whitespace-nowrap', TAMANHOS[tamanho], cor, className)}>
      {formatarDinheiro(valor)}
    </span>
  )
}

interface PercentualProps {
  valor: Decimal | null | undefined
  colorirPorSinal?: boolean
  className?: string
}

/**
 * Percentual que a API já entregou em pontos percentuais (`"12.50"` = 12,5%).
 *
 * Não usa `formatarPercentual` de `shared/formatting`: aquele espera fração
 * (0,125) e dividir aqui seria fazer conta com dinheiro no frontend, que é
 * exatamente o que D-014 proíbe.
 */
export function PercentualDaCarteira({ valor, colorirPorSinal = false, className }: PercentualProps) {
  if (valor === null || valor === undefined) {
    return <span className={clsx('tabular text-texto-tenue', className)}>—</span>
  }

  const numero = Number(valor)

  const cor = colorirPorSinal
    ? numero < 0
      ? 'text-despesa'
      : numero > 0
        ? 'text-receita'
        : 'text-texto-forte'
    : 'text-texto'

  const sinal = colorirPorSinal && numero > 0 ? '+' : ''

  return (
    <span className={clsx('tabular whitespace-nowrap', cor, className)}>
      {sinal}
      {numero.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}%
    </span>
  )
}

/**
 * Quantidade de unidades — **não é dinheiro**: pode ter até oito casas, porque
 * cripto se compra em fração. Chega da API como string já formatada, e o único
 * trabalho aqui é trocar o ponto decimal pela vírgula.
 */
export function QuantidadeDeAtivo({ valor, className }: { valor: Decimal; className?: string }) {
  return (
    <span className={clsx('tabular whitespace-nowrap text-texto', className)}>
      {valor.replace('.', ',')}
    </span>
  )
}
