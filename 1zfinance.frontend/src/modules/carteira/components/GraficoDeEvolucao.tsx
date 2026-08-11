import { useMemo, useState } from 'react'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { formatarData } from '@/shared/formatting/datas'
import { formatarDinheiro } from '@/shared/formatting/dinheiro'
import type { PontoDeEvolucao } from '../types'

interface GraficoDeEvolucaoProps {
  dados: PontoDeEvolucao[]
  carregando?: boolean
}

const LARGURA = 720
const ALTURA = 200
const MARGEM = { topo: 12, direita: 8, base: 22, esquerda: 8 }

/**
 * Curva do **custo investido** ao longo do tempo (C-03).
 *
 * Não é patrimônio a mercado, e a diferença importa: esta linha responde
 * "quanto eu já coloquei nisso", não "quanto isso valia naquele dia". Marcar a
 * mercado no passado exigiria preço histórico diário de cada papel — importar o
 * COTAHIST da B3 ou manter um snapshot diário, que ainda não há agendador para
 * rodar. O rótulo da tela diz isso explicitamente para ninguém ler a curva como
 * valorização.
 *
 * SVG puro, sem biblioteca de gráficos: D-005 já fechou a abordagem de construir
 * os componentes no projeto, e uma linha não paga uma dependência.
 */
export function GraficoDeEvolucao({ dados, carregando = false }: GraficoDeEvolucaoProps) {
  const [indiceAtivo, setIndiceAtivo] = useState<number | null>(null)

  const grafico = useMemo(() => calcularGeometria(dados), [dados])

  if (carregando) {
    return <Esqueleto className="h-52 w-full" />
  }

  if (!grafico) {
    return (
      <p className="py-12 text-center text-sm text-texto-suave">
        Sem movimentações no período.
      </p>
    )
  }

  const { pontos, caminho, area } = grafico
  const ativo = indiceAtivo !== null ? pontos[indiceAtivo] : null

  return (
    <div className="relative">
      <svg
        viewBox={`0 0 ${LARGURA} ${ALTURA}`}
        className="h-52 w-full"
        role="img"
        aria-label="Evolução do custo investido"
        onMouseLeave={() => setIndiceAtivo(null)}
      >
        <path d={area} className="fill-marca-600/10" />
        <path
          d={caminho}
          fill="none"
          strokeWidth={2}
          strokeLinejoin="round"
          strokeLinecap="round"
          className="stroke-marca-600"
        />

        {ativo && (
          <circle cx={ativo.x} cy={ativo.y} r={4} className="fill-marca-600 stroke-superficie" strokeWidth={2} />
        )}

        {/*
          Faixas invisíveis de captura: uma por ponto, cobrindo a altura toda.
          Sem elas, acertar um ponto de 4px com o mouse seria trabalho manual.
        */}
        {pontos.map((ponto, indice) => (
          <rect
            key={ponto.data}
            x={ponto.x - grafico.passo / 2}
            y={0}
            width={grafico.passo}
            height={ALTURA}
            fill="transparent"
            onMouseEnter={() => setIndiceAtivo(indice)}
          />
        ))}
      </svg>

      {ativo && (
        <div className="pointer-events-none absolute top-2 left-2 rounded-lg border border-borda bg-superficie px-3 py-2 text-xs shadow-sm">
          <p className="text-texto-suave">{formatarData(ativo.data)}</p>
          <p className="font-semibold text-texto-forte">{formatarDinheiro(ativo.valor)}</p>
          <p className="text-texto-tenue">investido</p>
        </div>
      )}
    </div>
  )
}

interface PontoDesenhado {
  data: string
  valor: string
  x: number
  y: number
}

function calcularGeometria(dados: PontoDeEvolucao[]) {
  if (dados.length === 0) {
    return null
  }

  const valores = dados.map((ponto) => Number(ponto.custoAcumulado))

  const maximo = Math.max(...valores, 0)
  // Piso em zero e não no mínimo da série: o custo investido parte do zero, e
  // uma escala que começasse no menor valor exageraria variações pequenas.
  const amplitude = maximo === 0 ? 1 : maximo

  const alturaUtil = ALTURA - MARGEM.topo - MARGEM.base
  const larguraUtil = LARGURA - MARGEM.esquerda - MARGEM.direita
  const passo = dados.length > 1 ? larguraUtil / (dados.length - 1) : larguraUtil

  const pontos: PontoDesenhado[] = dados.map((ponto, indice) => ({
    data: ponto.data,
    valor: ponto.custoAcumulado,
    x: MARGEM.esquerda + (dados.length > 1 ? indice * passo : larguraUtil / 2),
    y: MARGEM.topo + alturaUtil - (Number(ponto.custoAcumulado) / amplitude) * alturaUtil,
  }))

  const caminho = pontos
    .map((ponto, indice) => `${indice === 0 ? 'M' : 'L'} ${ponto.x} ${ponto.y}`)
    .join(' ')

  const base = MARGEM.topo + alturaUtil
  const area = `${caminho} L ${pontos.at(-1)!.x} ${base} L ${pontos[0].x} ${base} Z`

  return { pontos, caminho, area, passo: dados.length > 1 ? passo : larguraUtil }
}
