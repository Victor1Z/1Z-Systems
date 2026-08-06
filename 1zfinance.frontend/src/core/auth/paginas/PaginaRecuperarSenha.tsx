import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Link } from 'react-router-dom'
import { authApi } from '@/core/auth/auth-api'
import { esquemaRecuperacao, type FormularioRecuperacao } from '@/core/auth/esquemas'
import { Botao } from '@/shared/components/Botao'
import { CampoTexto } from '@/shared/components/Campo'
import { useTituloPagina } from '@/shared/hooks/usar-titulo-pagina'

export function PaginaRecuperarSenha() {
  useTituloPagina('Recuperar senha')
  const [enviado, setEnviado] = useState(false)

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<FormularioRecuperacao>({
    resolver: zodResolver(esquemaRecuperacao),
    defaultValues: { email: '' },
  })

  async function aoEnviar({ email }: FormularioRecuperacao) {
    // Resposta sempre igual, com ou sem erro: informar que o e-mail não existe
    // entregaria a lista de usuários cadastrados a quem tentasse adivinhar.
    try {
      await authApi.solicitarRecuperacaoSenha(email)
    } finally {
      setEnviado(true)
    }
  }

  if (enviado) {
    return (
      <>
        <h1 className="text-2xl font-semibold text-slate-900">Verifique seu e-mail</h1>
        <p className="mt-2 text-sm text-slate-500">
          Se houver uma conta com esse endereço, enviamos um link para redefinir a senha. O link
          expira em pouco tempo.
        </p>
        <Link
          to="/login"
          className="mt-6 inline-block text-sm font-medium text-marca-700 hover:underline"
        >
          Voltar para o login
        </Link>
      </>
    )
  }

  return (
    <>
      <h1 className="text-2xl font-semibold text-slate-900">Recuperar senha</h1>
      <p className="mt-1 mb-6 text-sm text-slate-500">
        Informe o e-mail da conta e enviaremos um link de redefinição.
      </p>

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

        <Botao type="submit" tamanho="grande" carregando={isSubmitting}>
          Enviar link
        </Botao>
      </form>

      <Link
        to="/login"
        className="mt-6 inline-block text-sm font-medium text-marca-700 hover:underline"
      >
        Voltar para o login
      </Link>
    </>
  )
}
