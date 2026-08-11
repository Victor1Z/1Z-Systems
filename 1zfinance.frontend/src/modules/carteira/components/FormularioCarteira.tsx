import { useEffect } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { aplicarErrosNoFormulario, normalizarErro } from '@/core/api/erros'
import { Botao } from '@/shared/components/Botao'
import { CampoInterruptor, CampoTexto } from '@/shared/components/Campo'
import { Modal } from '@/shared/components/Modal'
import { useSalvarCarteira } from '../hooks/usar-carteiras'
import { esquemaCarteira, type FormularioCarteiraValores } from '../schemas'
import type { Carteira } from '../types'

interface FormularioCarteiraProps {
  aberto: boolean
  aoFechar: () => void
  carteira?: Carteira | null
}

const VALORES_PADRAO: FormularioCarteiraValores = {
  nome: '',
  descricao: '',
  ativa: true,
}

export function FormularioCarteira({ aberto, aoFechar, carteira }: FormularioCarteiraProps) {
  const salvar = useSalvarCarteira(carteira?.id)

  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<FormularioCarteiraValores>({
    resolver: zodResolver(esquemaCarteira),
    defaultValues: VALORES_PADRAO,
  })

  useEffect(() => {
    if (!aberto) return

    reset(
      carteira
        ? { nome: carteira.nome, descricao: carteira.descricao ?? '', ativa: carteira.ativa }
        : VALORES_PADRAO,
    )
  }, [aberto, carteira, reset])

  async function enviar(valores: FormularioCarteiraValores) {
    try {
      await salvar.mutateAsync({
        nome: valores.nome,
        descricao: valores.descricao?.trim() ? valores.descricao.trim() : null,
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
      titulo={carteira ? 'Editar carteira' : 'Nova carteira'}
      descricao="Cada carteira tem seus próprios ativos e movimentações, isolados das demais."
      rodape={
        <>
          <Botao variante="secundario" onClick={aoFechar}>
            Cancelar
          </Botao>
          <Botao form="formulario-carteira" type="submit" carregando={isSubmitting}>
            Salvar
          </Botao>
        </>
      }
    >
      <form
        id="formulario-carteira"
        onSubmit={handleSubmit(enviar)}
        className="flex flex-col gap-4"
      >
        <CampoTexto
          rotulo="Nome"
          required
          placeholder="Carteira principal"
          erro={errors.nome?.message}
          {...register('nome')}
        />

        <CampoTexto
          rotulo="Descrição"
          placeholder="Longo prazo, dividendos, reserva…"
          erro={errors.descricao?.message}
          {...register('descricao')}
        />

        {/*
          Encerrar não apaga: uma carteira com movimentações é preservada pelo
          backend, porque apagá-la levaria junto todo o custo e a rentabilidade
          apurada. Ela apenas sai do seletor.
        */}
        <CampoInterruptor
          rotulo="Carteira ativa"
          descricao="Carteira encerrada sai do seletor e não recebe novos lançamentos, mas mantém todo o histórico."
          {...register('ativa')}
        />
      </form>
    </Modal>
  )
}
