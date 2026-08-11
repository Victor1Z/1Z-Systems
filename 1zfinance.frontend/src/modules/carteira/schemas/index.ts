import { z } from 'zod'
import { TIPOS_DE_ATIVO } from '../utils/rotulos'

/**
 * Validação de **forma** dos formulários. A validação de **regra** (venda maior
 * que a posição, ativo já cadastrado com outra classe) é do backend, que é quem
 * tem o histórico — repeti-la aqui daria uma segunda fonte de verdade fadada a
 * divergir.
 *
 * Números ficam como string até o envio, pela mesma razão de D-014: o valor
 * digitado não passa por `number` no caminho.
 */

const tipoAtivo = z.enum(TIPOS_DE_ATIVO as [string, ...string[]])

const decimalPositivo = (mensagem: string) =>
  z
    .string()
    .trim()
    .min(1, mensagem)
    .refine((valor) => Number(valor.replace(',', '.')) > 0, mensagem)

const decimalNaoNegativo = z
  .string()
  .trim()
  .refine(
    (valor) => valor === '' || Number(valor.replace(',', '.')) >= 0,
    'Não pode ser negativo.',
  )

export const esquemaCarteira = z.object({
  nome: z.string().trim().min(1, 'Informe o nome da carteira.').max(120),
  descricao: z.string().trim().max(500).optional(),
  ativa: z.boolean(),
})

export type FormularioCarteiraValores = z.infer<typeof esquemaCarteira>

export const esquemaNegocio = z.object({
  codigo: z
    .string()
    .trim()
    .min(1, 'Informe o código do ativo.')
    .max(20, 'O código deve ter até 20 caracteres.'),
  tipoAtivo,
  tipo: z.enum(['Compra', 'Venda']),
  data: z.string().min(1, 'Informe a data da transação.'),
  quantidade: decimalPositivo('Informe uma quantidade maior que zero.'),
  precoUnitario: decimalPositivo('Informe um preço maior que zero.'),
  outrosCustos: decimalNaoNegativo,
  observacao: z.string().trim().max(500).optional(),
})

export type FormularioNegocioValores = z.infer<typeof esquemaNegocio>

export const esquemaProvento = z.object({
  codigo: z.string().trim().min(1, 'Informe o código do ativo.').max(20),
  tipoAtivo,
  data: z.string().min(1, 'Informe a data do crédito.'),
  valor: decimalPositivo('Informe um valor maior que zero.'),
  observacao: z.string().trim().max(500).optional(),
})

export type FormularioProventoValores = z.infer<typeof esquemaProvento>
