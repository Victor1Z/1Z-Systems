import { Link } from 'react-router-dom'
import { Icone } from './Icone'
import type { NomeIcone } from '@/core/modules/tipos'

interface EstadoVazioProps {
  icone?: NomeIcone
  titulo: string
  descricao?: string
  acao?: { rotulo: string; para: string }
}

export function EstadoVazio({ icone = 'lista', titulo, descricao, acao }: EstadoVazioProps) {
  return (
    <div className="flex flex-col items-center justify-center gap-3 rounded-xl border border-dashed border-borda-forte bg-superficie px-6 py-14 text-center">
      <span className="flex size-11 items-center justify-center rounded-full bg-superficie-forte text-texto-tenue">
        <Icone nome={icone} tamanho={22} />
      </span>
      <h2 className="text-sm font-semibold text-texto-forte">{titulo}</h2>
      {descricao && <p className="max-w-sm text-sm text-texto-suave">{descricao}</p>}
      {acao && (
        <Link
          to={acao.para}
          className="mt-1 rounded-lg bg-marca-700 px-4 py-2 text-sm font-medium text-white hover:bg-marca-800"
        >
          {acao.rotulo}
        </Link>
      )}
    </div>
  )
}
