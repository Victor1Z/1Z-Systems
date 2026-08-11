import clsx from 'clsx'
import { Icone } from '@/shared/components/Icone'
import { PREFERENCIAS } from './contexto'
import { DESCRITORES } from './descritores'
import { useTema } from './usar-tema'

/**
 * Escolha explícita das três opções, lado a lado.
 *
 * `radiogroup` e não uma lista de botões: as três são excludentes e o leitor de
 * tela precisa anunciar qual está marcada — um `<button aria-pressed>` diria
 * apenas "ativado", sem dizer de quantos.
 */
export function SeletorTema() {
  const { preferencia, temaEfetivo, definirPreferencia } = useTema()

  return (
    <div className="flex flex-col gap-2">
      <div
        role="radiogroup"
        aria-label="Tema da interface"
        className="grid gap-2 sm:max-w-md sm:grid-cols-3"
      >
        {PREFERENCIAS.map((opcao) => {
          const { rotulo, icone } = DESCRITORES[opcao]
          const marcada = preferencia === opcao

          return (
            <button
              key={opcao}
              type="button"
              role="radio"
              aria-checked={marcada}
              onClick={() => definirPreferencia(opcao)}
              className={clsx(
                'flex items-center justify-center gap-2 rounded-lg border px-3 py-2.5 text-sm font-medium transition-colors',
                marcada
                  ? 'border-marca-600 bg-marca-realce text-marca-texto'
                  : 'border-borda text-texto-suave hover:bg-superficie-suave',
              )}
            >
              <Icone nome={icone} tamanho={16} />
              {rotulo}
            </button>
          )
        })}
      </div>

      <p className="text-xs text-texto-suave">
        {preferencia === 'sistema'
          ? `Seguindo o seu sistema, que agora está em modo ${DESCRITORES[temaEfetivo].rotulo.toLowerCase()}.`
          : DESCRITORES[preferencia].descricao + ', independente do sistema.'}
      </p>
    </div>
  )
}
