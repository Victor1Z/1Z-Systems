import { Link } from 'react-router-dom'
import { Cartao, CabecalhoCartao, CorpoCartao } from '@/shared/components/Cartao'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { PercentualDaCarteira, ValorDaCarteira } from './ValorDaCarteira'
import { useResumoDaCarteira } from '../hooks/usar-dashboard-carteira'

/**
 * Widget do 1Z Carteira no dashboard geral da plataforma. Três números e um
 * link — quem quer detalhe entra no módulo.
 */
export function WidgetResumoDaCarteira() {
  const { data: resumo, isPending } = useResumoDaCarteira()

  return (
    <Cartao>
      <CabecalhoCartao
        titulo="Carteira"
        descricao={resumo?.nome}
        acao={
          <Link to="/carteira" className="text-xs font-medium text-marca-texto hover:underline">
            Abrir
          </Link>
        }
      />
      <CorpoCartao className="grid grid-cols-3 gap-4">
        <Indicador rotulo="Patrimônio" carregando={isPending}>
          <ValorDaCarteira valor={resumo?.patrimonioAtual ?? null} tamanho="medio" />
        </Indicador>

        <Indicador rotulo="Investido" carregando={isPending}>
          <ValorDaCarteira valor={resumo?.custoTotal} tamanho="medio" />
        </Indicador>

        <Indicador rotulo="Rentabilidade" carregando={isPending}>
          <PercentualDaCarteira valor={resumo?.rentabilidade ?? null} colorirPorSinal />
        </Indicador>
      </CorpoCartao>
    </Cartao>
  )
}

function Indicador({
  rotulo,
  carregando,
  children,
}: {
  rotulo: string
  carregando: boolean
  children: React.ReactNode
}) {
  return (
    <div className="flex flex-col gap-1">
      <span className="text-xs text-texto-suave">{rotulo}</span>
      {carregando ? <Esqueleto className="h-5 w-20" /> : children}
    </div>
  )
}
