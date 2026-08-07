<#import "template.ftl" as layout>

<#--
    Recuperação de senha. Substitui `PaginaRecuperarSenha.tsx`.

    Mantém a propriedade que o endpoint caseiro já tinha (`SolicitarRecuperacaoDeSenha`): a
    resposta é a mesma exista ou não o e-mail, para a tela não virar verificador de cadastro. Aqui
    isso é comportamento do Keycloak, não código nosso — e o envio de e-mail, que faltava no
    backend, passa a existir de fato assim que o SMTP do realm for configurado.
-->
<@layout.registrationLayout displayInfo=true displayMessage=!messagesPerField.existsError('username'); section>
    <#if section = "header">
        ${msg("emailForgotTitle")}

    <#elseif section = "form">
        <p class="zeta-subtitulo">${msg("zetaResetSubtitle")}</p>

        <form id="kc-reset-password-form" class="zeta-formulario" action="${url.loginAction}" method="post" novalidate>
            <div class="zeta-campo">
                <label for="username" class="zeta-rotulo">
                    <#if !realm.loginWithEmailAllowed>${msg("username")}<#elseif !realm.registrationEmailAsUsername>${msg("usernameOrEmail")}<#else>${msg("email")}</#if>
                    <span class="zeta-obrigatorio">*</span>
                </label>

                <input type="text" id="username" name="username" class="zeta-entrada" autofocus
                       placeholder="voce@exemplo.com" value="${(auth.attemptedUsername!'')}"
                       aria-invalid="<#if messagesPerField.existsError('username')>true</#if>" dir="ltr" />

                <#if messagesPerField.existsError('username')>
                    <span id="input-error-username" class="zeta-erro-campo" aria-live="polite">
                        ${kcSanitize(messagesPerField.get('username'))?no_esc}
                    </span>
                </#if>
            </div>

            <div id="kc-form-buttons" class="zeta-botoes">
                <input class="zeta-botao zeta-botao--primario zeta-botao--grande zeta-botao--bloco"
                       type="submit" value="${msg("doSubmit")}" />
            </div>
        </form>

        <div class="zeta-links">
            <a class="zeta-link" href="${url.loginUrl}">${kcSanitize(msg("backToLogin"))?no_esc}</a>
        </div>

    <#elseif section = "info">
        <p class="zeta-links__texto">
            <#if realm.duplicateEmailsAllowed>
                ${msg("emailInstructionUsername")}
            <#else>
                ${msg("emailInstruction")}
            </#if>
        </p>
    </#if>
</@layout.registrationLayout>
