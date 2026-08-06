import { useEffect } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { aplicarErrosNoFormulario, normalizarErro } from '@/core/api/erros'
import { Botao } from '@/shared/components/Botao'
import { CampoArea, CampoInterruptor, CampoSelecao, CampoTexto } from '@/shared/components/Campo'
import { Modal } from '@/shared/components/Modal'
import { hojeIso } from '@/shared/formatting/datas'
import { paraDecimalDaApi } from '@/shared/formatting/dinheiro'
import { CampoDinheiro } from './CampoDinheiro'
import { useContas } from '../hooks/usar-contas'
import { useCategoriasPorTipo } from '../hooks/usar-categorias'
import { useSalvarTransacao } from '../hooks/usar-transacoes'
import { esquemaTransacao, type FormularioTransacao as ValoresFormulario } from '../schemas'
import { ROTULO_FORMA_PAGAMENTO, paraOpcoes } from '../utils/rotulos'
import type { Transacao } from '../types'

interface FormularioTransacaoProps {
  aberto: boolean
  aoFechar: () => void
  /** Presente = edição; ausente = novo lançamento. */
  transacao?: Transacao | null
}

const VALORES_PADRAO: ValoresFormulario = {
  tipoTransacao: 'Despesa',
  descricao: '',
  valorPrevisto: '',
  contaId: '',
  categoriaId: '',
  dataCompetencia: hojeIso(),
  dataVencimento: hojeIso(),
  formaPagamento: '',
  essencial: false,
  fixo: false,
  entraNoOrcamento: true,
  observacao: '',
  tags: '',
}

/**
 * Novo lançamento — a tela mais complexa do MVP.
 *
 * Escopo desta versão: lançamento **único**. Recorrência tem tela própria
 * (a série é outra entidade, D-010) e parcelamento entra na sequência 7 do
 * roadmap. Cartão não aparece porque está fora do MVP (D-016) — por isso
 * `contaId` é sempre obrigatório aqui, satisfazendo a exclusividade
 * `ContaId`/`CartaoId` do banco.
 */
export function FormularioTransacao({ aberto, aoFechar, transacao }: FormularioTransacaoProps) {
  const { data: contas } = useContas()
  const salvar = useSalvarTransacao(transacao?.id)

  const {
    register,
    control,
    handleSubmit,
    reset,
    setError,
    watch,
    formState: { errors, isSubmitting },
  } = useForm<ValoresFormulario>({
    resolver: zodResolver(esquemaTransacao),
    defaultValues: VALORES_PADRAO,
  })

  // O tipo escolhido decide quais categorias podem aparecer: categoria de
  // receita não pode ser usada em despesa.
  const tipoSelecionado = watch('tipoTransacao')
  const { categorias } = useCategoriasPorTipo(tipoSelecionado)

  useEffect(() => {
    if (!aberto) return

    reset(
      transacao
        ? {
            tipoTransacao: transacao.tipoTransacao === 'Receita' ? 'Receita' : 'Despesa',
            descricao: transacao.descricao,
            valorPrevisto: formatarParaCampo(transacao.valorPrevisto),
            contaId: transacao.contaId ?? '',
            categoriaId: transacao.categoriaId ?? '',
            dataCompetencia: transacao.dataCompetencia,
            dataVencimento: transacao.dataVencimento,
            formaPagamento: transacao.formaPagamento ?? '',
            essencial: transacao.essencial,
            fixo: transacao.fixo,
            entraNoOrcamento: transacao.entraNoOrcamento,
            observacao: transacao.observacao ?? '',
            tags: transacao.tags.join(', '),
          }
        : VALORES_PADRAO,
    )
  }, [aberto, transacao, reset])

  async function aoEnviar(valores: ValoresFormulario) {
    try {
      await salvar.mutateAsync({
        tipoTransacao: valores.tipoTransacao,
        descricao: valores.descricao,
        valorPrevisto: paraDecimalDaApi(valores.valorPrevisto),
        contaId: valores.contaId,
        cartaoId: null,
        categoriaId: valores.categoriaId || null,
        dataCompetencia: valores.dataCompetencia,
        dataVencimento: valores.dataVencimento,
        formaPagamento: valores.formaPagamento || null,
        essencial: valores.essencial,
        fixo: valores.fixo,
        entraNoOrcamento: valores.entraNoOrcamento,
        observacao: valores.observacao || null,
        tags: (valores.tags ?? '')
          .split(',')
          .map((tag) => tag.trim())
          .filter(Boolean),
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
      titulo={transacao ? 'Editar lançamento' : 'Novo lançamento'}
      descricao="Receita ou despesa única. Recorrências têm tela própria."
      rodape={
        <>
          <Botao variante="secundario" onClick={aoFechar}>
            Cancelar
          </Botao>
          <Botao type="submit" form="formulario-transacao" carregando={isSubmitting}>
            Salvar
          </Botao>
        </>
      }
    >
      <form
        id="formulario-transacao"
        onSubmit={handleSubmit(aoEnviar)}
        className="grid gap-4 sm:grid-cols-2"
        noValidate
      >
        <CampoSelecao
          rotulo="Tipo"
          required
          erro={errors.tipoTransacao?.message}
          opcoes={[
            { valor: 'Despesa', rotulo: 'Despesa' },
            { valor: 'Receita', rotulo: 'Receita' },
          ]}
          {...register('tipoTransacao')}
        />

        <CampoDinheiro
          control={control}
          nome="valorPrevisto"
          rotulo="Valor previsto"
          erro={errors.valorPrevisto?.message}
        />

        <CampoTexto
          rotulo="Descrição"
          required
          placeholder="Ex.: Aluguel de agosto"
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
          erro={errors.categoriaId?.message}
          opcoes={categorias.map((categoria) => ({
            valor: categoria.id,
            rotulo: categoria.nome,
          }))}
          {...register('categoriaId')}
        />

        <CampoTexto
          rotulo="Data de competência"
          type="date"
          required
          dica="Período a que o lançamento pertence."
          erro={errors.dataCompetencia?.message}
          {...register('dataCompetencia')}
        />

        <CampoTexto
          rotulo="Data de vencimento"
          type="date"
          required
          dica="Quando deve ser pago ou recebido."
          erro={errors.dataVencimento?.message}
          {...register('dataVencimento')}
        />

        <CampoSelecao
          rotulo="Forma de pagamento"
          placeholder="Não informada"
          opcoes={paraOpcoes(ROTULO_FORMA_PAGAMENTO)}
          {...register('formaPagamento')}
        />

        <CampoTexto
          rotulo="Tags"
          placeholder="casa, fixo, urgente"
          dica="Separadas por vírgula."
          {...register('tags')}
        />

        {/* As três perguntas que mudam o comportamento do lançamento. */}
        <fieldset className="grid gap-2 sm:col-span-2 sm:grid-cols-3">
          <CampoInterruptor
            rotulo="Despesa essencial"
            descricao="Não dá para cortar do orçamento."
            {...register('essencial')}
          />
          <CampoInterruptor
            rotulo="Valor fixo"
            descricao="Não varia de mês para mês."
            {...register('fixo')}
          />
          <CampoInterruptor
            rotulo="Entra no orçamento"
            descricao="Conta no limite da categoria."
            {...register('entraNoOrcamento')}
          />
        </fieldset>

        <CampoArea
          rotulo="Observação"
          className="sm:col-span-2"
          placeholder="Anotações sobre este lançamento"
          {...register('observacao')}
        />
      </form>
    </Modal>
  )
}

/** `"1500.00"` (API) → `"1.500,00"` (campo mascarado). */
function formatarParaCampo(decimal: string): string {
  const numero = Number(decimal)
  return Number.isFinite(numero)
    ? numero.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
    : ''
}
