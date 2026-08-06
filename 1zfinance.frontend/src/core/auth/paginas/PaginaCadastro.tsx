import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Link, useNavigate } from 'react-router-dom'
import { aplicarErrosNoFormulario, normalizarErro } from '@/core/api/erros'
import { useAutenticacao } from '@/core/auth/usar-auth'
import { esquemaCadastro, type FormularioCadastro } from '@/core/auth/esquemas'
import { Botao } from '@/shared/components/Botao'
import { CampoTexto } from '@/shared/components/Campo'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'

export function PaginaCadastro() {
  useTituloPagina('Criar conta')
  const { cadastrar } = useAutenticacao()
  const navegar = useNavigate()
  const [erroGeral, setErroGeral] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<FormularioCadastro>({
    resolver: zodResolver(esquemaCadastro),
    defaultValues: { nome: '', email: '', senha: '', confirmacaoSenha: '' },
  })

  async function aoEnviar({ confirmacaoSenha: _confirmacao, ...dados }: FormularioCadastro) {
    setErroGeral(null)
    try {
      await cadastrar(dados)
      navegar('/inicio', { replace: true })
    } catch (erro) {
      const falha = normalizarErro(erro)
      if (!aplicarErrosNoFormulario(falha, setError)) {
        setErroGeral(falha.message)
      }
    }
  }

  return (
    <>
      <h1 className="text-2xl font-semibold text-slate-900">Criar conta</h1>
      <p className="mt-1 mb-6 text-sm text-slate-500">
        Comece pelo 1Z Finance e ative os outros módulos quando quiser.
      </p>

      <form onSubmit={handleSubmit(aoEnviar)} className="flex flex-col gap-4" noValidate>
        <CampoTexto
          rotulo="Nome"
          autoComplete="name"
          placeholder="Seu nome"
          required
          erro={errors.nome?.message}
          {...register('nome')}
        />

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
          autoComplete="new-password"
          required
          dica="Ao menos 8 caracteres."
          erro={errors.senha?.message}
          {...register('senha')}
        />

        <CampoTexto
          rotulo="Confirmar senha"
          type="password"
          autoComplete="new-password"
          required
          erro={errors.confirmacaoSenha?.message}
          {...register('confirmacaoSenha')}
        />

        {erroGeral && (
          <p role="alert" className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">
            {erroGeral}
          </p>
        )}

        <Botao type="submit" tamanho="grande" carregando={isSubmitting} className="mt-1">
          Criar conta
        </Botao>
      </form>

      <p className="mt-6 text-sm text-slate-500">
        Já tem conta?{' '}
        <Link to="/login" className="font-medium text-marca-700 hover:underline">
          Entrar
        </Link>
      </p>
    </>
  )
}
