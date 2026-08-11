import type { ReactNode } from 'react'
import { Cartao, CorpoCartao } from '@/shared/components/Cartao'
import { Esqueleto } from '@/shared/components/TelaCarregando'

interface CartaoIndicadorDaCarteiraProps {
  rotulo: string
  /** Já formatado — o componente não sabe se é dinheiro, percentual ou contagem. */
  valor: ReactNode
  detalhe?: ReactNode
  carregando?: boolean
}

export function CartaoIndicadorDaCarteira({
  rotulo,
  valor,
  detalhe,
  carregando = false,
}: CartaoIndicadorDaCarteiraProps) {
  return (
    <Cartao>
      <CorpoCartao className="flex flex-col gap-1">
        <p className="text-xs text-texto-suave">{rotulo}</p>
        {carregando ? <Esqueleto className="h-8 w-28" /> : valor}
        {detalhe && <div className="text-xs text-texto-suave">{detalhe}</div>}
      </CorpoCartao>
    </Cartao>
  )
}
