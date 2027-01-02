<#import "footer.ftl" as loginFooter>
<#macro registrationLayout bodyClass="" displayInfo=false displayMessage=true displayRequiredFields=false>
<!DOCTYPE html>
<html lang="${lang}"<#if realm.internationalizationEnabled> dir="${(locale.rtl)?then('rtl','ltr')}"</#if>>

<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <meta name="color-scheme" content="dark">

    <#if properties.meta?has_content>
        <#list properties.meta?split(' ') as meta>
            <meta name="${meta?split('==')[0]}" content="${meta?split('==')[1]}"/>
        </#list>
    </#if>
    <title>${msg("loginTitle", (realm.displayName!''))}</title>
    <link rel="icon" href="${url.resourcesPath}/img/favicon.ico" />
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
    <script type="importmap">
        {
            "imports": {
                "rfc4648": "${url.resourcesCommonPath}/vendor/rfc4648/rfc4648.js"
            }
        }
    </script>
    <#if properties.scripts?has_content>
        <#list properties.scripts?split(' ') as script>
            <script src="${url.resourcesPath}/${script}" type="text/javascript"></script>
        </#list>
    </#if>
    <#if scripts??>
        <#list scripts as script>
            <script src="${script}" type="text/javascript"></script>
        </#list>
    </#if>
    <script type="module">
        <#outputformat "JavaScript">
        import { startSessionPolling } from ${(url.resourcesPath + "/js/authChecker.js")?c};

        startSessionPolling(
            ${url.ssoLoginInOtherTabsUrl?c}
        );
        </#outputformat>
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
            <#outputformat "JavaScript">
            import { checkAuthSession } from ${(url.resourcesPath + "/js/authChecker.js")?c};

            checkAuthSession(
                ${authenticationSession.authSessionIdHash?c}
            );
            </#outputformat>
        </script>
    </#if>
</head>

<body class="ml-page ${bodyClass}" data-page-id="login-${pageId}">
<div class="ml-backdrop" aria-hidden="true">
    <img class="ml-backdrop__image" src="${url.resourcesPath}/img/login-hero.webp" alt="">
    <div class="ml-backdrop__shade"></div>
    <div class="ml-backdrop__torch"></div>
</div>
<div class="ml-shell">
    <div class="ml-column">
        <header id="kc-header" class="ml-brand">
            <h1 id="kc-header-wrapper" class="ml-brand__name">${msg("mlBrand")}</h1>
            <div class="ml-spear" aria-hidden="true"></div>
            <p class="ml-brand__motto">${msg("mlMotto")}</p>
        </header>
        <main class="ml-card">
            <span class="ml-card__meander ml-card__meander--top" aria-hidden="true"></span>
            <span class="ml-card__meander ml-card__meander--bottom" aria-hidden="true"></span>
            <span class="ml-card__corner ml-card__corner--tl" aria-hidden="true"></span>
            <span class="ml-card__corner ml-card__corner--tr" aria-hidden="true"></span>
            <span class="ml-card__corner ml-card__corner--bl" aria-hidden="true"></span>
            <span class="ml-card__corner ml-card__corner--br" aria-hidden="true"></span>

            <div class="ml-card__header">
                <span class="ml-emblem" aria-hidden="true"><span class="ml-icon ml-icon--filled">shield</span></span>
                <h2 id="kc-page-title" class="ml-card__title"><#nested "header"></h2>
                <p class="ml-card__subtitle">${msg("mlSubtitle")}</p>
            </div>

            <#if displayRequiredFields>
                <p class="ml-content"><span class="required">*</span> ${msg("requiredFields")}</p>
            </#if>
            <#if auth?has_content && auth.showUsername() && !auth.showResetCredentials()>
                <#nested "show-username">
                <div id="kc-username" class="ml-account">
                    <span id="kc-attempted-username" class="ml-account__name">${auth.attemptedUsername}</span>
                    <a id="reset-login" class="ml-account__change" href="${url.loginRestartFlowUrl}">${msg("restartLoginTooltip")}</a>
                </div>
            </#if>

            <#-- Las acciones iniciadas por la app no muestran avisos sobre completar la acción -->
            <#if displayMessage && message?has_content && (message.type != 'warning' || !isAppInitiatedAction??)>
                <div class="ml-alert ml-alert--${message.type}" role="${(message.type == 'error')?then('alert', 'status')}">${kcSanitize(message.summary)?no_esc}</div>
            </#if>

            <#nested "form">

            <#if auth?has_content && auth.showTryAnotherWayLink()>
                <form id="kc-select-try-another-way-form" action="${url.loginAction}" method="post">
                    <div class="ml-group ml-mt">
                        <input type="hidden" name="tryAnotherWay" value="on"/>
                        <a href="#" id="try-another-way"
                           onclick="document.forms['kc-select-try-another-way-form'].requestSubmit();return false;">${msg("doTryAnotherWay")}</a>
                    </div>
                </form>
            </#if>

            <#if switchOrganizationEnabled?? && switchOrganizationEnabled>
                <form id="kc-switch-organization-form" action="${url.loginAction}" method="post">
                    <div class="ml-group ml-mt">
                        <input type="hidden" name="switchOrganization" value="true"/>
                        <a href="#" id="switch-organization"
                           onclick="document.forms['kc-switch-organization-form'].requestSubmit();return false;">${msg("doSwitchOrganization")}</a>
                    </div>
                </form>
            </#if>

            <#nested "socialProviders">

            <#if displayInfo>
                <div id="kc-info" class="ml-mt">
                    <div id="kc-info-wrapper">
                        <#nested "info">
                    </div>
                </div>
            </#if>

            <@loginFooter.content/>
        </main>
        <footer class="ml-footer">
            <p class="ml-quote">${msg("mlQuote")}</p>
            <div class="ml-footer__mark" aria-hidden="true"><span class="ml-icon ml-icon--filled">shield</span></div>
        </footer>
    </div>
</div>
</body>
</html>
</#macro>
