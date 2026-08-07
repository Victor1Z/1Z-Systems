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
import { useContas } from '../hooks/usar-contas'
import { useCategoriasPorTipo } from '../hooks/usar-categorias'
import { useSalvarRecorrencia } from '../hooks/usar-recorrencias'
import { esquemaRecorrencia, type FormularioRecorrencia as ValoresFormulario } from '../schemas'
import {
  ROTULO_FORMA_PAGAMENTO,
  ROTULO_REGRA_DIA_INEXISTENTE,
  ROTULO_REGRA_FIM_DE_SEMANA,
  ROTULO_TIPO_ENCERRAMENTO,
  ROTULO_UNIDADE_FREQUENCIA,
  paraOpcoes,
} from '../utils/rotulos'
import type { EscopoRecorrencia, Recorrencia } from '../types'

interface FormularioRecorrenciaProps {
  aberto: boolean
  aoFechar: () => void
  recorrencia?: Recorrencia | null
}

const VALORES_PADRAO: ValoresFormulario = {
  tipoTransacao: 'Despesa',
  descricao: '',
  valorPadrao: '',
  valorVariavel: false,
  contaId: '',
  categoriaId: '',
  formaPagamento: '',
  unidadeFrequencia: 'Mes',
  intervaloFrequencia: '1',
  dataInicio: hojeIso(),
  tipoEncerramento: 'SemTermino',
  dataFim: '',
  quantidadeOcorrencias: '',
  // Padrão de D-013: dia 31 em mês de 30 cai no último dia do mês.
  regraDiaInexistente: 'UltimoDiaDoMes',
  regraFimDeSemana: 'Manter',
  // Feriados nacionais entram no MVP (D-007).
  considerarFeriados: false,
}

/**
 * Configuração de série recorrente — o componente mais crítico do módulo
 * ([[02 - Motor de Recorrência]], risco R-06).
 *
 * Este formulário só define **a regra**. Quem materializa as ocorrências é o
 * backend, pela geração híbrida: a regra é armazenada e um job idempotente gera
 * a janela de 12 meses (D-003). Nenhuma data futura é calculada aqui.
 */
export function FormularioRecorrencia({
  aberto,
  aoFechar,
  recorrencia,
}: FormularioRecorrenciaProps) {
  const { data: contas } = useContas()
  const salvar = useSalvarRecorrencia(recorrencia?.id)

  const {
    register,
    control,
    handleSubmit,
    reset,
    setError,
    watch,
    formState: { errors, isSubmitting },
  } = useForm<ValoresFormulario>({
    resolver: zodResolver(esquemaRecorrencia),
    defaultValues: VALORES_PADRAO,
  })

  const tipo = watch('tipoTransacao')
  const encerramento = watch('tipoEncerramento')
  const unidade = watch('unidadeFrequencia')
  const { categorias } = useCategoriasPorTipo(tipo)

  useEffect(() => {
    if (!aberto) return
    reset(
      recorrencia
        ? {
            tipoTransacao: recorrencia.tipoTransacao,
            descricao: recorrencia.descricao,
            valorPadrao: Number(recorrencia.valorPadrao).toLocaleString('pt-BR', {
              minimumFractionDigits: 2,
              maximumFractionDigits: 2,
            }),
            valorVariavel: recorrencia.valorVariavel,
            contaId: recorrencia.contaId,
            categoriaId: recorrencia.categoriaId ?? '',
            formaPagamento: recorrencia.formaPagamento ?? '',
            unidadeFrequencia: recorrencia.unidadeFrequencia,
            intervaloFrequencia: String(recorrencia.intervaloFrequencia),
            dataInicio: recorrencia.dataInicio,
            tipoEncerramento: recorrencia.tipoEncerramento,
            dataFim: recorrencia.dataFim ?? '',
            quantidadeOcorrencias: recorrencia.quantidadeOcorrencias
              ? String(recorrencia.quantidadeOcorrencias)
              : '',
            regraDiaInexistente: recorrencia.regraDiaInexistente,
            regraFimDeSemana: recorrencia.regraFimDeSemana,
            considerarFeriados: recorrencia.considerarFeriados,
          }
        : VALORES_PADRAO,
    )
  }, [aberto, recorrencia, reset])

  async function aoEnviar(valores: ValoresFormulario) {
    try {
      await salvar.mutateAsync({
        entrada: {
          tipoTransacao: valores.tipoTransacao,
          descricao: valores.descricao,
          valorPadrao: paraDecimalDaApi(valores.valorPadrao),
          valorVariavel: valores.valorVariavel,
          contaId: valores.contaId,
          categoriaId: valores.categoriaId || null,
          formaPagamento: valores.formaPagamento || null,
          unidadeFrequencia: valores.unidadeFrequencia,
          intervaloFrequencia: Number(valores.intervaloFrequencia),
          dataInicio: valores.dataInicio,
          tipoEncerramento: valores.tipoEncerramento,
          dataFim: valores.tipoEncerramento === 'AteData' ? valores.dataFim || null : null,
          quantidadeOcorrencias:
            valores.tipoEncerramento === 'PorQuantidade'
              ? Number(valores.quantidadeOcorrencias)
              : null,
          regraDiaInexistente: valores.regraDiaInexistente,
          regraFimDeSemana: valores.regraFimDeSemana,
          considerarFeriados: valores.considerarFeriados,
        },
        // Série nova não tem ocorrências anteriores; editar uma existente por
        // padrão preserva o passado e altera daqui para frente.
        escopo: (recorrencia ? 'estaEProximas' : 'todaSerie') satisfies EscopoRecorrencia,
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
      largura="larga"
      titulo={recorrencia ? 'Editar recorrência' : 'Nova recorrência'}
      descricao="A regra é salva uma vez; as ocorrências são geradas automaticamente."
      rodape={
        <>
          <Botao variante="secundario" onClick={aoFechar}>
            Cancelar
          </Botao>
          <Botao type="submit" form="formulario-recorrencia" carregando={isSubmitting}>
            Salvar
          </Botao>
        </>
      }
    >
      <form
        id="formulario-recorrencia"
        onSubmit={handleSubmit(aoEnviar)}
        className="grid gap-4 sm:grid-cols-2"
        noValidate
      >
        <CampoSelecao
          rotulo="Tipo"
          required
          opcoes={[
            { valor: 'Despesa', rotulo: 'Despesa' },
            { valor: 'Receita', rotulo: 'Receita' },
          ]}
          {...register('tipoTransacao')}
        />

        <CampoDinheiro
          control={control}
          nome="valorPadrao"
          rotulo="Valor padrão"
          erro={errors.valorPadrao?.message}
        />

        <CampoTexto
          rotulo="Descrição"
          required
          placeholder="Ex.: Aluguel"
          className="sm:col-span-2"
          erro={errors.descricao?.message}
          {...register('descricao')}
        />

        <CampoSelecao
          rotulo="Conta"
          required
          placeholder="Selecione…"
          erro={errors.contaId?.message}
          opcoes={(contas ?? [])
            .filter((conta) => conta.ativa)
            .map((conta) => ({ valor: conta.id, rotulo: conta.nome }))}
          {...register('contaId')}
        />

        <CampoSelecao
          rotulo="Categoria"
          placeholder="Sem categoria"
          opcoes={categorias.map((categoria) => ({
            valor: categoria.id,
            rotulo: categoria.nome,
          }))}
          {...register('categoriaId')}
        />

        <CampoSelecao
          rotulo="Forma de pagamento"
          placeholder="Não informada"
          opcoes={paraOpcoes(ROTULO_FORMA_PAGAMENTO)}
          {...register('formaPagamento')}
        />

        <CampoInterruptor
          rotulo="Valor variável"
          descricao="Ex.: conta de luz — o valor muda a cada mês."
          {...register('valorVariavel')}
        />

        <hr className="border-borda-suave sm:col-span-2" />

        <CampoTexto
          rotulo="Repetir a cada"
          type="number"
          min={1}
          max={365}
          required
          dica={`Em ${ROTULO_UNIDADE_FREQUENCIA[unidade]}.`}
          erro={errors.intervaloFrequencia?.message}
          {...register('intervaloFrequencia')}
        />

        <CampoSelecao
          rotulo="Unidade"
          required
          opcoes={paraOpcoes(ROTULO_UNIDADE_FREQUENCIA)}
          {...register('unidadeFrequencia')}
        />

        <CampoTexto
          rotulo="Início"
          type="date"
          required
          erro={errors.dataInicio?.message}
          {...register('dataInicio')}
        />

        <CampoSelecao
          rotulo="Encerramento"
          required
          opcoes={paraOpcoes(ROTULO_TIPO_ENCERRAMENTO)}
          {...register('tipoEncerramento')}
        />

        {/* Só um dos dois campos abaixo faz sentido por vez. */}
        {encerramento === 'AteData' && (
          <CampoTexto
            rotulo="Término"
            type="date"
            required
            erro={errors.dataFim?.message}
            {...register('dataFim')}
          />
        )}

        {encerramento === 'PorQuantidade' && (
          <CampoTexto
            rotulo="Quantidade de ocorrências"
            type="number"
            min={1}
            required
            erro={errors.quantidadeOcorrencias?.message}
            {...register('quantidadeOcorrencias')}
          />
        )}

        <hr className="border-borda-suave sm:col-span-2" />

        <CampoSelecao
          rotulo="Quando o dia não existir no mês"
          dica="Ex.: dia 31 em um mês de 30 dias."
          opcoes={paraOpcoes(ROTULO_REGRA_DIA_INEXISTENTE)}
          {...register('regraDiaInexistente')}
        />

        <CampoSelecao
          rotulo="Quando cair em fim de semana"
          opcoes={paraOpcoes(ROTULO_REGRA_FIM_DE_SEMANA)}
          {...register('regraFimDeSemana')}
        />

        <CampoInterruptor
          rotulo="Considerar feriados nacionais"
          descricao="Aplica a regra de fim de semana também em feriados."
          className="sm:col-span-2"
          {...register('considerarFeriados')}
        />
      </form>
    </Modal>
  )
}
