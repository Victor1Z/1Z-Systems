import { z } from 'zod'

/**
 * Blocos de validação reaproveitados pelos módulos.
 *
 * Zod aqui é ergonomia de formulário, não autoridade: a validação que vale é a
 * do backend ([[02 - Stack Tecnológica]] §Frontend — "não substitui a validação
 * do backend"). Regra de negócio complexa não é duplicada aqui.
 */

export const textoObrigatorio = (rotulo: string, maximo = 200) =>
  z
    .string()
    .trim()
    .min(1, `${rotulo} é obrigatório.`)
    .max(maximo, `${rotulo} deve ter no máximo ${maximo} caracteres.`)

export const email = z
  .string()
  .trim()
  .min(1, 'E-mail é obrigatório.')
  .email('Informe um e-mail válido.')

export const senha = z
  .string()
  .min(8, 'A senha deve ter ao menos 8 caracteres.')
  .max(128, 'A senha deve ter no máximo 128 caracteres.')

export const identificador = z.string().uuid('Identificador inválido.')

/** Data pura `YYYY-MM-DD`, como vem de `<input type="date">`. */
export const dataIso = z
  .string()
  .regex(/^\d{4}-\d{2}-\d{2}$/, 'Informe uma data válida.')

/**
 * Valor monetário digitado (`1.234,56`) validado como texto e normalizado para
 * o decimal da API. Não vira `number` em momento algum — ver D-014.
 */
export const valorMonetario = (rotulo = 'Valor') =>
  z
    .string()
    .trim()
    .min(1, `${rotulo} é obrigatório.`)
    .refine((entrada) => {
      const numero = Number(entrada.replace(/\./g, '').replace(',', '.'))
      return Number.isFinite(numero) && numero > 0
    }, `${rotulo} deve ser maior que zero.`)

export const mesReferencia = z
  .string()
  .regex(/^\d{4}-(0[1-9]|1[0-2])$/, 'Informe o mês no formato AAAA-MM.')
