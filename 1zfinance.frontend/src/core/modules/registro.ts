import type { CodigoModulo, DefinicaoModulo } from './tipos'
import { moduloCarteira } from '@/modules/carteira'
import { moduloFinance } from '@/modules/finance'

/**
 * Registro estático de todos os módulos que existem no bundle.
 * Estar aqui não significa estar visível: o que o usuário enxerga depende de
 * `CoreUsuarioModulo.Ativo`, resolvido em tempo de execução por
 * `usar-modulos-ativos.ts`.
 *
 * Para adicionar um módulo novo, basta acrescentar a definição nesta lista —
 * nenhum arquivo do núcleo precisa mudar (princípio arquitetural nº 7).
 */
const modulosRegistrados: DefinicaoModulo[] = [moduloFinance, moduloCarteira]

export function listarModulosRegistrados(): DefinicaoModulo[] {
  return modulosRegistrados
}

export function obterModulo(codigo: CodigoModulo): DefinicaoModulo | undefined {
  return modulosRegistrados.find((modulo) => modulo.codigo === codigo)
}

export function filtrarModulosAtivos(codigosAtivos: CodigoModulo[]): DefinicaoModulo[] {
  return modulosRegistrados.filter((modulo) => codigosAtivos.includes(modulo.codigo))
}
