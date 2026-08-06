import { useEffect } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { aplicarErrosNoFormulario, normalizarErro } from '@/core/api/erros'
import { Botao } from '@/shared/components/Botao'
import { CampoInterruptor, CampoSelecao, CampoTexto } from '@/shared/components/Campo'
import { Modal } from '@/shared/components/Modal'
import { hojeIso } from '@/shared/formatting/datas'
import { paraDecimalDaApi } from '@/shared/formatting/dinheiro'
import { CampoDinheiro } from './CampoDinheiro'
import { useSalvarConta } from '../hooks/usar-contas'
import { esquemaConta, type FormularioConta as ValoresFormulario } from '../schemas'
import { ROTULO_TIPO_CONTA, paraOpcoes } from '../utils/rotulos'
import type { Conta } from '../types'

interface FormularioContaProps {
  aberto: boolean
  aoFechar: () => void
  conta?: Conta | null
}

const VALORES_PADRAO: ValoresFormulario = {
  nome: '',
  tipoConta: 'ContaCorrente',
  instituicao: '',
  saldoInicial: '0,00',
  dataSaldoInicial: hojeIso(),
  considerarNoPatrimonio: true,
  ativa: true,
}

export function FormularioConta({ aberto, aoFechar, conta }: FormularioContaProps) {
  const salvar = useSalvarConta(conta?.id)

  const {
    register,
    control,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<ValoresFormulario>({
    resolver: zodResolver(esquemaConta),
    defaultValues: VALORES_PADRAO,
  })

  useEffect(() => {
    if (!aberto) return
    reset(
      conta
        ? {
            nome: conta.nome,
            tipoConta: conta.tipoConta,
            instituicao: conta.instituicao ?? '',
            saldoInicial: Number(conta.saldoInicial).toLocaleString('pt-BR', {
              minimumFractionDigits: 2,
              maximumFractionDigits: 2,
            }),
            dataSaldoInicial: conta.dataSaldoInicial,
            considerarNoPatrimonio: conta.considerarNoPatrimonio,
            ativa: conta.ativa,
          }
        : VALORES_PADRAO,
    )
  }, [aberto, conta, reset])

  async function aoEnviar(valores: ValoresFormulario) {
    try {
      await salvar.mutateAsync({
        nome: valores.nome,
        tipoConta: valores.tipoConta,
        instituicao: valores.instituicao || null,
        saldoInicial: paraDecimalDaApi(valores.saldoInicial),
        dataSaldoInicial: valores.dataSaldoInicial,
        considerarNoPatrimonio: valores.considerarNoPatrimonio,
        ativa: valores.ativa,
      })
      aoFechar()
    } catch (erro) {
      aplicarErrosNoFormulario(normalizarErro(erro), setError)
    }
  }

  return (
    <Modal
      aberto={aberto}
      aoFechar={aoFechar}
      titulo={conta ? 'Editar conta' : 'Nova conta'}
      rodape={
        <>
          <Botao variante="secundario" onClick={aoFechar}>
            Cancelar
          </Botao>
          <Botao type="submit" form="formulario-conta" carregando={isSubmitting}>
            Salvar
          </Botao>
        </>
      }
    >
      <form
        id="formulario-conta"
        onSubmit={handleSubmit(aoEnviar)}
        className="flex flex-col gap-4"
        noValidate
      >
        <CampoTexto
          rotulo="Nome"
          required
          placeholder="Ex.: Conta corrente Nubank"
          erro={errors.nome?.message}
          {...register('nome')}
        />

        <CampoSelecao
          rotulo="Tipo"
          required
          opcoes={paraOpcoes(ROTULO_TIPO_CONTA)}
          erro={errors.tipoConta?.message}
          {...register('tipoConta')}
        />

        <CampoTexto
          rotulo="Instituição"
          placeholder="Ex.: Nubank"
          {...register('instituicao')}
        />

        <CampoDinheiro
          control={control}
          nome="saldoInicial"
          rotulo="Saldo inicial"
          dica="Marco a partir do qual o saldo é calculado."
          erro={errors.saldoInicial?.message}
        />

        {/*
          O saldo atual nunca é digitado: ele é sempre calculado a partir do
          saldo inicial e da data de referência (D-018).
        */}
        <CampoTexto
          rotulo="Data de referência do saldo"
          type="date"
          required
          erro={errors.dataSaldoInicial?.message}
          {...register('dataSaldoInicial')}
        />

        <CampoInterruptor
          rotulo="Considerar no patrimônio"
          descricao="Entra na soma do patrimônio total."
          {...register('considerarNoPatrimonio')}
        />

        <CampoInterruptor
          rotulo="Conta ativa"
          descricao="Contas inativas não aparecem em novos lançamentos."
          {...register('ativa')}
        />
      </form>
    </Modal>
  )
}
