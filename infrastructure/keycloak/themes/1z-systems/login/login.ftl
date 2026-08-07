<#import "template.ftl" as layout>
<#import "passkeys.ftl" as passkeys>

<#--
    Tela de entrar. Reescrita a partir de `PaginaLogin.tsx`: mesmo título, mesmo subtítulo, mesma
    ordem de campos (e-mail e senha), mesmo par de links no rodapé.

    O que muda em relação ao formulário React é só quem processa: aqui o POST vai para
    `url.loginAction` e é o Keycloak que valida a credencial, aplica a política de bloqueio por
    tentativa e pede o segundo fator quando o usuário tiver TOTP configurado.
-->
<@layout.registrationLayout displayMessage=!messagesPerField.existsError('username','password') displayInfo=realm.password && realm.registrationAllowed && !registrationDisabled??; section>
    <#if section = "header">
        ${msg("loginAccountTitle")}

    <#elseif section = "form">
        <p class="zeta-subtitulo">${msg("zetaLoginSubtitle")}</p>

        <div id="kc-form">
            <div id="kc-form-wrapper">
                <#if realm.password>
                    <form id="kc-form-login" class="zeta-formulario" onsubmit="login.disabled = true; return true;"
                          action="${url.loginAction}" method="post" novalidate>

                        <#if !usernameHidden??>
                            <div class="zeta-campo">
                                <label for="username" class="zeta-rotulo">
                                    <#if !realm.loginWithEmailAllowed>${msg("username")}<#elseif !realm.registrationEmailAsUsername>${msg("usernameOrEmail")}<#else>${msg("email")}</#if>
                                    <span class="zeta-obrigatorio">*</span>
                                </label>

                                <input tabindex="2" id="username" class="zeta-entrada" name="username"
                                       value="${(login.username!'')}" type="text" placeholder="voce@exemplo.com"
                                       autofocus autocomplete="${(enableWebAuthnConditionalUI?has_content)?then('username webauthn', 'username')}"
                                       aria-invalid="<#if messagesPerField.existsError('username','password')>true</#if>"
                                       dir="ltr" />

                                <#if messagesPerField.existsError('username','password')>
                                    <span id="input-error" class="zeta-erro-campo" aria-live="polite">
                                        ${kcSanitize(messagesPerField.getFirstError('username','password'))?no_esc}
                                    </span>
                                </#if>
                            </div>
                        </#if>

                        <div class="zeta-campo">
                            <label for="password" class="zeta-rotulo">
                                ${msg("password")}<span class="zeta-obrigatorio">*</span>
                            </label>

                            <div class="zeta-entrada-grupo" dir="ltr">
                                <input tabindex="3" id="password" class="zeta-entrada" name="password" type="password"
                                       placeholder="••••••••" autocomplete="current-password"
                                       aria-invalid="<#if messagesPerField.existsError('username','password')>true</#if>" />

                                <#-- O toggle é o `passwordVisibility.js` do tema base; só a aparência é nossa. -->
                                <button class="zeta-revelar" type="button" aria-label="${msg('showPassword')}"
                                        aria-controls="password" data-password-toggle tabindex="4"
                                        data-icon-show="zeta-revelar__mostrar" data-icon-hide="zeta-revelar__esconder"
                                        data-label-show="${msg('showPassword')}" data-label-hide="${msg('hidePassword')}">
                                    <i class="zeta-revelar__mostrar" aria-hidden="true"></i>
                                </button>
                            </div>

                            <#if usernameHidden?? && messagesPerField.existsError('username','password')>
                                <span id="input-error" class="zeta-erro-campo" aria-live="polite">
                                    ${kcSanitize(messagesPerField.getFirstError('username','password'))?no_esc}
                                </span>
                            </#if>
                        </div>

                        <#if realm.rememberMe && !usernameHidden??>
                            <div id="kc-form-options" class="zeta-lembrar">
                                <label class="zeta-checkbox__rotulo" for="rememberMe">
                                    <input tabindex="5" id="rememberMe" name="rememberMe" type="checkbox"
                                           class="zeta-checkbox" <#if login.rememberMe??>checked</#if> />
                                    ${msg("rememberMe")}
                                </label>
                            </div>
                        </#if>

                        <div id="kc-form-buttons" class="zeta-botoes">
                            <input type="hidden" id="id-hidden-input" name="credentialId"
                                   <#if auth.selectedCredential?has_content>value="${auth.selectedCredential}"</#if> />
                            <input tabindex="7" class="zeta-botao zeta-botao--primario zeta-botao--grande zeta-botao--bloco"
                                   name="login" id="kc-login" type="submit" value="${msg("doLogIn")}" />
                        </div>
                    </form>
                </#if>
            </div>
        </div>

        <div class="zeta-links">
            <#if realm.resetPasswordAllowed>
                <a tabindex="6" class="zeta-link" href="${url.loginResetCredentialsUrl}">${msg("doForgotPassword")}</a>
            </#if>
        </div>

        <@passkeys.conditionalUIData />
        <script type="module" src="${url.resourcesPath}/js/passwordVisibility.js"></script>

    <#elseif section = "info">
        <#if realm.password && realm.registrationAllowed && !registrationDisabled??>
            <div id="kc-registration-container">
                <div id="kc-registration" class="zeta-links__texto">
                    ${msg("noAccount")}
                    <a tabindex="8" class="zeta-link zeta-link--forte" href="${url.registrationUrl}">${msg("doRegister")}</a>
                </div>
            </div>
        </#if>

    <#elseif section = "socialProviders">
        <#--
            Login social ficou fora desta entrega (decisão registrada na análise). O bloco continua
            aqui porque, no dia em que um provedor for habilitado no realm, a tela já o exibe sem
            precisar mexer no tema.
        -->
        <#if realm.password && social?? && social.providers?has_content>
            <div id="kc-social-providers" class="zeta-social__secao">
                <div class="zeta-separador"><span>${msg("identity-provider-login-label")}</span></div>

                <ul class="zeta-social">
                    <#list social.providers as p>
                        <li>
                            <a data-once-link id="social-${p.alias}" class="zeta-botao zeta-botao--neutro zeta-botao--bloco"
                               type="button" href="${p.loginUrl}">
                                <span class="zeta-social__nome">${p.displayName!}</span>
                            </a>
                        </li>
                    </#list>
                </ul>
            </div>
        </#if>
    </#if>
</@layout.registrationLayout>
