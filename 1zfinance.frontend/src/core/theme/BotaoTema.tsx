import { Icone } from '@/shared/components/Icone'
import { PREFERENCIAS } from './contexto'
import { DESCRITORES } from './descritores'
import { useTema } from './usar-tema'

/**
 * Atalho do cabeçalho. Cicla pelas três opções em vez de alternar entre duas:
 * um interruptor claro/escuro tiraria do usuário a única forma de voltar a
 * seguir o sistema sem abrir Configurações.
 */
export function BotaoTema() {
  const { preferencia, alternar } = useTema()

  const atual = DESCRITORES[preferencia]
  const proxima = PREFERENCIAS[(PREFERENCIAS.indexOf(preferencia) + 1) % PREFERENCIAS.length]

  return (
    <button
      type="button"
      onClick={alternar}
      title={`Tema: ${atual.rotulo}`}
      aria-label={`Tema: ${atual.rotulo}. Trocar para ${DESCRITORES[proxima].rotulo}.`}
      className="rounded-lg p-2 text-texto-suave hover:bg-superficie-forte"
    >
      <Icone nome={atual.icone} />
    </button>
  )
}
