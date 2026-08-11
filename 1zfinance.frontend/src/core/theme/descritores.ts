import type { NomeIcone } from '@/core/modules/tipos'
import type { PreferenciaTema } from './contexto'

interface DescritorTema {
  rotulo: string
  descricao: string
  icone: NomeIcone
}

/** Rótulo, texto de apoio e ícone de cada opção — usados no seletor e no botão do cabeçalho. */
export const DESCRITORES: Record<PreferenciaTema, DescritorTema> = {
  sistema: {
    rotulo: 'Sistema',
    descricao: 'Acompanha a preferência do seu computador',
    icone: 'monitor',
  },
  claro: { rotulo: 'Claro', descricao: 'Sempre claro', icone: 'sol' },
  escuro: { rotulo: 'Escuro', descricao: 'Sempre escuro', icone: 'lua' },
}
