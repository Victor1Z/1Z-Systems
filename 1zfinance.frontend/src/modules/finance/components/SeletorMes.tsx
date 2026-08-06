import { Botao } from '@/shared/components/Botao'
import { deslocarMesReferencia, formatarMesReferencia, mesReferenciaAtual } from '@/shared/formatting/datas'

interface SeletorMesProps {
  mes: string
  aoAlterar: (mes: string) => void
}

export function SeletorMes({ mes, aoAlterar }: SeletorMesProps) {
  const atual = mesReferenciaAtual()

  return (
    <div className="flex items-center gap-1">
      <Botao
        variante="secundario"
        tamanho="pequeno"
        onClick={() => aoAlterar(deslocarMesReferencia(mes, -1))}
        aria-label="Mês anterior"
      >
        ‹
      </Botao>

      <span className="min-w-40 text-center text-sm font-medium text-slate-700">
        {formatarMesReferencia(mes)}
      </span>

      <Botao
        variante="secundario"
        tamanho="pequeno"
        onClick={() => aoAlterar(deslocarMesReferencia(mes, 1))}
        aria-label="Próximo mês"
      >
        ›
      </Botao>

      {mes !== atual && (
        <Botao variante="discreto" tamanho="pequeno" onClick={() => aoAlterar(atual)}>
          Hoje
        </Botao>
      )}
    </div>
  )
}
