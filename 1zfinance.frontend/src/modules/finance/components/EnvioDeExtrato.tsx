import { useRef, useState } from 'react'
import { Botao } from '@/shared/components/Botao'
import { Cartao, CorpoCartao } from '@/shared/components/Cartao'
import { CampoSelecao } from '@/shared/components/Campo'
import { Icone } from '@/shared/components/Icone'
import { useContas } from '../hooks/usar-contas'
import { useGerarPreviaImportacao } from '../hooks/usar-importacoes'
import type { PreviaImportacao } from '../types'

interface EnvioDeExtratoProps {
  aoGerarPrevia: (previa: PreviaImportacao) => void
}

/** Extensões aceitas. Só OFX nesta entrega — ver `FormatoDeExtrato` no backend. */
const EXTENSOES = '.ofx,.OFX'

/**
 * Passo 1 do fluxo: escolher a conta e enviar o arquivo.
 *
 * A conta é escolhida **aqui**, e não deduzida do `ACCTID` do arquivo: deixar o
 * extrato criar conta sozinho produziria uma conta duplicada silenciosa a cada
 * banco novo (Campo 7 da análise).
 */
export function EnvioDeExtrato({ aoGerarPrevia }: EnvioDeExtratoProps) {
  const { data: contas, isPending: carregandoContas } = useContas()
  const gerarPrevia = useGerarPreviaImportacao()

  const [contaId, setContaId] = useState('')
  const [arquivo, setArquivo] = useState<File | null>(null)
  const [arrastando, setArrastando] = useState(false)
  const entradaArquivo = useRef<HTMLInputElement>(null)

  const contasAtivas = (contas ?? []).filter((conta) => conta.ativa)
  const podeEnviar = Boolean(contaId) && Boolean(arquivo) && !gerarPrevia.isPending

  function enviar() {
    if (!contaId || !arquivo) return

    gerarPrevia.mutate(
      { contaId, arquivo },
      {
        onSuccess: (previa) => {
          setArquivo(null)
          if (entradaArquivo.current) entradaArquivo.current.value = ''
          aoGerarPrevia(previa)
        },
      },
    )
  }

  function receberArquivo(lista: FileList | null) {
    const primeiro = lista?.[0]
    if (primeiro) setArquivo(primeiro)
  }

  return (
    <Cartao>
      <CorpoCartao className="flex flex-col gap-4">
        <CampoSelecao
          rotulo="Conta que receberá os lançamentos"
          required
          value={contaId}
          onChange={(evento) => setContaId(evento.target.value)}
          placeholder={carregandoContas ? 'Carregando…' : 'Escolha a conta'}
          opcoes={contasAtivas.map((conta) => ({ valor: conta.id, rotulo: conta.nome }))}
          dica="O extrato nunca cria conta sozinho — os lançamentos entram na conta escolhida aqui."
        />

        {/* O rótulo é o alvo de clique: o input de arquivo nativo não aceita
            estilo, e escondê-lo atrás de um label mantém o teclado funcionando. */}
        <label
          onDragOver={(evento) => {
            evento.preventDefault()
            setArrastando(true)
          }}
          onDragLeave={() => setArrastando(false)}
          onDrop={(evento) => {
            evento.preventDefault()
            setArrastando(false)
            receberArquivo(evento.dataTransfer.files)
          }}
          className={`flex cursor-pointer flex-col items-center gap-2 rounded-xl border-2 border-dashed px-6 py-10 text-center transition-colors ${
            arrastando
              ? 'border-marca-600 bg-marca-realce'
              : 'border-borda-forte bg-superficie-suave hover:border-borda-forte'
          }`}
        >
          <input
            ref={entradaArquivo}
            type="file"
            accept={EXTENSOES}
            className="sr-only"
            onChange={(evento) => receberArquivo(evento.target.files)}
          />
          <span className="flex size-11 items-center justify-center rounded-full bg-superficie text-texto-tenue ring-1 ring-borda">
            <Icone nome="importar" tamanho={22} />
          </span>
          {arquivo ? (
            <>
              <span className="text-sm font-medium text-texto-forte">{arquivo.name}</span>
              <span className="text-xs text-texto-suave">
                {(arquivo.size / 1024).toFixed(0)} KB · clique para trocar
              </span>
            </>
          ) : (
            <>
              <span className="text-sm font-medium text-texto-forte">
                Arraste o arquivo OFX ou clique para escolher
              </span>
              <span className="text-xs text-texto-suave">
                Exporte o extrato do aplicativo do seu banco no formato OFX
              </span>
            </>
          )}
        </label>

        <div className="flex justify-end">
          <Botao icone="importar" disabled={!podeEnviar} carregando={gerarPrevia.isPending} onClick={enviar}>
            Ler extrato
          </Botao>
        </div>
      </CorpoCartao>
    </Cartao>
  )
}
