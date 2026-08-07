<#import "footer.ftl" as loginFooter>

<#--
    Moldura de todas as telas de login do 1Z Systems.

    É a contraparte de `LayoutAutenticacao.tsx` no frontend: mesma divisão em duas colunas, mesmo
    painel de marca à direita, mesma coluna de formulário à esquerda com largura máxima. O usuário
    sai do React e entra aqui sem perceber a troca de aplicação — que é o ponto de reescrever o
    tema em vez de pintar o padrão do Keycloak.

    A assinatura do macro é a mesma do tema `base` (parent deste). Mudar a ordem ou o nome dos
    parâmetros quebra toda tela herdada que não reescrevemos à mão (OTP, atualização de senha,
    seleção de autenticador).
-->
<#macro registrationLayout bodyClass="" displayInfo=false displayMessage=true displayRequiredFields=false>
<!DOCTYPE html>
<html class="${properties.kcHtmlClass!}" lang="${lang}"<#if realm.internationalizationEnabled> dir="${(locale.rtl)?then('rtl','ltr')}"</#if>>

<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <meta name="robots" content="noindex, nofollow">

    <#if properties.meta?has_content>
        <#list properties.meta?split(' ') as meta>
            <meta name="${meta?split('==')[0]}" content="${meta?split('==')[1]}"/>
        </#list>
    </#if>

    <title>${msg("loginTitle",(realm.displayName!''))}</title>

    <link rel="icon" type="image/svg+xml" href="${url.resourcesPath}/img/favicon.svg" />

    <#if properties.stylesCommon?has_content>
        <#list properties.stylesCommon?split(' ') as style>
            <link href="${url.resourcesCommonPath}/${style}" rel="stylesheet" />
        </#list>
    </#if>
    <#if properties.styles?has_content>
        <#list properties.styles?split(' ') as style>
            <link href="${url.resourcesPath}/${style}" rel="stylesheet" />
        </#list>
    </#if>
    <#if properties.scripts?has_content>
        <#list properties.scripts?split(' ') as script>
            <script src="${url.resourcesPath}/${script}" type="text/javascript"></script>
        </#list>
    </#if>

    <#--
        Os scripts abaixo vêm do tema `base` e não são decoração: `authChecker` derruba a aba
        quando a sessão termina em outra, e o importmap alimenta o fluxo de passkey. Remover
        qualquer um deles quebra comportamento, não estilo.
    -->
    <script type="importmap">
        {
            "imports": {
                "rfc4648": "${url.resourcesCommonPath}/vendor/rfc4648/rfc4648.js"
            }
        }
    </script>
    <script src="${url.resourcesPath}/js/menu-button-links.js" type="module"></script>
    <#if scripts??>
        <#list scripts as script>
            <script src="${script}" type="text/javascript"></script>
        </#list>
    </#if>
    <script type="module">
        import { startSessionPolling } from "${url.resourcesPath}/js/authChecker.js";

        startSessionPolling(
            "${url.ssoLoginInOtherTabsUrl?no_esc}"
        );
    </script>
    <script type="module">
        document.addEventListener("click", (event) => {
            const link = event.target.closest("a[data-once-link]");

            if (!link) {
                return;
            }

            if (link.getAttribute("aria-disabled") === "true") {
                event.preventDefault();
                return;
            }

            const { disabledClass } = link.dataset;

            if (disabledClass) {
                link.classList.add(...disabledClass.trim().split(/\s+/));
            }

            link.setAttribute("role", "link");
            link.setAttribute("aria-disabled", "true");
        });
    </script>
    <#if authenticationSession??>
        <script type="module">
            import { checkAuthSession } from "${url.resourcesPath}/js/authChecker.js";

            checkAuthSession(
                "${authenticationSession.authSessionIdHash}"
            );
        </script>
    </#if>
</head>

<body class="${properties.kcBodyClass!} ${bodyClass}" data-page-id="login-${pageId}">

<div class="zeta-pagina">

    <main class="zeta-painel">
        <div class="zeta-painel__conteudo">

            <#-- Mesma marca do frontend: quadrado marca-700 com "1Z" e o nome ao lado. -->
            <div class="zeta-marca">
                <span class="zeta-marca__sigla" aria-hidden="true">1Z</span>
                <span class="zeta-marca__nome">1Z Systems</span>
            </div>

            <#if realm.internationalizationEnabled && locale.supported?size gt 1>
                <div class="zeta-idioma menu-button-links" id="kc-locale">
                    <button id="kc-current-locale-link" type="button" aria-label="${msg("languages")}"
                            aria-haspopup="true" aria-expanded="false" aria-controls="language-switch1">${locale.current}</button>
                    <ul role="menu" tabindex="-1" aria-labelledby="kc-current-locale-link"
                        aria-activedescendant="" id="language-switch1" class="zeta-idioma__lista">
                        <#assign i = 1>
                        <#list locale.supported as l>
                            <li role="none">
                                <a role="menuitem" id="language-${i}" href="${l.url}">${l.label}</a>
                            </li>
                            <#assign i++>
                        </#list>
                    </ul>
                </div>
            </#if>

            <header class="zeta-cabecalho">
                <#if !(auth?has_content && auth.showUsername() && !auth.showResetCredentials())>
                    <h1 id="kc-page-title" class="zeta-titulo"><#nested "header"></h1>
                <#else>
                    <h1 id="kc-page-title" class="zeta-titulo"><#nested "header"></h1>
                    <#nested "show-username">
                    <div id="kc-username" class="zeta-usuario-tentado">
                        <span id="kc-attempted-username">${auth.attemptedUsername}</span>
                        <a id="reset-login" href="${url.loginRestartFlowUrl}" aria-label="${msg("restartLoginTooltip")}">
                            ${msg("restartLoginTooltip")}
                        </a>
                    </div>
                </#if>

                <#if displayRequiredFields>
                    <p class="zeta-subtitulo"><span class="zeta-obrigatorio">*</span> ${msg("requiredFields")}</p>
                </#if>
            </header>

            <div id="kc-content">
                <div id="kc-content-wrapper">

                    <#--
                        Ação iniciada pela própria aplicação não deve mostrar o aviso de "conclua a
                        ação" — o usuário não pediu nada e a mensagem não teria sentido. Mesma
                        condição do tema base.
                    -->
                    <#if displayMessage && message?has_content && (message.type != 'warning' || !isAppInitiatedAction??)>
                        <div class="zeta-aviso zeta-aviso--${message.type}" role="alert">
                            <span class="${properties.kcAlertTitleClass!}">${kcSanitize(message.summary)?no_esc}</span>
                        </div>
                    </#if>

                    <#nested "form">

                    <#if auth?has_content && auth.showTryAnotherWayLink()>
                        <form id="kc-select-try-another-way-form" action="${url.loginAction}" method="post">
                            <input type="hidden" name="tryAnotherWay" value="on"/>
                            <a href="#" id="try-another-way" class="zeta-link"
                               onclick="document.forms['kc-select-try-another-way-form'].requestSubmit();return false;">${msg("doTryAnotherWay")}</a>
                        </form>
                    </#if>

                    <#nested "socialProviders">

                    <#if displayInfo>
                        <div id="kc-info" class="${properties.kcSignUpClass!}">
                            <div id="kc-info-wrapper" class="${properties.kcInfoAreaWrapperClass!}">
                                <#nested "info">
                            </div>
                        </div>
                    </#if>
                </div>
            </div>

            <@loginFooter.content/>
        </div>
    </main>

    <#-- Painel de marca: some abaixo de 1024px, igual ao `hidden lg:flex` do LayoutAutenticacao. -->
    <aside class="zeta-marca-painel" aria-hidden="true">
        <p class="zeta-marca-painel__produto">1Z Systems</p>
        <div>
            <h2 class="zeta-marca-painel__assinatura">Sua vida em um só sistema</h2>
            <p class="zeta-marca-painel__texto">
                Finanças, tarefas, metas e hábitos em uma plataforma modular. Você ativa apenas o
                que for usar — começando pelo 1Z Finance.
            </p>
        </div>
        <ul class="zeta-marca-painel__lista">
            <li>· Receitas, despesas, recorrências e parcelamentos</li>
            <li>· Fluxo de caixa previsto e realizado</li>
            <li>· Relatórios por categoria, conta e período</li>
        </ul>
    </aside>

</div>

</body>
</html>
</#macro>
