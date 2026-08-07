<#import "template.ftl" as layout>
<#import "user-profile-commons.ftl" as userProfileCommons>
<#import "register-commons.ftl" as registerCommons>

<#--
    Tela de criar conta. Substitui `PaginaCadastro.tsx`.

    Os campos não são escritos à mão de propósito: quem decide quais existem, quais são
    obrigatórios e como são validados é o **User Profile** do realm, e `userProfileFormFields`
    é o macro que o materializa. Fixar `nome`/`e-mail` no template faria a tela divergir da
    configuração do realm no primeiro campo adicionado pelo console de administração.

    O que é nosso: a moldura (template.ftl), a apresentação (1z.css, via as classes `kc*` de
    theme.properties) e o par de campos de senha abaixo do e-mail.
-->
<@layout.registrationLayout displayMessage=messagesPerField.exists('global') displayRequiredFields=true; section>
    <#if section = "header">
        <#if messageHeader??>
            ${kcSanitize(msg("${messageHeader}"))?no_esc}
        <#else>
            ${msg("registerTitle")}
        </#if>

    <#elseif section = "form">
        <p class="zeta-subtitulo">${msg("zetaRegisterSubtitle")}</p>

        <form id="kc-register-form" class="zeta-formulario" action="${url.registrationAction}" method="post" novalidate>

            <@userProfileCommons.userProfileFormFields; callback, attribute>
                <#if callback = "afterField">
                    <#-- Senha logo abaixo do campo que serve de login, como no formulário React. -->
                    <#if passwordRequired?? && (attribute.name == 'username' || (attribute.name == 'email' && realm.registrationEmailAsUsername))>

                        <div class="zeta-campo">
                            <label for="password" class="zeta-rotulo">
                                ${msg("password")}<span class="zeta-obrigatorio">*</span>
                            </label>
                            <div class="zeta-entrada-grupo" dir="ltr">
                                <input type="password" id="password" class="zeta-entrada" name="password"
                                       placeholder="••••••••" autocomplete="new-password"
                                       aria-invalid="<#if messagesPerField.existsError('password','password-confirm')>true</#if>" />
                                <button class="zeta-revelar" type="button" aria-label="${msg('showPassword')}"
                                        aria-controls="password" data-password-toggle
                                        data-icon-show="zeta-revelar__mostrar" data-icon-hide="zeta-revelar__esconder"
                                        data-label-show="${msg('showPassword')}" data-label-hide="${msg('hidePassword')}">
                                    <i class="zeta-revelar__mostrar" aria-hidden="true"></i>
                                </button>
                            </div>
                            <#if messagesPerField.existsError('password')>
                                <span id="input-error-password" class="zeta-erro-campo" aria-live="polite">
                                    ${kcSanitize(messagesPerField.get('password'))?no_esc}
                                </span>
                            </#if>
                        </div>

                        <div class="zeta-campo">
                            <label for="password-confirm" class="zeta-rotulo">
                                ${msg("passwordConfirm")}<span class="zeta-obrigatorio">*</span>
                            </label>
                            <div class="zeta-entrada-grupo" dir="ltr">
                                <input type="password" id="password-confirm" class="zeta-entrada"
                                       name="password-confirm" placeholder="••••••••" autocomplete="new-password"
                                       aria-invalid="<#if messagesPerField.existsError('password-confirm')>true</#if>" />
                                <button class="zeta-revelar" type="button" aria-label="${msg('showPassword')}"
                                        aria-controls="password-confirm" data-password-toggle
                                        data-icon-show="zeta-revelar__mostrar" data-icon-hide="zeta-revelar__esconder"
                                        data-label-show="${msg('showPassword')}" data-label-hide="${msg('hidePassword')}">
                                    <i class="zeta-revelar__mostrar" aria-hidden="true"></i>
                                </button>
                            </div>
                            <#if messagesPerField.existsError('password-confirm')>
                                <span id="input-error-password-confirm" class="zeta-erro-campo" aria-live="polite">
                                    ${kcSanitize(messagesPerField.get('password-confirm'))?no_esc}
                                </span>
                            </#if>
                        </div>
                    </#if>
                </#if>
            </@userProfileCommons.userProfileFormFields>

            <@registerCommons.termsAcceptance/>

            <#if recaptchaRequired?? && (recaptchaVisible!false)>
                <div class="zeta-campo">
                    <div class="g-recaptcha" data-size="compact" data-sitekey="${recaptchaSiteKey}" data-action="${recaptchaAction}"></div>
                </div>
            </#if>

            <#if recaptchaRequired?? && !(recaptchaVisible!false)>
                <script>
                    function onSubmitRecaptcha(token) {
                        document.getElementById("kc-register-form").requestSubmit();
                    }
                </script>
                <div id="kc-form-buttons" class="zeta-botoes">
                    <button class="zeta-botao zeta-botao--primario zeta-botao--grande zeta-botao--bloco g-recaptcha"
                            data-sitekey="${recaptchaSiteKey}" data-callback="onSubmitRecaptcha"
                            data-action="${recaptchaAction}" type="submit">${msg("doRegister")}</button>
                </div>
            <#else>
                <div id="kc-form-buttons" class="zeta-botoes">
                    <input class="zeta-botao zeta-botao--primario zeta-botao--grande zeta-botao--bloco"
                           type="submit" value="${msg("doRegister")}" />
                </div>
            </#if>
        </form>

        <div class="zeta-links">
            <p class="zeta-links__texto">
                ${msg("zetaAlreadyHaveAccount")}
                <a class="zeta-link zeta-link--forte" href="${url.loginUrl}">${msg("doLogIn")}</a>
            </p>
        </div>

        <script type="module" src="${url.resourcesPath}/js/passwordVisibility.js"></script>
    </#if>
</@layout.registrationLayout>
