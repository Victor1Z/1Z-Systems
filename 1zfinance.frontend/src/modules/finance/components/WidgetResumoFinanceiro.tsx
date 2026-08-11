import { Link } from 'react-router-dom'
import { Cartao, CabecalhoCartao, CorpoCartao } from '@/shared/components/Cartao'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { mesReferenciaAtual } from '@/shared/formatting/datas'
import { formatarDinheiro } from '@/shared/formatting/dinheiro'
import { ValorMonetario } from './ValorMonetario'
import { useResumoMensal } from '../hooks/usar-dashboard'

/**
 * Widget que o 1Z Finance publica no dashboard geral.
 *
 * O núcleo não sabe o que tem aqui dentro — só recebe o componente pela
 * definição do módulo e o posiciona na grade.
 */
export function WidgetResumoFinanceiro() {
  const mes = mesReferenciaAtual()
  const { data, isPending } = useResumoMensal(mes)

  return (
    <Cartao>
      <CabecalhoCartao
        titulo="Resumo financeiro"
        descricao="Mês corrente"
        acao={
          <Link to="/finance" className="text-xs font-medium text-marca-texto hover:underline">
            Abrir
          </Link>
        }
      />

      <CorpoCartao>
        {isPending ? (
          <div className="flex flex-col gap-2">
            <Esqueleto className="h-8 w-40" />
            <Esqueleto className="h-4 w-56" />
          </div>
        ) : (
          <>
            <p className="text-xs text-texto-suave">Saldo realizado</p>
            <ValorMonetario valor={data?.saldoRealizado} tamanho="grande" colorirPorSinal />

            <dl className="mt-4 grid grid-cols-2 gap-3 text-sm">
              <div>
                <dt className="text-xs text-texto-suave">Receitas</dt>
                <dd>
                  <ValorMonetario valor={data?.receitasRealizadas} tipo="Receita" />
                </dd>
              </div>
              <div>
                <dt className="text-xs text-texto-suave">Despesas</dt>
                <dd>
                  <ValorMonetario valor={data?.despesasRealizadas} tipo="Despesa" />
                </dd>
              </div>
            </dl>

            {data && data.quantidadeAtrasadas > 0 && (
              <p className="mt-4 rounded-lg bg-amber-50 px-3 py-2 text-xs text-amber-900 dark:bg-amber-500/12 dark:text-amber-200">
                {data.quantidadeAtrasadas} em atraso · {formatarDinheiro(data.valorAtrasado)}
              </p>
            )}
          </>
        )}
      </CorpoCartao>
    </Cartao>
  )
}
