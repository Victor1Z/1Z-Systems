import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { aplicarErrosNoFormulario, normalizarErro } from '@/core/api/erros'
import { Botao } from '@/shared/components/Botao'
import { CampoSelecao, CampoTexto } from '@/shared/components/Campo'
import { Modal } from '@/shared/components/Modal'
import { hojeIso } from '@/shared/formatting/datas'
import {
  useCotacao,
  useRegistrarNegocio,
  useRegistrarProvento,
} from '../hooks/usar-movimentacoes'
import {
  esquemaNegocio,
  esquemaProvento,
  type FormularioNegocioValores,
  type FormularioProventoValores,
} from '../schemas'
import { OPCOES_TIPO_ATIVO, temCotacao } from '../utils/rotulos'
import type { TipoAtivo } from '../types'

interface FormularioMovimentacaoProps {
  aberto: boolean
  aoFechar: () => void
  carteiraId?: string
}

type Aba = 'negocio' | 'provento'

/** `"1.234,56"` digitado → `"1234.56"` para a API. Sem passar por cálculo. */
function paraDecimal(entrada: string): string {
  const limpo = entrada.trim().replace(/\./g, '').replace(',', '.')
  return limpo === '' ? '0' : limpo
}

/**
 * Lançamento de movimentação.
 *
 * Duas abas em vez de dois botões separados no menu: compra, venda e provento
 * são a mesma tarefa mental ("registrar o que aconteceu com esse papel"), mas
 * têm campos diferentes o bastante para não caberem no mesmo formulário — um
 * provento não tem quantidade nem preço unitário.
 */
export function FormularioMovimentacao({
  aberto,
  aoFechar,
  carteiraId,
}: FormularioMovimentacaoProps) {
  const [aba, setAba] = useState<Aba>('negocio')

  return (
    <Modal
      aberto={aberto}
      aoFechar={aoFechar}
      titulo="Nova movimentação"
      descricao="O ativo é criado na carteira automaticamente na primeira movimentação."
      largura="larga"
      rodape={
        <>
          <Botao variante="secundario" onClick={aoFechar}>
            Cancelar
          </Botao>
          <Botao form={`formulario-${aba}`} type="submit">
            Registrar
          </Botao>
        </>
      }
    >
      <div
        role="tablist"
        aria-label="Tipo de lançamento"
        className="mb-4 flex gap-1 rounded-lg bg-superficie-forte p-1"
      >
        {(
          [
            ['negocio', 'Compra ou venda'],
            ['provento', 'Provento'],
          ] as const
        ).map(([valor, rotulo]) => (
          <button
            key={valor}
            type="button"
            role="tab"
            aria-selected={aba === valor}
            onClick={() => setAba(valor)}
            className={
              aba === valor
                ? 'flex-1 rounded-md bg-superficie px-3 py-1.5 text-sm font-medium text-texto-forte shadow-sm'
                : 'flex-1 rounded-md px-3 py-1.5 text-sm text-texto-suave hover:text-texto'
            }
          >
            {rotulo}
          </button>
        ))}
      </div>

      {aba === 'negocio' ? (
        <AbaNegocio aberto={aberto} aoFechar={aoFechar} carteiraId={carteiraId} />
      ) : (
        <AbaProvento aberto={aberto} aoFechar={aoFechar} carteiraId={carteiraId} />
      )}
    </Modal>
  )
}

function AbaNegocio({ aberto, aoFechar, carteiraId }: FormularioMovimentacaoProps) {
  const registrar = useRegistrarNegocio(carteiraId)

  const {
    register,
    handleSubmit,
    reset,
    setError,
    setValue,
    watch,
    formState: { errors, isSubmitting },
  } = useForm<FormularioNegocioValores>({
    resolver: zodResolver(esquemaNegocio),
    defaultValues: {
      codigo: '',
      tipoAtivo: 'Acao',
      tipo: 'Compra',
      data: hojeIso(),
      quantidade: '',
      precoUnitario: '',
      outrosCustos: '',
      observacao: '',
    },
  })

  const codigo = watch('codigo')
  const tipoAtivo = watch('tipoAtivo') as TipoAtivo
  const precoDigitado = watch('precoUnitario')

  const { data: cotacao, isFetching: buscandoCotacao } = useCotacao(codigo, tipoAtivo)

  /*
   * O preço vem da fonte externa e é **sugestão**, não imposição: para um
   * negócio já executado, o número correto é o da nota de corretagem, não a
   * cotação de agora. Por isso só preenche o campo enquanto ele está vazio —
   * o que o usuário digitou nunca é sobrescrito por uma resposta que chegou
   * depois.
   */
  useEffect(() => {
    if (!cotacao?.preco || precoDigitado.trim() !== '') return

    setValue('precoUnitario', Number(cotacao.preco).toFixed(2).replace('.', ','), {
      shouldValidate: false,
    })
  }, [cotacao?.preco, precoDigitado, setValue])

  useEffect(() => {
    if (!aberto) reset()
  }, [aberto, reset])

  async function enviar(valores: FormularioNegocioValores) {
    try {
      await registrar.mutateAsync({
        codigo: valores.codigo.trim().toUpperCase(),
        tipoAtivo: valores.tipoAtivo as TipoAtivo,
        tipo: valores.tipo,
        data: valores.data,
        quantidade: paraDecimal(valores.quantidade),
        precoUnitario: paraDecimal(valores.precoUnitario),
        outrosCustos: paraDecimal(valores.outrosCustos || '0'),
        observacao: valores.observacao?.trim() || null,
      })
      reset()
      aoFechar()
    } catch (erro) {
      aplicarErrosNoFormulario(normalizarErro(erro), setError)
    }
  }

  return (
    <form id="formulario-negocio" onSubmit={handleSubmit(enviar)} className="flex flex-col gap-4">
      <div className="grid gap-4 sm:grid-cols-2">
        <CampoSelecao
          rotulo="Operação"
          required
          opcoes={[
            { valor: 'Compra', rotulo: 'Compra' },
            { valor: 'Venda', rotulo: 'Venda' },
          ]}
          erro={errors.tipo?.message}
          {...register('tipo')}
        />

        <CampoSelecao
          rotulo="Tipo de ativo"
          required
          opcoes={OPCOES_TIPO_ATIVO}
          dica={
            temCotacao(tipoAtivo)
              ? undefined
              : 'Esta classe ainda não tem fonte de preço — informe o preço manualmente.'
          }
          erro={errors.tipoAtivo?.message}
          {...register('tipoAtivo')}
        />

        <CampoTexto
          rotulo="Código do ativo"
          required
          placeholder="PETR4"
          autoCapitalize="characters"
          erro={errors.codigo?.message}
          {...register('codigo')}
        />

        <CampoTexto
          rotulo="Data da transação"
          type="date"
          required
          erro={errors.data?.message}
          {...register('data')}
        />

        <CampoTexto
          rotulo="Quantidade"
          required
          inputMode="decimal"
          placeholder="100"
          dica="Aceita fração — cripto se compra em parte de unidade."
          erro={errors.quantidade?.message}
          {...register('quantidade')}
        />

        <CampoTexto
          rotulo="Preço unitário"
          required
          inputMode="decimal"
          placeholder="38,50"
          dica={
            buscandoCotacao
              ? 'Buscando cotação…'
              : cotacao?.preco
                ? 'Preço sugerido pela cotação — ajuste para o valor da nota de corretagem.'
                : 'Informe o preço do negócio.'
          }
          erro={errors.precoUnitario?.message}
          {...register('precoUnitario')}
        />

        <CampoTexto
          rotulo="Outros custos"
          inputMode="decimal"
          placeholder="15,00"
          dica="Corretagem, emolumentos e taxas. Entram no custo de aquisição."
          erro={errors.outrosCustos?.message}
          {...register('outrosCustos')}
        />

        <CampoTexto
          rotulo="Observação"
          placeholder="Opcional"
          erro={errors.observacao?.message}
          {...register('observacao')}
        />
      </div>

      {isSubmitting && <p className="text-xs text-texto-suave">Registrando…</p>}
    </form>
  )
}

function AbaProvento({ aberto, aoFechar, carteiraId }: FormularioMovimentacaoProps) {
  const registrar = useRegistrarProvento(carteiraId)

  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors },
  } = useForm<FormularioProventoValores>({
    resolver: zodResolver(esquemaProvento),
    defaultValues: {
      codigo: '',
      tipoAtivo: 'Fii',
      data: hojeIso(),
      valor: '',
      observacao: '',
    },
  })

  useEffect(() => {
    if (!aberto) reset()
  }, [aberto, reset])

  async function enviar(valores: FormularioProventoValores) {
    try {
      await registrar.mutateAsync({
        codigo: valores.codigo.trim().toUpperCase(),
        tipoAtivo: valores.tipoAtivo as TipoAtivo,
        data: valores.data,
        valor: paraDecimal(valores.valor),
        observacao: valores.observacao?.trim() || null,
      })
      reset()
      aoFechar()
    } catch (erro) {
      aplicarErrosNoFormulario(normalizarErro(erro), setError)
    }
  }

  return (
    <form id="formulario-provento" onSubmit={handleSubmit(enviar)} className="flex flex-col gap-4">
      <p className="rounded-lg bg-superficie-suave px-3 py-2 text-xs text-texto-suave">
        Dividendo ou JCP recebido. Não altera a quantidade nem o preço médio — entra na
        rentabilidade como retorno realizado.
      </p>

      <div className="grid gap-4 sm:grid-cols-2">
        <CampoSelecao
          rotulo="Tipo de ativo"
          required
          opcoes={OPCOES_TIPO_ATIVO}
          erro={errors.tipoAtivo?.message}
          {...register('tipoAtivo')}
        />

        <CampoTexto
          rotulo="Código do ativo"
          required
          placeholder="HGLG11"
          autoCapitalize="characters"
          erro={errors.codigo?.message}
          {...register('codigo')}
        />

        <CampoTexto
          rotulo="Data do crédito"
          type="date"
          required
          erro={errors.data?.message}
          {...register('data')}
        />

        <CampoTexto
          rotulo="Valor recebido"
          required
          inputMode="decimal"
          placeholder="120,00"
          erro={errors.valor?.message}
          {...register('valor')}
        />

        <CampoTexto
          rotulo="Observação"
          placeholder="Opcional"
          className="sm:col-span-2"
          erro={errors.observacao?.message}
          {...register('observacao')}
        />
      </div>
    </form>
  )
}
