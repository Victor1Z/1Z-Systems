import { useState } from 'react'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { Botao } from '@/shared/components/Botao'
import { Cartao, CabecalhoCartao, CorpoCartao } from '@/shared/components/Cartao'
import { EstadoVazio } from '@/shared/components/EstadoVazio'
import { Etiqueta } from '@/shared/components/Etiqueta'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import { CartaoIndicadorDaCarteira } from '../components/CartaoIndicadorDaCarteira'
import { FormularioCarteira } from '../components/FormularioCarteira'
import { FormularioMovimentacao } from '../components/FormularioMovimentacao'
import { GraficoDeEvolucao } from '../components/GraficoDeEvolucao'
import { PainelDeAlocacao } from '../components/PainelDeAlocacao'
import { SeletorDeCarteira } from '../components/SeletorDeCarteira'
import { TabelaDePosicoes } from '../components/TabelaDePosicoes'
import { PercentualDaCarteira, ValorDaCarteira } from '../components/ValorDaCarteira'
import { useCarteiras } from '../hooks/usar-carteiras'
import { useEvolucaoDaCarteira, useResumoDaCarteira } from '../hooks/usar-dashboard-carteira'
import { PERIODOS } from '../utils/periodos'
import type { PeriodoDoDashboard } from '../types'

export function PaginaDashboardCarteira() {
  useTituloPagina('Carteira')

  const [periodo, setPeriodo] = useState<PeriodoDoDashboard>('30d')
  const [formularioCarteira, setFormularioCarteira] = useState(false)
  const [formularioMovimentacao, setFormularioMovimentacao] = useState(false)

  const { data: carteiras, isPending: carregandoCarteiras } = useCarteiras()
  const { data: resumo, isPending: carregandoResumo } = useResumoDaCarteira()
  const { data: evolucao, isPending: carregandoEvolucao } = useEvolucaoDaCarteira(periodo)

  const semCarteira = !carregandoCarteiras && (carteiras ?? []).length === 0

  return (
    <>
      <CabecalhoPagina
        titulo="Carteira"
        descricao="Patrimônio, rentabilidade e alocação — tudo calculado a partir das suas movimentações."
        acoes={
          <>
            <SeletorDeCarteira aoCriarNova={() => setFormularioCarteira(true)} />
            <Botao icone="mais" onClick={() => setFormularioMovimentacao(true)}>
              Nova movimentação
            </Botao>
          </>
        }
      />

      {semCarteira ? (
        <EstadoVazio
          icone="carteira"
          titulo="Nenhuma carteira cadastrada"
          descricao="Crie uma carteira para começar a registrar seus investimentos."
        />
      ) : (
        <div className="flex flex-col gap-6">
          {/*
            Cotação indisponível é avisada, não silenciada: o patrimônio exibido
            está incompleto, e mostrá-lo sem ressalva faria o usuário acreditar
            num número menor do que o real.
          */}
          {resumo && resumo.cotacoesIndisponiveis > 0 && (
            <p className="rounded-lg border border-borda bg-superficie-suave px-4 py-3 text-sm text-texto-suave">
              <Etiqueta tom="atencao">Atenção</Etiqueta>{' '}
              {resumo.cotacoesIndisponiveis} ativo(s) sem preço atual — o patrimônio abaixo está
              incompleto. Classes como renda fixa e cripto ainda não têm fonte de cotação.
            </p>
          )}

          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <CartaoIndicadorDaCarteira
              rotulo="Patrimônio atual"
              carregando={carregandoResumo}
              valor={
                <ValorDaCarteira valor={resumo?.patrimonioAtual ?? null} tamanho="grande" />
              }
              detalhe={`${resumo?.quantidadeDeAtivos ?? 0} ativo(s) em carteira`}
            />

            <CartaoIndicadorDaCarteira
              rotulo="Custo investido"
              carregando={carregandoResumo}
              valor={<ValorDaCarteira valor={resumo?.custoTotal} tamanho="grande" />}
              detalhe={
                <>
                  Total aportado:{' '}
                  <ValorDaCarteira valor={resumo?.totalInvestido} tamanho="pequeno" />
                </>
              }
            />

            <CartaoIndicadorDaCarteira
              rotulo="Rentabilidade"
              carregando={carregandoResumo}
              valor={
                <span className="text-2xl font-semibold">
                  <PercentualDaCarteira valor={resumo?.rentabilidade ?? null} colorirPorSinal />
                </span>
              }
              detalhe="Inclui proventos e vendas já realizadas"
            />

            <CartaoIndicadorDaCarteira
              rotulo="Proventos recebidos"
              carregando={carregandoResumo}
              valor={<ValorDaCarteira valor={resumo?.proventosRecebidos} tamanho="grande" />}
              detalhe={
                <>
                  Resultado realizado:{' '}
                  <ValorDaCarteira
                    valor={resumo?.resultadoRealizado}
                    tamanho="pequeno"
                    colorirPorSinal
                  />
                </>
              }
            />
          </div>

          <Cartao>
            <CabecalhoCartao
              titulo="Evolução do custo investido"
              descricao="Quanto já foi aportado ao longo do tempo — não é o valor de mercado no passado."
              acao={
                <div className="flex flex-wrap gap-1">
                  {PERIODOS.map((opcao) => (
                    <button
                      key={opcao.valor}
                      type="button"
                      onClick={() => setPeriodo(opcao.valor)}
                      aria-pressed={periodo === opcao.valor}
                      className={
                        periodo === opcao.valor
                          ? 'rounded-md bg-marca-700 px-2.5 py-1 text-xs font-medium text-white'
                          : 'rounded-md px-2.5 py-1 text-xs text-texto-suave hover:bg-superficie-forte'
                      }
                    >
                      {opcao.rotulo}
                    </button>
                  ))}
                </div>
              }
            />
            <CorpoCartao>
              <GraficoDeEvolucao dados={evolucao ?? []} carregando={carregandoEvolucao} />
            </CorpoCartao>
          </Cartao>

          <div className="grid gap-6 xl:grid-cols-[2fr_1fr]">
            <Cartao>
              <CabecalhoCartao
                titulo="Ativos da carteira"
                descricao="Preço médio, saldo e rentabilidade calculados a partir das movimentações."
              />
              <CorpoCartao className="p-0">
                <TabelaDePosicoes
                  posicoes={resumo?.posicoes ?? []}
                  alocacoes={resumo?.alocacoes ?? []}
                  carregando={carregandoResumo}
                />
              </CorpoCartao>
            </Cartao>

            <Cartao>
              <CabecalhoCartao
                titulo="Alocação"
                descricao="Participação real de cada classe contra a meta."
              />
              <CorpoCartao>
                <PainelDeAlocacao
                  alocacoes={resumo?.alocacoes ?? []}
                  carregando={carregandoResumo}
                />
              </CorpoCartao>
            </Cartao>
          </div>
        </div>
      )}

      <FormularioCarteira
        aberto={formularioCarteira}
        aoFechar={() => setFormularioCarteira(false)}
      />

      <FormularioMovimentacao
        aberto={formularioMovimentacao}
        aoFechar={() => setFormularioMovimentacao(false)}
      />
    </>
  )
}
