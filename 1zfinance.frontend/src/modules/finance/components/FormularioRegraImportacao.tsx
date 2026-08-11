import { useEffect, useState } from 'react'
import { Botao } from '@/shared/components/Botao'
import { CampoSelecao, CampoTexto } from '@/shared/components/Campo'
import { Modal } from '@/shared/components/Modal'
import { useCategoriasPorTipo } from '../hooks/usar-categorias'
import { useSalvarRegraImportacao } from '../hooks/usar-importacoes'
import {
  ROTULO_CLASSIFICACAO_IMPORTACAO,
  ROTULO_TIPO_CORRESPONDENCIA,
  paraOpcoes,
} from '../utils/rotulos'
import type { ClassificacaoImportacao, ItemImportacao, TipoCorrespondencia } from '../types'

interface FormularioRegraImportacaoProps {
  aberto: boolean
  aoFechar: () => void
  /** Linha que originou a regra — pré-preenche o padrão e a classificação. */
  item: ItemImportacao | null
}

/**
 * Cria uma regra de `MEMO` a partir de uma linha da prévia.
 *
 * A regra nasce **do usuário** e é privada dele: o catálogo global é de fábrica
 * e não recebe cadastro por aqui. Ela também nasce com prioridade acima de
 * qualquer regra global, então a correção vale já na próxima importação sobre o
 * padrão de fábrica que a motivou.
 *
 * O padrão não é o `MEMO` inteiro: o texto do banco carrega nome e documento da
 * contraparte, que mudam a cada linha. O usuário recorta o trecho estável — e é
 * por isso que o campo vem preenchido mas editável.
 */
export function FormularioRegraImportacao({
  aberto,
  aoFechar,
  item,
}: FormularioRegraImportacaoProps) {
  const salvar = useSalvarRegraImportacao()

  const [padrao, setPadrao] = useState('')
  const [tipoCorrespondencia, setTipoCorrespondencia] = useState<TipoCorrespondencia>('Contem')
  const [classificacao, setClassificacao] = useState<ClassificacaoImportacao>('Despesa')
  const [categoriaId, setCategoriaId] = useState('')

  const ehTransferencia = classificacao === 'TransferenciaInterna'

  const { categorias } = useCategoriasPorTipo(
    ehTransferencia ? null : classificacao === 'Receita' ? 'Receita' : 'Despesa',
  )

  useEffect(() => {
    if (!aberto || !item) return

    // Sugere o começo do MEMO, que é onde mora o tipo de operação e o nome do
    // estabelecimento; o resto costuma ser dado da contraparte, que varia.
    setPadrao(item.memo.slice(0, 40).trim())
    setTipoCorrespondencia('Contem')
    setClassificacao(item.classificacao)
    setCategoriaId(item.categoriaId ?? '')
  }, [aberto, item])

  function enviar() {
    salvar.mutate(
      {
        padrao,
        tipoCorrespondencia,
        classificacao,
        categoriaId: ehTransferencia || !categoriaId ? null : categoriaId,
        ativa: true,
        descricao: null,
      },
      { onSuccess: aoFechar },
    )
  }

  return (
    <Modal
      aberto={aberto}
      aoFechar={aoFechar}
      titulo="Nova regra de importação"
      descricao="Vale só para você e passa a valer nas próximas importações."
      rodape={
        <>
          <Botao variante="secundario" onClick={aoFechar}>
            Cancelar
          </Botao>
          <Botao onClick={enviar} carregando={salvar.isPending} disabled={padrao.trim().length < 2}>
            Salvar regra
          </Botao>
        </>
      }
    >
      <div className="flex flex-col gap-4">
        {item && (
          <div className="rounded-lg bg-superficie-suave px-3 py-2 text-xs text-texto ring-1 ring-borda">
            <span className="font-medium text-texto">Descrição no extrato:</span> {item.memo}
          </div>
        )}

        <CampoTexto
          rotulo="Trecho a procurar"
          required
          value={padrao}
          onChange={(evento) => setPadrao(evento.target.value)}
          dica="Acentos e maiúsculas são ignorados na comparação."
        />

        <CampoSelecao
          rotulo="Como comparar"
          value={tipoCorrespondencia}
          onChange={(evento) =>
            setTipoCorrespondencia(evento.target.value as TipoCorrespondencia)
          }
          opcoes={paraOpcoes(ROTULO_TIPO_CORRESPONDENCIA)}
        />

        <CampoSelecao
          rotulo="Classificar como"
          value={classificacao}
          onChange={(evento) => {
            setClassificacao(evento.target.value as ClassificacaoImportacao)
            setCategoriaId('')
          }}
          opcoes={paraOpcoes(ROTULO_CLASSIFICACAO_IMPORTACAO)}
        />

        {/* Transferência não recebe categoria (D-011): categorizá-la a faria
            aparecer como gasto no relatório. */}
        {!ehTransferencia && (
          <CampoSelecao
            rotulo="Categoria sugerida"
            value={categoriaId}
            onChange={(evento) => setCategoriaId(evento.target.value)}
            placeholder="Sem categoria"
            opcoes={categorias.map((categoria) => ({
              valor: categoria.id,
              rotulo: categoria.nome,
            }))}
          />
        )}
      </div>
    </Modal>
  )
}
