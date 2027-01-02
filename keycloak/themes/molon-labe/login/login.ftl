<#import "template.ftl" as layout>
<#import "passkeys.ftl" as passkeys>
<@layout.registrationLayout displayMessage=false; section>
    <#if section = "header">
        ${msg("loginAccountTitle")}
    <#elseif section = "form">
        <div id="kc-form">
          <div id="kc-form-wrapper">
            <#if realm.password>
                <#-- Una sola región de alerta: error de campo, mensaje global o reautenticación -->
                <#assign hasFieldError = messagesPerField.existsError('username','password')>
                <#assign alertType = "" alertText = "">
                <#if hasFieldError>
                    <#assign alertType = "error" alertText = messagesPerField.getFirstError('username','password')>
                <#elseif message?has_content && (message.type != 'warning' || !isAppInitiatedAction??)>
                    <#assign alertType = message.type alertText = message.summary>
                <#elseif usernameHidden??>
                    <#assign alertType = "info" alertText = msg("reauthenticate")>
                </#if>
                <form id="kc-form-login" class="ml-form" action="${url.loginAction}" method="post" novalidate
                      data-missing-username="${msg("missingUsernameMessage")}"
                      data-missing-password="${msg("missingPasswordMessage")}"
                      data-missing-both="${msg("mlMissingBothMessage")}">
                    <#-- Sin espacios dentro de la alerta: el estilo usa :empty. El margen negativo anula el gap del formulario -->
                    <div id="ml-alert" class="ml-alert<#if alertType?has_content> ml-alert--${alertType}</#if>" role="alert"><#if alertText?has_content>${kcSanitize(alertText)?no_esc}</#if></div>

                    <#if !usernameHidden??>
                        <div class="ml-field">
                            <div class="ml-field__labels">
                                <label for="username" class="ml-label">${msg("mlIdentityLabel")}</label>
                                <span class="ml-field__hint" aria-hidden="true">${msg("mlIdentityHint")}</span>
                            </div>
                            <div class="ml-control">
                                <span class="ml-icon ml-control__icon" aria-hidden="true">sports_martial_arts</span>
                                <input id="username" class="ml-input" name="username" type="text" value="${login.username!''}"
                                       placeholder="${msg("mlIdentityPlaceholder")}"
                                       autocomplete="${(enableWebAuthnConditionalUI?has_content)?then('username webauthn', 'username')}"
                                       autocapitalize="none" spellcheck="false" dir="ltr" autofocus aria-required="true"
                                       <#if hasFieldError>aria-invalid="true"</#if> <#if alertText?has_content>aria-describedby="ml-alert"</#if>
                                />
                            </div>
                        </div>
                    </#if>

                    <div class="ml-field">
                        <div class="ml-field__labels">
                            <label for="password" class="ml-label">${msg("mlPasswordLabel")}</label>
                            <span class="ml-field__hint" aria-hidden="true">${msg("mlPasswordHint")}</span>
                        </div>
                        <div class="ml-control" dir="ltr">
                            <span class="ml-icon ml-control__icon" aria-hidden="true">key</span>
                            <input id="password" class="ml-input" name="password" type="password"
                                   placeholder="${msg("mlPasswordPlaceholder")}"
                                   autocomplete="current-password" aria-required="true"
                                   <#if usernameHidden??>autofocus</#if>
                                   <#if hasFieldError>aria-invalid="true"</#if> <#if alertText?has_content>aria-describedby="ml-alert"</#if>
                            />
                        </div>
                    </div>

                    <#if realm.rememberMe && !usernameHidden??>
                        <div class="ml-remember">
                            <label class="ml-check">
                                <input id="rememberMe" class="ml-check__input" name="rememberMe" type="checkbox" <#if login.rememberMe??>checked</#if>>
                                <span class="ml-check__box" aria-hidden="true"></span>
                                ${msg("rememberMe")}
                            </label>
                            <span class="ml-remember__hint" aria-hidden="true">${msg("mlRememberHint")}</span>
                        </div>
                    </#if>

                    <div id="kc-form-buttons" class="ml-buttons">
                        <input type="hidden" id="id-hidden-input" name="credentialId" <#if auth.selectedCredential?has_content>value="${auth.selectedCredential}"</#if>/>
                        <button id="kc-login" class="ml-button ml-button--primary ml-button--block" name="login" type="submit">
                            <span class="ml-button__lambda" aria-hidden="true">Λ</span>
                            ${msg("doLogIn")}
                            <span class="ml-button__lambda" aria-hidden="true">Λ</span>
                        </button>
                    </div>
                </form>

                <#assign showRegister = realm.registrationAllowed && !registrationDisabled??>
                <#if realm.resetPasswordAllowed || showRegister>
                    <div class="ml-links">
                        <#if realm.resetPasswordAllowed>
                            <a class="ml-link" href="${url.loginResetCredentialsUrl}">
                                <span class="ml-icon" aria-hidden="true">help_outline</span>
                                ${msg("doForgotPassword")}
                            </a>
                        </#if>
                        <#if showRegister>
                            <a class="ml-link ml-link--register" href="${url.registrationUrl}">
                                <span class="ml-icon" aria-hidden="true">military_tech</span>
                                ${msg("doRegister")}
                            </a>
                        </#if>
                    </div>
                </#if>
            </#if>
          </div>
        </div>
        <@passkeys.conditionalUIData />
        <script src="${url.resourcesPath}/js/login.js" defer></script>
    </#if>
</@layout.registrationLayout>
