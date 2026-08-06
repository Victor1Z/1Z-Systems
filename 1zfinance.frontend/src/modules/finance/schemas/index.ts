import { z } from 'zod'
import { dataIso, textoObrigatorio, valorMonetario } from '@/shared/validation/comum'

/**
 * Validação de formulário do 1Z Finance.
 *
 * Cobre o que dá para verificar sem consultar o banco: campo obrigatório,
 * formato, coerência entre campos do próprio formulário. Saldo, duplicidade de
 * ocorrência e transição de status são do backend.
 */

export const esquemaConta = z.object({
  nome: textoObrigatorio('Nome da conta', 100),
  tipoConta: z.enum([
    'ContaCorrente',
    'Poupanca',
    'DinheiroFisico',
    'CarteiraDigital',
    'Investimentos',
    'ContaConjunta',
    'Outros',
  ]),
  instituicao: z.string().trim().max(100).optional().or(z.literal('')),
  saldoInicial: z.string().trim().min(1, 'Informe o saldo inicial (pode ser 0,00).'),
  dataSaldoInicial: dataIso,
  considerarNoPatrimonio: z.boolean(),
  ativa: z.boolean(),
})

export type FormularioConta = z.infer<typeof esquemaConta>

export const esquemaCategoria = z.object({
  nome: textoObrigatorio('Nome da categoria', 60),
  tipoCategoria: z.enum(['Receita', 'Despesa']),
  categoriaPaiId: z.string().optional().or(z.literal('')),
  cor: z.string().regex(/^#[0-9a-fA-F]{6}$/, 'Escolha uma cor válida.'),
  ativa: z.boolean(),
})

export type FormularioCategoria = z.infer<typeof esquemaCategoria>

/**
 * Lançamento — a tela mais complexa do MVP: o formulário muda de forma conforme
 * as respostas de recorrente/parcelado ([[06 - Telas e API]] §Novo lançamento).
 */
export const esquemaTransacao = z
  .object({
    tipoTransacao: z.enum(['Receita', 'Despesa']),
    descricao: textoObrigatorio('Descrição', 200),
    valorPrevisto: valorMonetario(),
    contaId: z.string().min(1, 'Selecione a conta.'),
    categoriaId: z.string().optional().or(z.literal('')),
    dataCompetencia: dataIso,
    dataVencimento: dataIso,
    formaPagamento: z
      .enum(['Dinheiro', 'Debito', 'Credito', 'Pix', 'Boleto', 'TransferenciaBancaria', 'Outros'])
      .optional()
      .or(z.literal('')),
    essencial: z.boolean(),
    fixo: z.boolean(),
    entraNoOrcamento: z.boolean(),
    observacao: z.string().trim().max(500).optional().or(z.literal('')),
    tags: z.string().optional().or(z.literal('')),
  })
  .refine(
    (dados) => dados.dataCompetencia <= dados.dataVencimento,
    {
      path: ['dataCompetencia'],
      // Competência é o período a que o lançamento pertence; vencimento é quando
      // se paga. Competência depois do vencimento quase sempre é erro de digitação.
      message: 'A competência não pode ser posterior ao vencimento.',
    },
  )

export type FormularioTransacao = z.infer<typeof esquemaTransacao>

export const esquemaLiquidacao = z.object({
  dataLiquidacao: dataIso,
  // Sempre o valor total — D-004 eliminou pagamento parcial.
  valorEfetivo: valorMonetario('Valor efetivo'),
  formaPagamento: z
    .enum(['Dinheiro', 'Debito', 'Credito', 'Pix', 'Boleto', 'TransferenciaBancaria', 'Outros'])
    .optional()
    .or(z.literal('')),
})

export type FormularioLiquidacao = z.infer<typeof esquemaLiquidacao>

export const esquemaTransferencia = z
  .object({
    contaOrigemId: z.string().min(1, 'Selecione a conta de origem.'),
    contaDestinoId: z.string().min(1, 'Selecione a conta de destino.'),
    valor: valorMonetario(),
    dataCompetencia: dataIso,
    dataVencimento: dataIso,
    descricao: textoObrigatorio('Descrição', 200),
    observacao: z.string().trim().max(500).optional().or(z.literal('')),
  })
  .refine((dados) => dados.contaOrigemId !== dados.contaDestinoId, {
    path: ['contaDestinoId'],
    message: 'A conta de destino deve ser diferente da origem.',
  })

export type FormularioTransferencia = z.infer<typeof esquemaTransferencia>

export const esquemaRecorrencia = z
  .object({
    tipoTransacao: z.enum(['Receita', 'Despesa']),
    descricao: textoObrigatorio('Descrição', 200),
    valorPadrao: valorMonetario('Valor padrão'),
    valorVariavel: z.boolean(),
    contaId: z.string().min(1, 'Selecione a conta.'),
    categoriaId: z.string().optional().or(z.literal('')),
    formaPagamento: z
      .enum(['Dinheiro', 'Debito', 'Credito', 'Pix', 'Boleto', 'TransferenciaBancaria', 'Outros'])
      .optional()
      .or(z.literal('')),
    unidadeFrequencia: z.enum(['Dia', 'Semana', 'Mes', 'Ano']),
    // Mantido como texto: `<input type="number">` entrega string, e converter no
    // schema faria o tipo de entrada divergir do tipo do formulário.
    intervaloFrequencia: z
      .string()
      .trim()
      .refine((valor) => {
        const numero = Number(valor)
        return Number.isInteger(numero) && numero >= 1 && numero <= 365
      }, 'Informe um intervalo inteiro entre 1 e 365.'),
    dataInicio: dataIso,
    tipoEncerramento: z.enum(['SemTermino', 'AteData', 'PorQuantidade']),
    dataFim: z.string().optional().or(z.literal('')),
    quantidadeOcorrencias: z.string().optional().or(z.literal('')),
    regraDiaInexistente: z.enum([
      'UltimoDiaDoMes',
      'PrimeiroDiaSeguinte',
      'Ignorar',
      'Manual',
    ]),
    regraFimDeSemana: z.enum(['Manter', 'Antecipar', 'Adiar']),
    considerarFeriados: z.boolean(),
  })
  // O encerramento escolhido determina qual campo passa a ser obrigatório.
  .refine(
    (dados) => dados.tipoEncerramento !== 'AteData' || Boolean(dados.dataFim),
    { path: ['dataFim'], message: 'Informe a data de término.' },
  )
  .refine(
    (dados) =>
      dados.tipoEncerramento !== 'PorQuantidade' ||
      (Boolean(dados.quantidadeOcorrencias) && Number(dados.quantidadeOcorrencias) > 0),
    {
      path: ['quantidadeOcorrencias'],
      message: 'Informe quantas ocorrências devem ser geradas.',
    },
  )
  .refine(
    (dados) =>
      dados.tipoEncerramento !== 'AteData' ||
      !dados.dataFim ||
      dados.dataFim >= dados.dataInicio,
    { path: ['dataFim'], message: 'O término deve ser posterior ao início.' },
  )

export type FormularioRecorrencia = z.infer<typeof esquemaRecorrencia>
