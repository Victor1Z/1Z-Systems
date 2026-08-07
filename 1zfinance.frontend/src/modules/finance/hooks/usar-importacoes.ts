import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { chaves } from '@/core/api/query-client'
import { ErroApi } from '@/core/api/erros'
import { useNotificacoes } from '@/core/notifications/usar-notificacoes'
import { importacoesApi, regrasImportacaoApi } from '../api'
import type { EntradaConfirmacaoImportacao, EntradaRegraImportacao } from '../types'

export function useImportacoes() {
  return useQuery({
    queryKey: chaves.finance.importacoes(),
    queryFn: importacoesApi.listar,
  })
}

export function useImportacao(id: string | null) {
  return useQuery({
    queryKey: chaves.finance.importacao(id ?? ''),
    queryFn: () => importacoesApi.obter(id as string),
    enabled: Boolean(id),
  })
}

/**
 * Passos 1 a 4 do fluxo: envia o arquivo e recebe a prévia.
 *
 * Só o histórico é invalidado — a prévia não grava lançamento, então saldo,
 * dashboard e listagem de transações continuam válidos e refazê-los seria
 * trabalho à toa numa tela que já está esperando um upload terminar.
 */
export function useGerarPreviaImportacao() {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: ({ contaId, arquivo }: { contaId: string; arquivo: File }) =>
      importacoesApi.gerarPrevia(contaId, arquivo),
    onSuccess: (previa) => {
      queryClient.invalidateQueries({ queryKey: chaves.finance.importacoes() })
      queryClient.setQueryData(chaves.finance.importacao(previa.importacao.id), previa)
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível ler o extrato',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

/**
 * Passo 5: grava o lote. Invalida a raiz do módulo — aqui nascem transações, e
 * com elas mudam saldo, patrimônio, dashboard e a listagem inteira.
 */
export function useConfirmarImportacao(id: string) {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (entrada: EntradaConfirmacaoImportacao) => importacoesApi.confirmar(id, entrada),
    onSuccess: (resultado) => {
      queryClient.invalidateQueries({ queryKey: chaves.finance.raiz })

      const extras = resultado.transacoesCriadas - resultado.itensImportados

      notificar({
        tipo: 'sucesso',
        titulo: `${resultado.itensImportados} lançamento(s) importado(s).`,
        // A contrapartida de uma transferência é lançamento que o usuário não viu na prévia:
        // sem esta linha, o número da notificação não bateria com o da listagem.
        detalhe:
          extras > 0
            ? `Inclui ${extras} contrapartida(s) de transferência na outra conta.`
            : undefined,
      })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível concluir a importação',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useDescartarImportacao() {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (id: string) => importacoesApi.descartar(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: chaves.finance.importacoes() })
      notificar({ tipo: 'sucesso', titulo: 'Importação descartada.' })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível descartar a importação',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useRegrasImportacao() {
  return useQuery({
    queryKey: chaves.finance.regrasImportacao(),
    queryFn: regrasImportacaoApi.listar,
    // O catálogo global raramente muda e o usuário cria regra de vez em quando:
    // um minuto de cache poupa uma requisição por abertura da tela de prévia.
    staleTime: 60_000,
  })
}

export function useSalvarRegraImportacao(id?: string) {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (entrada: EntradaRegraImportacao) =>
      id ? regrasImportacaoApi.atualizar(id, entrada) : regrasImportacaoApi.criar(entrada),
    onSuccess: (regra) => {
      queryClient.invalidateQueries({ queryKey: chaves.finance.regrasImportacao() })
      notificar({ tipo: 'sucesso', titulo: `Regra "${regra.padrao}" salva.` })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível salvar a regra',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}

export function useExcluirRegraImportacao() {
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  return useMutation({
    mutationFn: (id: string) => regrasImportacaoApi.excluir(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: chaves.finance.regrasImportacao() })
      notificar({ tipo: 'sucesso', titulo: 'Regra excluída.' })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível excluir a regra',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })
}
