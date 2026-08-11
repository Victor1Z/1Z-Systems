import { useMemo, useState } from 'react'
import clsx from 'clsx'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { formatarData } from '@/shared/formatting/datas'
import { formatarDinheiro } from '@/shared/formatting/dinheiro'
import type { PontoFluxoCaixa } from '../types'

interface GraficoFluxoCaixaProps {
  dados: PontoFluxoCaixa[]
  carregando?: boolean
}

const LARGURA = 720
const ALTURA = 200
const MARGEM = { topo: 12, direita: 8, base: 22, esquerda: 8 }

/**
 * Saldo acumulado ao longo do mês — uma série só, um eixo só.
 *
 * O corte entre **realizado** e **projetado** é a informação central da tela:
 * lançamento previsto não altera o saldo atual, só o projetado
 * ([[01 - 1Z Finance — Conceitos Financeiros]] §Cálculo do saldo). Por isso o
 * trecho projetado é tracejado e o ponto de corte é marcado — os dois números
 * nunca devem parecer o mesmo.
 *
 * SVG puro: uma dependência de gráficos para uma linha não se paga, e D-005 já
 * fechou a abordagem de construir os componentes no projeto.
 */
export function GraficoFluxoCaixa({ dados, carregando = false }: GraficoFluxoCaixaProps) {
  const [indiceAtivo, setIndiceAtivo] = useState<number | null>(null)

  const grafico = useMemo(() => calcularGeometria(dados), [dados])

  if (carregando) {
    return <Esqueleto className="h-52 w-full" />
  }

  if (!grafico) {
    return <p className="py-12 text-center text-sm text-texto-suave">Sem dados para o período.</p>
  }

  const { pontos, caminhoRealizado, caminhoProjetado, areaRealizada, yZero, indiceCorte } = grafico
  const ativo = indiceAtivo !== null ? pontos[indiceAtivo] : null

  return (
    <div className="relative">
      <svg
        viewBox={`0 0 ${LARGURA} ${ALTURA}`}
        className="h-52 w-full"
        role="img"
        aria-label="Saldo acumulado do mês, com trecho projetado"
        onMouseLeave={() => setIndiceAtivo(null)}
        onMouseMove={(evento) => {
          const caixa = evento.currentTarget.getBoundingClientRect()
          const proporcao = (evento.clientX - caixa.left) / caixa.width
          const indice = Math.round(proporcao * (pontos.length - 1))
          setIndiceAtivo(Math.min(Math.max(indice, 0), pontos.length - 1))
        }}
      >
        {/*
          Pintura por classe, não por atributo `stroke="#..."`: o SVG participa
          do tema como o resto da tela, e um hexadecimal fixo aqui sobreviveria à
          troca para o escuro — a linha do zero sumiria no fundo.
        */}
        {/* Linha do zero: cruzar para baixo dela é entrar no negativo. */}
        <line
          x1={MARGEM.esquerda}
          x2={LARGURA - MARGEM.direita}
          y1={yZero}
          y2={yZero}
          className="stroke-borda"
          strokeWidth={1}
        />

        <path d={areaRealizada} className="fill-marca-texto" fillOpacity={0.08} />

        <path
          d={caminhoRealizado}
          fill="none"
          className="stroke-marca-texto"
          strokeWidth={2}
          strokeLinecap="round"
          strokeLinejoin="round"
        />

        {caminhoProjetado && (
          <path
            d={caminhoProjetado}
            fill="none"
            className="stroke-marca-texto"
            strokeOpacity={0.55}
            strokeWidth={2}
            strokeDasharray="5 4"
            strokeLinecap="round"
          />
        )}

        {indiceCorte !== null && pontos[indiceCorte] && (
          <circle
            cx={pontos[indiceCorte].x}
            cy={pontos[indiceCorte].y}
            r={4}
            className="fill-marca-texto stroke-superficie"
            strokeWidth={2}
          />
        )}

        {ativo && (
          <>
            <line
              x1={ativo.x}
              x2={ativo.x}
              y1={MARGEM.topo}
              y2={ALTURA - MARGEM.base}
              className="stroke-texto-tenue"
              strokeWidth={1}
              strokeDasharray="3 3"
            />
            {/* Ponto vazado no trecho projetado, cheio no realizado. */}
            <circle
              cx={ativo.x}
              cy={ativo.y}
              r={5}
              className={clsx(
                'stroke-marca-texto',
                ativo.projetado ? 'fill-superficie' : 'fill-marca-texto',
              )}
              strokeWidth={2}
            />
          </>
        )}
      </svg>

      {ativo && (
        <div
          className="pointer-events-none absolute top-2 rounded-lg border border-borda bg-superficie px-3 py-2 text-xs shadow-lg"
          style={{
            left: `calc(${(ativo.x / LARGURA) * 100}% - 70px)`,
          }}
        >
          <p className="font-medium text-texto-forte">{formatarData(ativo.data)}</p>
          <p className="tabular mt-0.5 text-texto">{formatarDinheiro(ativo.saldo)}</p>
          <p className="mt-0.5 text-texto-tenue">{ativo.projetado ? 'Projetado' : 'Realizado'}</p>
        </div>
      )}

      <div className="mt-1 flex items-center justify-between text-xs text-texto-tenue">
        <span>{formatarData(pontos[0].data)}</span>
        <span className="flex items-center gap-3">
          <span className="flex items-center gap-1.5">
            <span className="h-0.5 w-4 bg-marca-texto" aria-hidden="true" /> Realizado
          </span>
          <span className="flex items-center gap-1.5">
            <span
              className="h-0.5 w-4 border-t-2 border-dashed border-marca-texto opacity-60"
              aria-hidden="true"
            />
            Projetado
          </span>
        </span>
        <span>{formatarData(pontos[pontos.length - 1].data)}</span>
      </div>
    </div>
  )
}

interface PontoGeometria {
  x: number
  y: number
  data: string
  saldo: string
  projetado: boolean
}

function calcularGeometria(dados: PontoFluxoCaixa[]) {
  if (dados.length < 2) return null

  const valores = dados.map((ponto) => Number(ponto.saldoAcumulado))
  const minimo = Math.min(...valores, 0)
  const maximo = Math.max(...valores, 0)
  const amplitude = maximo - minimo || 1

  const larguraUtil = LARGURA - MARGEM.esquerda - MARGEM.direita
  const alturaUtil = ALTURA - MARGEM.topo - MARGEM.base

  const paraY = (valor: number) =>
    MARGEM.topo + alturaUtil - ((valor - minimo) / amplitude) * alturaUtil

  const pontos: PontoGeometria[] = dados.map((ponto, indice) => ({
    x: MARGEM.esquerda + (indice / (dados.length - 1)) * larguraUtil,
    y: paraY(Number(ponto.saldoAcumulado)),
    data: ponto.data,
    saldo: ponto.saldoAcumulado,
    projetado: ponto.projetado,
  }))

  const indiceCorte = dados.findIndex((ponto) => ponto.projetado)
  // O último ponto realizado também entra no traçado projetado, senão a linha
  // ficaria com um vão entre os dois trechos.
  const realizados = indiceCorte === -1 ? pontos : pontos.slice(0, indiceCorte)
  const projetados = indiceCorte <= 0 ? [] : pontos.slice(indiceCorte - 1)

  const paraCaminho = (lista: PontoGeometria[]) =>
    lista.map((ponto, i) => `${i === 0 ? 'M' : 'L'}${ponto.x} ${ponto.y}`).join(' ')

  const base = ALTURA - MARGEM.base

  return {
    pontos,
    caminhoRealizado: paraCaminho(realizados),
    caminhoProjetado: projetados.length > 1 ? paraCaminho(projetados) : null,
    areaRealizada:
      realizados.length > 1
        ? `${paraCaminho(realizados)} L${realizados[realizados.length - 1].x} ${base} L${realizados[0].x} ${base} Z`
        : '',
    yZero: paraY(0),
    indiceCorte: indiceCorte > 0 ? indiceCorte - 1 : null,
  }
}
