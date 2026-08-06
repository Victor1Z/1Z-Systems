import { z } from 'zod'
import { email, senha, textoObrigatorio } from '@/shared/validation/comum'

export const esquemaLogin = z.object({
  email,
  senha: z.string().min(1, 'Informe sua senha.'),
})

export type FormularioLogin = z.infer<typeof esquemaLogin>

export const esquemaCadastro = z
  .object({
    nome: textoObrigatorio('Nome', 120),
    email,
    senha,
    confirmacaoSenha: z.string(),
  })
  .refine((dados) => dados.senha === dados.confirmacaoSenha, {
    path: ['confirmacaoSenha'],
    message: 'As senhas não conferem.',
  })

export type FormularioCadastro = z.infer<typeof esquemaCadastro>

export const esquemaRecuperacao = z.object({ email })

export type FormularioRecuperacao = z.infer<typeof esquemaRecuperacao>
