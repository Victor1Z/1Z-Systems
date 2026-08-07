import { useState } from 'react'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { Cartao, CabecalhoCartao, CorpoCartao } from '@/shared/components/Cartao'
import { mesReferenciaAtual } from '@/shared/formatting/datas'
import { formatarDinheiro } from '@/shared/formatting/dinheiro'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import { CartaoIndicador } from '../components/CartaoIndicador'
import { GastosPorCategoria } from '../components/GastosPorCategoria'
import { GraficoFluxoCaixa } from '../components/GraficoFluxoCaixa'
import { SeletorMes } from '../components/SeletorMes'
import { useFluxoCaixa, useGastosPorCategoria, useResumoMensal } from '../hooks/usar-dashboard'

export function PaginaDashboardFinance() {
  useTituloPagina('Financeiro')
  const [mes, setMes] = useState(mesReferenciaAtual())

  const resumo = useResumoMensal(mes)
  const fluxo = useFluxoCaixa(mes)
  const gastos = useGastosPorCategoria(mes)

  const dados = resumo.data

  return (
    <>
      <CabecalhoPagina
        titulo="Financeiro"
        descricao="Visão do mês e projeção do saldo."
        acoes={<SeletorMes mes={mes} aoAlterar={setMes} />}
      />

      {/*
        Saldo realizado e saldo projetado são dois números diferentes e aparecem
        separados de propósito: previsto não altera o saldo atual, só o projetado.
      */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <CartaoIndicador
          rotulo="Receitas realizadas"
          valor={dados?.receitasRealizadas}
          apoio={dados ? `Previstas: ${formatarDinheiro(dados.receitasPrevistas)}` : undefined}
          tom="receita"
          carregando={resumo.isPending}
        />
        <CartaoIndicador
          rotulo="Despesas realizadas"
          valor={dados?.despesasRealizadas}
          apoio={dados ? `Previstas: ${formatarDinheiro(dados.despesasPrevistas)}` : undefined}
          tom="despesa"
          carregando={resumo.isPending}
        />
        <CartaoIndicador
          rotulo="Saldo realizado"
          valor={dados?.saldoRealizado}
          apoio="Somente o que já foi pago ou recebido."
          carregando={resumo.isPending}
        />
        <CartaoIndicador
          rotulo="Saldo projetado"
          valor={dados?.saldoProjetado}
          apoio="Inclui previstos e pendentes do mês."
          tom={Number(dados?.saldoProjetado ?? 0) < 0 ? 'alerta' : 'neutro'}
          carregando={resumo.isPending}
        />
      </div>

      {dados && dados.quantidadeAtrasadas > 0 && (
        <div className="mt-4 flex flex-wrap items-center gap-2 rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900 dark:border-amber-500/30 dark:bg-amber-500/12 dark:text-amber-200">
          <strong className="font-semibold">
            {dados.quantidadeAtrasadas} lançamento(s) em atraso
          </strong>
          <span>somando {formatarDinheiro(dados.valorAtrasado)}.</span>
        </div>
      )}

      <div className="mt-4 grid grid-cols-1 gap-4 lg:grid-cols-3">
        <Cartao className="lg:col-span-2">
          <CabecalhoCartao
            titulo="Fluxo de caixa"
            descricao="Saldo acumulado no mês — trecho tracejado é projeção."
          />
          <CorpoCartao>
            <GraficoFluxoCaixa dados={fluxo.data ?? []} carregando={fluxo.isPending} />
          </CorpoCartao>
        </Cartao>

        <Cartao>
          <CabecalhoCartao titulo="Gastos por categoria" descricao="Despesas realizadas no mês." />
          <CorpoCartao>
            <GastosPorCategoria dados={gastos.data ?? []} carregando={gastos.isPending} />
          </CorpoCartao>
        </Cartao>
      </div>

      <Cartao className="mt-4">
        <CabecalhoCartao titulo="Patrimônio" descricao="Soma das contas marcadas como patrimônio." />
        <CorpoCartao>
          <CartaoIndicador
            rotulo="Total"
            valor={dados?.patrimonio}
            carregando={resumo.isPending}
          />
        </CorpoCartao>
      </Cartao>
    </>
  )
}
