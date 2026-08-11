import { useState } from 'react'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { Botao } from '@/shared/components/Botao'
import { Cartao, CabecalhoCartao } from '@/shared/components/Cartao'
import { EstadoVazio } from '@/shared/components/EstadoVazio'
import { Etiqueta } from '@/shared/components/Etiqueta'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { formatarData, formatarDataHora } from '@/shared/formatting/datas'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import { PreviaDeImportacao } from '../components/PreviaDeImportacao'
import { EnvioDeExtrato } from '../components/EnvioDeExtrato'
import { useImportacao, useImportacoes } from '../hooks/usar-importacoes'
import { ROTULO_STATUS_IMPORTACAO } from '../utils/rotulos'
import type { Importacao, PreviaImportacao, StatusImportacao } from '../types'

const TOM_DO_STATUS: Record<StatusImportacao, 'atencao' | 'positivo' | 'neutro'> = {
  Pendente: 'atencao',
  Confirmado: 'positivo',
  Descartado: 'neutro',
}

/**
 * Importação automática de extratos (OFX).
 *
 * A tela tem dois modos, e não duas rotas: enviar um arquivo e revisar um lote.
 * O lote pendente é estado do servidor, não da navegação — fechar a aba no meio
 * da revisão não perde o trabalho, e é por isso que o histórico abaixo permite
 * voltar a qualquer lote que ficou aguardando confirmação.
 */
export function PaginaImportacao() {
  useTituloPagina('Importar extrato')

  const { data: importacoes, isPending } = useImportacoes()
  const [importacaoAberta, setImportacaoAberta] = useState<string | null>(null)
  const [previaRecemGerada, setPreviaRecemGerada] = useState<PreviaImportacao | null>(null)

  const { data: previaCarregada } = useImportacao(importacaoAberta)

  const previa = importacaoAberta ? previaCarregada : previaRecemGerada

  function abrir(previaOuId: PreviaImportacao | string) {
    if (typeof previaOuId === 'string') {
      setPreviaRecemGerada(null)
      setImportacaoAberta(previaOuId)
      return
    }

    setImportacaoAberta(null)
    setPreviaRecemGerada(previaOuId)
  }

  function fechar() {
    setImportacaoAberta(null)
    setPreviaRecemGerada(null)
  }

  if (previa) {
    return (
      <>
        <CabecalhoPagina
          titulo="Conferir extrato"
          descricao="Revise as linhas antes de gravar. Nada foi lançado ainda."
          acoes={
            <Botao variante="secundario" onClick={fechar}>
              Voltar
            </Botao>
          }
        />
        <PreviaDeImportacao previa={previa} aoConcluir={fechar} />
      </>
    )
  }

  return (
    <>
      <CabecalhoPagina
        titulo="Importar extrato"
        descricao="Envie o arquivo OFX do seu banco e o sistema transforma as transações em lançamentos."
      />

      <div className="flex flex-col gap-6">
        <EnvioDeExtrato aoGerarPrevia={abrir} />

        <Cartao>
          <CabecalhoCartao
            titulo="Importações anteriores"
            descricao="Lotes ainda pendentes podem ser retomados de onde pararam."
          />

          {isPending ? (
            <div className="flex flex-col gap-2 p-5">
              {Array.from({ length: 3 }, (_, indice) => (
                <Esqueleto key={indice} className="h-12 w-full rounded-lg" />
              ))}
            </div>
          ) : (importacoes ?? []).length === 0 ? (
            <div className="p-5">
              <EstadoVazio
                icone="importar"
                titulo="Nenhum extrato importado ainda"
                descricao="Depois da primeira importação, o histórico aparece aqui."
              />
            </div>
          ) : (
            <ul className="divide-y divide-borda-suave">
              {(importacoes ?? []).map((importacao) => (
                <LinhaDoHistorico
                  key={importacao.id}
                  importacao={importacao}
                  aoAbrir={() => abrir(importacao.id)}
                />
              ))}
            </ul>
          )}
        </Cartao>
      </div>
    </>
  )
}

function LinhaDoHistorico({
  importacao,
  aoAbrir,
}: {
  importacao: Importacao
  aoAbrir: () => void
}) {
  return (
    <li className="flex flex-wrap items-center justify-between gap-3 px-5 py-3">
      <div className="min-w-0">
        <div className="flex items-center gap-2">
          <p className="truncate text-sm font-medium text-texto-forte">{importacao.nomeDoArquivo}</p>
          <Etiqueta tom={TOM_DO_STATUS[importacao.status]}>
            {ROTULO_STATUS_IMPORTACAO[importacao.status]}
          </Etiqueta>
        </div>
        <p className="mt-0.5 text-xs text-texto-suave">
          {[
            importacao.contaNome,
            `${formatarData(importacao.periodoInicio)} a ${formatarData(importacao.periodoFim)}`,
            importacao.status === 'Confirmado'
              ? `${importacao.quantidadeImportada} de ${importacao.quantidadeLida} lançadas`
              : `${importacao.quantidadeLida} transações lidas`,
            `enviado em ${formatarDataHora(importacao.dataCriacao)}`,
          ]
            .filter(Boolean)
            .join(' · ')}
        </p>
      </div>

      <Botao variante="discreto" tamanho="pequeno" onClick={aoAbrir}>
        {importacao.status === 'Pendente' ? 'Retomar' : 'Ver detalhes'}
      </Botao>
    </li>
  )
}
