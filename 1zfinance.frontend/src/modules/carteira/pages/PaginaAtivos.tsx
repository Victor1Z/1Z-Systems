import { useState } from 'react'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { Cartao, CabecalhoCartao, CorpoCartao } from '@/shared/components/Cartao'
import { EstadoVazio } from '@/shared/components/EstadoVazio'
import { Etiqueta } from '@/shared/components/Etiqueta'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import { TabelaDePosicoes } from '../components/TabelaDePosicoes'
import { PercentualDaCarteira, QuantidadeDeAtivo, ValorDaCarteira } from '../components/ValorDaCarteira'
import { useResumoDaCarteira } from '../hooks/usar-dashboard-carteira'
import { OPCOES_TIPO_ATIVO, ROTULO_TIPO_ATIVO } from '../utils/rotulos'
import type { TipoAtivo } from '../types'

/**
 * Lista de ativos com filtro por classe e detalhe do papel selecionado.
 *
 * Consome o mesmo consolidado do dashboard em vez de uma consulta própria: o
 * backend já devolve todas as posições numa chamada, e pedir posição a posição
 * seria N requisições para mostrar a mesma tabela.
 */
export function PaginaAtivos() {
  useTituloPagina('Ativos')

  const [tipoAtivo, setTipoAtivo] = useState<TipoAtivo | ''>('')
  const [detalhe, setDetalhe] = useState<string | null>(null)

  const { data: resumo, isPending } = useResumoDaCarteira()

  const posicoes = (resumo?.posicoes ?? []).filter(
    (posicao) => tipoAtivo === '' || posicao.tipoAtivo === tipoAtivo,
  )

  const selecionada = posicoes.find((posicao) => posicao.ativoId === detalhe) ?? null

  return (
    <>
      <CabecalhoPagina
        titulo="Ativos"
        descricao="Os papéis desta carteira, com a posição calculada a partir das movimentações."
        acoes={
          <select
            aria-label="Filtrar por tipo de ativo"
            value={tipoAtivo}
            onChange={(evento) => setTipoAtivo(evento.target.value as TipoAtivo | '')}
            className="h-10 rounded-lg border border-borda-forte bg-superficie px-3 pr-8 text-sm text-texto-forte"
          >
            <option value="">Todos os tipos</option>
            {OPCOES_TIPO_ATIVO.map((opcao) => (
              <option key={opcao.valor} value={opcao.valor}>
                {opcao.rotulo}
              </option>
            ))}
          </select>
        }
      />

      {isPending ? (
        <Esqueleto className="h-64 w-full rounded-xl" />
      ) : posicoes.length === 0 ? (
        <EstadoVazio
          icone="carteira"
          titulo="Nenhum ativo nesta seleção"
          descricao="Registre uma compra ou troque o filtro de tipo de ativo."
        />
      ) : (
        <div className="flex flex-col gap-6">
          <Cartao>
            <CorpoCartao className="p-0">
              <TabelaDePosicoes posicoes={posicoes} alocacoes={resumo?.alocacoes ?? []} />
            </CorpoCartao>
          </Cartao>

          <Cartao>
            <CabecalhoCartao
              titulo="Detalhes do ativo"
              descricao="Escolha um papel para ver a composição do resultado."
              acao={
                <select
                  aria-label="Ativo"
                  value={detalhe ?? ''}
                  onChange={(evento) => setDetalhe(evento.target.value || null)}
                  className="h-9 rounded-lg border border-borda-forte bg-superficie px-3 pr-8 text-sm text-texto-forte"
                >
                  <option value="">Selecione…</option>
                  {posicoes.map((posicao) => (
                    <option key={posicao.ativoId} value={posicao.ativoId}>
                      {posicao.codigo}
                    </option>
                  ))}
                </select>
              }
            />
            <CorpoCartao>
              {selecionada === null ? (
                <p className="py-6 text-center text-sm text-texto-suave">
                  Nenhum ativo selecionado.
                </p>
              ) : (
                <dl className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
                  <Detalhe rotulo="Papel">
                    <span className="font-medium text-texto-forte">{selecionada.codigo}</span>
                    <Etiqueta className="ml-2">
                      {ROTULO_TIPO_ATIVO[selecionada.tipoAtivo]}
                    </Etiqueta>
                  </Detalhe>
                  <Detalhe rotulo="Quantidade">
                    <QuantidadeDeAtivo valor={selecionada.quantidade} />
                  </Detalhe>
                  <Detalhe rotulo="Preço médio">
                    <ValorDaCarteira valor={selecionada.precoMedio} />
                  </Detalhe>
                  <Detalhe rotulo="Preço atual">
                    <ValorDaCarteira valor={selecionada.precoAtual} />
                  </Detalhe>
                  <Detalhe rotulo="Custo da posição">
                    <ValorDaCarteira valor={selecionada.custoTotal} />
                  </Detalhe>
                  <Detalhe rotulo="Saldo a mercado">
                    <ValorDaCarteira valor={selecionada.saldoAtual} />
                  </Detalhe>
                  <Detalhe rotulo="Proventos recebidos">
                    <ValorDaCarteira valor={selecionada.proventosRecebidos} />
                  </Detalhe>
                  <Detalhe rotulo="Resultado realizado">
                    <ValorDaCarteira valor={selecionada.resultadoRealizado} colorirPorSinal />
                  </Detalhe>
                  <Detalhe rotulo="Variação sobre o preço médio">
                    <PercentualDaCarteira valor={selecionada.variacaoPercentual} colorirPorSinal />
                  </Detalhe>
                  <Detalhe rotulo="Rentabilidade">
                    <PercentualDaCarteira valor={selecionada.rentabilidade} colorirPorSinal />
                  </Detalhe>
                  <Detalhe rotulo="% da carteira">
                    <PercentualDaCarteira valor={selecionada.percentualDaCarteira} />
                  </Detalhe>
                  <Detalhe rotulo="Total investido no papel">
                    <ValorDaCarteira valor={selecionada.totalInvestido} />
                  </Detalhe>
                </dl>
              )}
            </CorpoCartao>
          </Cartao>
        </div>
      )}
    </>
  )
}

function Detalhe({ rotulo, children }: { rotulo: string; children: React.ReactNode }) {
  return (
    <div className="flex flex-col gap-0.5">
      <dt className="text-xs text-texto-suave">{rotulo}</dt>
      <dd className="text-sm">{children}</dd>
    </div>
  )
}
