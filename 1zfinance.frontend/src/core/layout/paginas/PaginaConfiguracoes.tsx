import { useMutation, useQueryClient } from '@tanstack/react-query'
import { CabecalhoPagina } from '@/core/layout/CabecalhoPagina'
import { chaves } from '@/core/api/query-client'
import { modulosApi, type ModuloUsuario } from '@/core/modules/modulos-api'
import { useModulosUsuario } from '@/core/modules/usar-modulos-ativos'
import { listarModulosRegistrados } from '@/core/modules/registro'
import { useAutenticacao } from '@/core/auth/usar-auth'
import { keycloak } from '@/core/auth/keycloak'
import { useNotificacoes } from '@/core/notifications/usar-notificacoes'
import { SeletorTema } from '@/core/theme/SeletorTema'
import { Cartao, CabecalhoCartao, CorpoCartao } from '@/shared/components/Cartao'
import { Etiqueta } from '@/shared/components/Etiqueta'
import { Icone } from '@/shared/components/Icone'
import { Esqueleto } from '@/shared/components/TelaCarregando'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'
import type { CodigoModulo } from '@/core/modules/tipos'
import { ErroApi } from '@/core/api/erros'

export function PaginaConfiguracoes() {
  useTituloPagina('Configurações')
  const { usuario } = useAutenticacao()
  const { data: modulos, isPending } = useModulosUsuario()
  const queryClient = useQueryClient()
  const { notificar } = useNotificacoes()

  const alternarModulo = useMutation({
    mutationFn: ({ codigo, ativo }: { codigo: CodigoModulo; ativo: boolean }) =>
      modulosApi.alternar(codigo, ativo),
    onSuccess: (modulo) => {
      queryClient.invalidateQueries({ queryKey: chaves.core.modulos })
      notificar({
        tipo: 'sucesso',
        titulo: modulo.ativo ? `${modulo.nome} ativado` : `${modulo.nome} desativado`,
      })
    },
    onError: (erro) => {
      notificar({
        tipo: 'erro',
        titulo: 'Não foi possível alterar o módulo',
        detalhe: erro instanceof ErroApi ? erro.message : undefined,
      })
    },
  })

  // Só oferece módulos que existem no bundle — um código do backend sem
  // implementação no frontend não deve aparecer como ativável.
  const codigosImplementados = new Set(listarModulosRegistrados().map((modulo) => modulo.codigo))
  const disponiveis = (modulos ?? []).filter((modulo) => codigosImplementados.has(modulo.codigo))

  return (
    <>
      <CabecalhoPagina
        titulo="Configurações"
        descricao="Aparência, dados da conta e módulos ativos da plataforma."
      />

      <div className="flex flex-col gap-4">
        <Cartao>
          <CabecalhoCartao
            titulo="Conta"
            descricao="Seus dados de acesso ficam no provedor de identidade do 1Z Systems."
          />
          <CorpoCartao className="flex flex-col gap-4">
            <div className="grid gap-4 sm:grid-cols-2">
              <Informacao rotulo="Nome" valor={usuario?.nome} />
              <Informacao rotulo="E-mail" valor={usuario?.email} />
              <Informacao rotulo="Fuso horário" valor={usuario?.fusoHorario} />
              <Informacao rotulo="Idioma" valor={usuario?.idioma} />
            </div>

            {/*
              É por aqui que se troca a senha, se liga a verificação em duas etapas (TOTP) e se
              encerram sessões de outros dispositivos. Nada disso é tela desta aplicação: são
              telas do Keycloak, e reimplementá-las seria refazer justamente o que a troca de
              provedor de identidade veio evitar.
            */}
            <a
              href={keycloak.createAccountUrl()}
              target="_blank"
              rel="noreferrer"
              className="inline-flex w-fit items-center gap-1.5 text-sm font-medium text-marca-texto hover:underline"
            >
              Gerenciar senha e verificação em duas etapas
              <Icone nome="seta-direita" tamanho={14} />
            </a>
          </CorpoCartao>
        </Cartao>

        <Cartao>
          <CabecalhoCartao
            titulo="Aparência"
            descricao="Vale só neste navegador — a escolha não viaja com a sua conta."
          />
          <CorpoCartao>
            <SeletorTema />
          </CorpoCartao>
        </Cartao>

        <Cartao>
          <CabecalhoCartao
            titulo="Módulos"
            descricao="Ative apenas o que você usa. O menu se ajusta sozinho."
          />
          <CorpoCartao className="flex flex-col gap-2">
            {isPending ? (
              <>
                <Esqueleto className="h-16 w-full" />
                <Esqueleto className="h-16 w-full" />
              </>
            ) : (
              disponiveis.map((modulo) => (
                <LinhaModulo
                  key={modulo.codigo}
                  modulo={modulo}
                  salvando={
                    alternarModulo.isPending && alternarModulo.variables?.codigo === modulo.codigo
                  }
                  aoAlternar={(ativo) => alternarModulo.mutate({ codigo: modulo.codigo, ativo })}
                />
              ))
            )}
          </CorpoCartao>
        </Cartao>
      </div>
    </>
  )
}

function Informacao({ rotulo, valor }: { rotulo: string; valor?: string }) {
  return (
    <div>
      <dt className="text-xs text-texto-suave">{rotulo}</dt>
      <dd className="mt-0.5 text-sm font-medium text-texto-forte">{valor ?? '—'}</dd>
    </div>
  )
}

interface LinhaModuloProps {
  modulo: ModuloUsuario
  salvando: boolean
  aoAlternar: (ativo: boolean) => void
}

function LinhaModulo({ modulo, salvando, aoAlternar }: LinhaModuloProps) {
  return (
    <div className="flex items-center justify-between gap-4 rounded-lg border border-borda p-4">
      <div className="min-w-0">
        <div className="flex items-center gap-2">
          <p className="text-sm font-medium text-texto-forte">{modulo.nome}</p>
          <Etiqueta tom="neutro">v{modulo.versao}</Etiqueta>
        </div>
        <p className="mt-0.5 text-xs text-texto-suave">{modulo.descricao}</p>
      </div>

      <label className="flex shrink-0 cursor-pointer items-center gap-2">
        <span className="text-xs text-texto-suave">{modulo.ativo ? 'Ativo' : 'Inativo'}</span>
        <input
          type="checkbox"
          checked={modulo.ativo}
          disabled={salvando}
          onChange={(evento) => aoAlternar(evento.target.checked)}
          className="size-4 rounded border-borda-forte text-marca-texto focus:ring-marca-600 disabled:opacity-50"
        />
      </label>
    </div>
  )
}
