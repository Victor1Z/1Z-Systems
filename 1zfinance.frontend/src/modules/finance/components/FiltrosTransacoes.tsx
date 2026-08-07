import { CampoSelecao, CampoTexto } from '@/shared/components/Campo'
import { Botao } from '@/shared/components/Botao'
import { useContas } from '../hooks/usar-contas'
import { useCategorias } from '../hooks/usar-categorias'
import { ROTULO_STATUS, ROTULO_TIPO_TRANSACAO, paraOpcoes } from '../utils/rotulos'
import type { FiltrosTransacao } from '../types'

interface FiltrosTransacoesProps {
  filtros: FiltrosTransacao
  aoAlterar: (filtros: FiltrosTransacao) => void
  aoLimpar: () => void
}

export function FiltrosTransacoes({ filtros, aoAlterar, aoLimpar }: FiltrosTransacoesProps) {
  const { data: contas } = useContas()
  const { data: categorias } = useCategorias()

  // Trocar qualquer filtro volta para a primeira página — senão a tela pode
  // abrir vazia numa página que não existe mais no novo recorte.
  function alterar(parcial: Partial<FiltrosTransacao>) {
    aoAlterar({ ...filtros, ...parcial, pagina: 1 })
  }

  return (
    <div className="mb-4 grid gap-3 rounded-xl border border-borda bg-superficie p-4 sm:grid-cols-2 lg:grid-cols-4">
      <CampoTexto
        rotulo="Buscar"
        placeholder="Descrição do lançamento"
        value={filtros.texto ?? ''}
        onChange={(evento) => alterar({ texto: evento.target.value })}
      />

      <CampoTexto
        rotulo="De"
        type="date"
        value={filtros.dataInicio ?? ''}
        onChange={(evento) => alterar({ dataInicio: evento.target.value })}
      />

      <CampoTexto
        rotulo="Até"
        type="date"
        value={filtros.dataFim ?? ''}
        onChange={(evento) => alterar({ dataFim: evento.target.value })}
      />

      <CampoSelecao
        rotulo="Tipo"
        placeholder="Todos"
        opcoes={paraOpcoes(ROTULO_TIPO_TRANSACAO)}
        value={filtros.tipoTransacao ?? ''}
        onChange={(evento) =>
          alterar({
            tipoTransacao: (evento.target.value || undefined) as FiltrosTransacao['tipoTransacao'],
          })
        }
      />

      <CampoSelecao
        rotulo="Status"
        placeholder="Todos"
        opcoes={paraOpcoes(ROTULO_STATUS)}
        value={filtros.status ?? ''}
        onChange={(evento) =>
          alterar({ status: (evento.target.value || undefined) as FiltrosTransacao['status'] })
        }
      />

      <CampoSelecao
        rotulo="Conta"
        placeholder="Todas"
        opcoes={(contas ?? []).map((conta) => ({ valor: conta.id, rotulo: conta.nome }))}
        value={filtros.contaId ?? ''}
        onChange={(evento) => alterar({ contaId: evento.target.value || undefined })}
      />

      <CampoSelecao
        rotulo="Categoria"
        placeholder="Todas"
        opcoes={(categorias ?? []).map((categoria) => ({
          valor: categoria.id,
          rotulo: categoria.nome,
        }))}
        value={filtros.categoriaId ?? ''}
        onChange={(evento) => alterar({ categoriaId: evento.target.value || undefined })}
      />

      <div className="flex items-end">
        <Botao variante="secundario" onClick={aoLimpar} className="w-full">
          Limpar filtros
        </Botao>
      </div>
    </div>
  )
}
