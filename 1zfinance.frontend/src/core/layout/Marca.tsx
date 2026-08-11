import clsx from 'clsx'
import { configuracao } from '@/app/configuration'

interface MarcaProps {
  className?: string
  compacta?: boolean
}

export function Marca({ className, compacta = false }: MarcaProps) {
  return (
    <div className={clsx('flex items-center gap-2.5', className)}>
      <span className="flex size-8 items-center justify-center rounded-lg bg-marca-700 text-sm font-bold text-white">
        {configuracao.produto.nomeCurto}
      </span>
      {!compacta && (
        <span className="text-base font-semibold text-texto-forte">{configuracao.produto.nome}</span>
      )}
    </div>
  )
}
