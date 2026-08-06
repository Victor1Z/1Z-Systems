import { Outlet } from 'react-router-dom'
import { TelaCarregando } from '@/shared/components/TelaCarregando'
import { EstadoVazio } from '@/shared/components/EstadoVazio'
import { useModulosUsuario } from './usar-modulos-ativos'
import type { CodigoModulo } from './tipos'

interface GuardaModuloProps {
  codigo: CodigoModulo
  nome: string
}

/**
 * As rotas de todos os módulos do bundle existem no roteador, mas só respondem
 * se o usuário ativou aquele módulo (`CoreUsuarioModulo.Ativo`). Sem isso, uma
 * URL digitada à mão abriria um módulo desativado.
 */
export function GuardaModulo({ codigo, nome }: GuardaModuloProps) {
  const { data, isPending } = useModulosUsuario()

  if (isPending) {
    return <TelaCarregando mensagem={`Carregando ${nome}…`} />
  }

  const ativo = data?.some((modulo) => modulo.codigo === codigo && modulo.ativo) ?? false

  if (!ativo) {
    return (
      <EstadoVazio
        icone="alerta"
        titulo={`${nome} não está ativo`}
        descricao="Ative este módulo em Configurações para usar suas telas."
        acao={{ rotulo: 'Ir para Configurações', para: '/configuracoes' }}
      />
    )
  }

  return <Outlet />
}
