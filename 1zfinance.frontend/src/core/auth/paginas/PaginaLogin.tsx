import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { ErroApi, aplicarErrosNoFormulario, normalizarErro } from '@/core/api/erros'
import { useAutenticacao } from '@/core/auth/usar-auth'
import { esquemaLogin, type FormularioLogin } from '@/core/auth/esquemas'
import { Botao } from '@/shared/components/Botao'
import { CampoTexto } from '@/shared/components/Campo'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'

export function PaginaLogin() {
  useTituloPagina('Entrar')
  const { entrar } = useAutenticacao()
  const navegar = useNavigate()
  const localizacao = useLocation()
  const [erroGeral, setErroGeral] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<FormularioLogin>({
    resolver: zodResolver(esquemaLogin),
    defaultValues: { email: '', senha: '' },
  })

  async function aoEnviar(dados: FormularioLogin) {
    setErroGeral(null)
    try {
      await entrar(dados)
      const destino = (localizacao.state as { de?: string } | null)?.de ?? '/inicio'
      navegar(destino, { replace: true })
    } catch (erro) {
      const falha: ErroApi = normalizarErro(erro)
      if (!aplicarErrosNoFormulario(falha, setError)) {
        // 401 aqui é credencial inválida; a mensagem é genérica de propósito,
        // para não revelar se o e-mail existe na base.
        setErroGeral(
          falha.ehNaoAutenticado ? 'E-mail ou senha inválidos.' : falha.message,
        )
      }
    }
  }

  return (
    <>
      <h1 className="text-2xl font-semibold text-slate-900">Entrar</h1>
      <p className="mt-1 mb-6 text-sm text-slate-500">Acesse sua conta do 1Z Systems.</p>

      <form onSubmit={handleSubmit(aoEnviar)} className="flex flex-col gap-4" noValidate>
        <CampoTexto
          rotulo="E-mail"
          type="email"
          autoComplete="email"
          placeholder="voce@exemplo.com"
          required
          erro={errors.email?.message}
          {...register('email')}
        />

        <CampoTexto
          rotulo="Senha"
          type="password"
          autoComplete="current-password"
          placeholder="••••••••"
          required
          erro={errors.senha?.message}
          {...register('senha')}
        />

        {erroGeral && (
          <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">
            {erroGeral}
          </p>
        )}

        <Botao type="submit" tamanho="grande" carregando={isSubmitting} className="mt-1">
          Entrar
        </Botao>
      </form>

      <div className="mt-6 flex flex-col gap-2 text-sm">
        <Link to="/recuperar-senha" className="text-marca-700 hover:underline">
          Esqueci minha senha
        </Link>
        <p className="text-slate-500">
          Ainda não tem conta?{' '}
          <Link to="/cadastro" className="font-medium text-marca-700 hover:underline">
            Criar conta
          </Link>
        </p>
      </div>
    </>
  )
}
