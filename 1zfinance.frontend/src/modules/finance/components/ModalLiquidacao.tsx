import { useEffect } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Botao } from '@/shared/components/Botao'
import { CampoSelecao, CampoTexto } from '@/shared/components/Campo'
import { Modal } from '@/shared/components/Modal'
import { hojeIso } from '@/shared/formatting/datas'
import { paraDecimalDaApi } from '@/shared/formatting/dinheiro'
import { CampoDinheiro } from './CampoDinheiro'
import { useLiquidarTransacao } from '../hooks/usar-transacoes'
import { esquemaLiquidacao, type FormularioLiquidacao } from '../schemas'
import { ROTULO_FORMA_PAGAMENTO, paraOpcoes, rotuloLiquidacao } from '../utils/rotulos'
import type { Transacao } from '../types'

interface ModalLiquidacaoProps {
  transacao: Transacao | null
  aoFechar: () => void
}

/**
 * Liquidar não é editar um campo de status: define `DataLiquidacao`,
 * `ValorEfetivo` e afeta o saldo — por isso endpoint de ação próprio.
 *
 * O valor efetivo pode divergir do previsto (conta de luz veio diferente), mas
 * é sempre **total**: D-004 eliminou pagamento parcial do produto.
 */
export function ModalLiquidacao({ transacao, aoFechar }: ModalLiquidacaoProps) {
  const liquidar = useLiquidarTransacao()

  const {
    register,
    control,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<FormularioLiquidacao>({
    resolver: zodResolver(esquemaLiquidacao),
    defaultValues: { dataLiquidacao: hojeIso(), valorEfetivo: '', formaPagamento: '' },
  })

  useEffect(() => {
    if (!transacao) return
    reset({
      dataLiquidacao: hojeIso(),
      valorEfetivo: Number(transacao.valorPrevisto).toLocaleString('pt-BR', {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
      }),
      formaPagamento: transacao.formaPagamento ?? '',
    })
  }, [transacao, reset])

  async function aoEnviar(valores: FormularioLiquidacao) {
    if (!transacao) return
    await liquidar.mutateAsync({
      id: transacao.id,
      entrada: {
        dataLiquidacao: valores.dataLiquidacao,
        valorEfetivo: paraDecimalDaApi(valores.valorEfetivo),
        formaPagamento: valores.formaPagamento || null,
      },
    })
    aoFechar()
  }

  return (
    <Modal
      aberto={Boolean(transacao)}
      aoFechar={aoFechar}
      titulo={transacao ? rotuloLiquidacao(transacao.tipoTransacao) : 'Liquidar'}
      descricao={transacao?.descricao}
      rodape={
        <>
          <Botao variante="secundario" onClick={aoFechar}>
            Cancelar
          </Botao>
          <Botao type="submit" form="formulario-liquidacao" carregando={isSubmitting}>
            Confirmar
          </Botao>
        </>
      }
    >
      <form
        id="formulario-liquidacao"
        onSubmit={handleSubmit(aoEnviar)}
        className="flex flex-col gap-4"
        noValidate
      >
        <CampoDinheiro
          control={control}
          nome="valorEfetivo"
          rotulo="Valor efetivo"
          dica="Valor realmente pago ou recebido, sempre integral."
          erro={errors.valorEfetivo?.message}
          autoFocus
        />

        <CampoTexto
          rotulo="Data de liquidação"
          type="date"
          required
          erro={errors.dataLiquidacao?.message}
          {...register('dataLiquidacao')}
        />

        <CampoSelecao
          rotulo="Forma de pagamento"
          placeholder="Não informada"
          opcoes={paraOpcoes(ROTULO_FORMA_PAGAMENTO)}
          {...register('formaPagamento')}
        />
      </form>
    </Modal>
  )
}
