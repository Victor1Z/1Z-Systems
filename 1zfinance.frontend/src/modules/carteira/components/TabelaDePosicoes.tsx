import { Etiqueta } from '@/shared/components/Etiqueta'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { PercentualDaCarteira, QuantidadeDeAtivo, ValorDaCarteira } from './ValorDaCarteira'
import { ROTULO_TIPO_ATIVO } from '../utils/rotulos'
import type { Alocacao, Posicao } from '../types'

interface TabelaDePosicoesProps {
  posicoes: Posicao[]
  alocacoes: Alocacao[]
  carregando?: boolean
}

/**
 * Os ativos da carteira, com tudo o que a especificação pede: código, tipo,
 * quantidade, preço médio, preço atual, saldo, rentabilidade, variação,
 * % da carteira, % ideal e o indicador de compra.
 *
 * O `% ideal` e o "Comprar?" vêm da **classe** do ativo, não do papel (C-04):
 * a meta é de alocação ("40% em ações"), então todos os papéis de uma classe
 * exibem o mesmo indicador — o que está defasado é a classe, e é nela que o
 * próximo aporte deve entrar.
 */
export function TabelaDePosicoes({
  posicoes,
  alocacoes,
  carregando = false,
}: TabelaDePosicoesProps) {
  if (carregando) {
    return <Esqueleto className="h-64 w-full" />
  }

  if (posicoes.length === 0) {
    return (
      <p className="py-12 text-center text-sm text-texto-suave">
        Nenhum ativo em carteira. Registre uma compra para começar.
      </p>
    )
  }

  const porClasse = new Map(alocacoes.map((alocacao) => [alocacao.tipoAtivo, alocacao]))

  return (
    <div className="overflow-x-auto">
      <table className="w-full min-w-[64rem] text-sm">
        <thead>
          <tr className="border-b border-borda text-left text-xs text-texto-suave">
            <th className="px-3 py-2 font-medium">Ativo</th>
            <th className="px-3 py-2 text-right font-medium">Quantidade</th>
            <th className="px-3 py-2 text-right font-medium">Preço médio</th>
            <th className="px-3 py-2 text-right font-medium">Preço atual</th>
            <th className="px-3 py-2 text-right font-medium">Saldo</th>
            <th className="px-3 py-2 text-right font-medium">Variação</th>
            <th className="px-3 py-2 text-right font-medium">Rentab.</th>
            <th className="px-3 py-2 text-right font-medium">% carteira</th>
            <th className="px-3 py-2 text-right font-medium">% ideal</th>
            <th className="px-3 py-2 text-center font-medium">Comprar?</th>
          </tr>
        </thead>
        <tbody>
          {posicoes.map((posicao) => {
            const classe = porClasse.get(posicao.tipoAtivo)

            return (
              <tr
                key={posicao.ativoId}
                className="border-b border-borda-suave last:border-0 hover:bg-superficie-suave"
              >
                <td className="px-3 py-2.5">
                  <div className="flex flex-col">
                    <span className="font-medium text-texto-forte">{posicao.codigo}</span>
                    <span className="text-xs text-texto-suave">
                      {ROTULO_TIPO_ATIVO[posicao.tipoAtivo]}
                      {posicao.nome ? ` · ${posicao.nome}` : ''}
                    </span>
                  </div>
                </td>
                <td className="px-3 py-2.5 text-right">
                  <QuantidadeDeAtivo valor={posicao.quantidade} />
                </td>
                <td className="px-3 py-2.5 text-right">
                  <ValorDaCarteira valor={posicao.precoMedio} />
                </td>
                <td className="px-3 py-2.5 text-right">
                  <ValorDaCarteira valor={posicao.precoAtual} />
                </td>
                <td className="px-3 py-2.5 text-right">
                  <ValorDaCarteira valor={posicao.saldoAtual} />
                </td>
                <td className="px-3 py-2.5 text-right">
                  <PercentualDaCarteira valor={posicao.variacaoPercentual} colorirPorSinal />
                </td>
                <td className="px-3 py-2.5 text-right">
                  <PercentualDaCarteira valor={posicao.rentabilidade} colorirPorSinal />
                </td>
                <td className="px-3 py-2.5 text-right">
                  <PercentualDaCarteira valor={posicao.percentualDaCarteira} />
                </td>
                <td className="px-3 py-2.5 text-right">
                  <PercentualDaCarteira valor={classe?.percentualIdeal ?? null} />
                </td>
                <td className="px-3 py-2.5 text-center">
                  {classe?.comprar ? (
                    <Etiqueta tom="positivo">Comprar</Etiqueta>
                  ) : (
                    <span className="text-texto-tenue">—</span>
                  )}
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}
