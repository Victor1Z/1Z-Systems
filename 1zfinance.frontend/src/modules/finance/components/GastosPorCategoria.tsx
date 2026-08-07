import { Esqueleto } from '@/shared/components/TelaCarregando'
import { formatarDinheiro, formatarPercentual } from '@/shared/formatting/dinheiro'
import type { GastoPorCategoria } from '../types'

interface GastosPorCategoriaProps {
  dados: GastoPorCategoria[]
  carregando?: boolean
}

/**
 * Barras horizontais ordenadas por valor — a leitura é comparação de magnitude
 * entre categorias, e barra horizontal acomoda rótulo longo sem girar texto
 * (rosca esconderia justamente a comparação).
 *
 * A cor vem da própria categoria (identidade, definida pelo usuário), nunca da
 * posição no ranking: reordenar a lista não repinta as barras. Nome e valor
 * ficam sempre visíveis em tinta neutra, então a informação nunca depende só
 * da cor.
 */
export function GastosPorCategoria({ dados, carregando = false }: GastosPorCategoriaProps) {
  if (carregando) {
    return (
      <div className="flex flex-col gap-3">
        {Array.from({ length: 5 }, (_, indice) => (
          <Esqueleto key={indice} className="h-9 w-full" />
        ))}
      </div>
    )
  }

  if (dados.length === 0) {
    return <p className="py-8 text-center text-sm text-texto-suave">Nenhum gasto no período.</p>
  }

  const maior = Math.max(...dados.map((item) => Number(item.valor)), 0)

  return (
    <ol className="flex flex-col gap-3">
      {dados.map((item) => {
        const proporcao = maior > 0 ? Number(item.valor) / maior : 0

        return (
          <li key={item.categoriaId} className="flex flex-col gap-1">
            <div className="flex items-baseline justify-between gap-3 text-sm">
              <span className="flex min-w-0 items-center gap-2">
                <span
                  className="size-2.5 shrink-0 rounded-full"
                  style={{ backgroundColor: item.cor }}
                  aria-hidden="true"
                />
                <span className="truncate text-texto">{item.categoriaNome}</span>
              </span>

              <span className="flex shrink-0 items-baseline gap-2">
                <span className="tabular text-texto-forte">{formatarDinheiro(item.valor)}</span>
                <span className="tabular text-xs text-texto-tenue">
                  {formatarPercentual(item.participacao)}
                </span>
              </span>
            </div>

            {/* Trilho recessivo + barra fina com extremidade arredondada. */}
            <div className="h-2 w-full overflow-hidden rounded-full bg-superficie-forte">
              <div
                className="h-full rounded-full transition-[width] duration-300"
                style={{
                  width: `${Math.max(proporcao * 100, 1)}%`,
                  backgroundColor: item.cor,
                }}
                role="presentation"
              />
            </div>
          </li>
        )
      })}
    </ol>
  )
}
