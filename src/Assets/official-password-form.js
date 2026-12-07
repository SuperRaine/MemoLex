(() => {
    const origin = "https://accounts.maimemo.com";
    if (window !== window.top || location.origin !== origin ||
        !/^\/interaction\/[^/]+(?:\/(?:login|consent|confirm))?\/?$/.test(location.pathname)) return;
    const basePath = location.pathname.replace(/(?:\/(?:login|consent|confirm))?\/?$/, "");
    const loginURL = origin + basePath + "/login";
    const confirmURL = origin + basePath + "/confirm";
    function report(message) {
        if (window.chrome?.webview) window.chrome.webview.postMessage(message);
        else window.webkit?.messageHandlers.MemoLexPassword?.postMessage(message);
    }
    function hasVisibleError() {
        for (const el of document.querySelectorAll('#login-error, .error[role="alert"], .error')) {
            if (!el.hidden && el.getClientRects().length > 0 && el.textContent.trim().length > 0) return true;
        }
        return false;
    }
    // Verification can be a separate page, or an inline challenge after submission.
    function needsVerification() {
        const selector = 'input[autocomplete="one-time-code"], iframe[title*="captcha" i], iframe[src*="captcha" i], input[name="captcha"], input[name="code"]';
        for (const challenge of document.querySelectorAll(selector)) {
            if (!challenge.disabled && challenge.getClientRects().length > 0 &&
                !challenge.closest("#form-verifycode")) { // The standard page also offers SMS as an alternative.
                return true;
            }
        }
        return false;
    }
    function findSubmitButton(form, preferPrimary) {
        const selectors = preferPrimary
            ? ['button.btn-primary[type="submit"]', 'button.btn-primary:not([type])', 'input.btn-primary[type="submit"]',
                'button[type="submit"]', 'button:not([type])', 'input[type="submit"]']
            : ['button[type="submit"]', 'button:not([type])', 'input[type="submit"]'];
        for (const sel of selectors) {
            const button = form?.querySelector(sel);
            if (button && (button.tagName !== "BUTTON" || button.type === "submit")) return button;
        }
        return null;
    }
    function installLogin() {
        const form = document.querySelector("form#form-password");
        const identity = form?.querySelector('input[name="identity"]');
        const password = form?.querySelector('input[name="password"][type="password"]');
        const submit = findSubmitButton(form, true);
        function officialForm() {
            return location.origin === origin && form?.isConnected && form.method.toLowerCase() === "post" &&
                form.action === loginURL && !submit?.hasAttribute("formaction");
        }
        if (!officialForm() || !identity || !password || !submit) return false;
        if (form.querySelector("#memolex-remember")) return true;
        const label = document.createElement("label");
        label.style.cssText = "display:flex;align-items:center;gap:8px;margin:10px 0;font-size:14px;cursor:pointer";
        const remember = document.createElement("input");
        remember.type = "checkbox";
        remember.id = "memolex-remember";
        remember.style.cssText = "width:16px;height:16px;padding:0;margin:0;flex:none";
        label.append(remember, "在本机记住账密并自动重新登录");
        submit.before(label);

        const page = crypto.randomUUID();
        let pending, resuming = false, configured = false, automaticSubmit = false;
        window.memoLexConfigureLogin = (id, saved, automatic, suggested) => {
            if (id !== page || configured || !officialForm()) return;
            configured = true;
            if (password.value || (identity.value && identity.value !== saved?.identity)) {
                if (automatic) report({kind: "memolex-manual", page});
                return;
            } // Preserve typing while the vault was opening.
            identity.value = saved?.identity || suggested || "";
            if (!saved) return;
            password.value = saved.password;
            remember.checked = true;
            for (const field of [identity, password]) {
                field.dispatchEvent(new Event("input", { bubbles: true }));
                field.dispatchEvent(new Event("change", { bubbles: true }));
            }
            if (automatic) {
                if (!hasVisibleError() && !needsVerification() && form.checkValidity() && !submit.disabled) {
                    automaticSubmit = true;
                    try { form.requestSubmit(submit); } finally { automaticSubmit = false; }
                }
                else report({kind: "memolex-manual", page});
            }
        };
        window.memoLexContinueLogin = (id, request) => {
            if (page !== id || pending !== request || !officialForm()) return;
            pending = undefined;
            resuming = true;
            try { form.requestSubmit(submit); } finally { resuming = false; }
        };
        for (const field of [identity, password, remember]) {
            field.addEventListener("input", () => { pending = undefined; });
        }
        form.addEventListener("submit", event => {
            if (resuming || !officialForm() || event.submitter?.hasAttribute("formaction")) return;
            event.preventDefault();
            event.stopImmediatePropagation();
            if (pending) return;
            pending = crypto.randomUUID();
            const request = pending;
            // Keep manual login usable if the native bridge becomes unavailable.
            const wasAutomatic = automaticSubmit;
            setTimeout(() => {
                if (pending !== request) return;
                if (wasAutomatic) {
                    pending = undefined;
                    report({kind: "memolex-manual", page});
                } else window.memoLexContinueLogin?.(page, request);
            }, 3000);
            // Wait for the host to receive the user's choice before navigation destroys this page.
            report({kind: "memolex-password", page, request: pending,
                identity: identity.value.trim(), password: remember.checked ? password.value : ""});
        }, true);
        document.getElementById("form-verifycode")?.addEventListener("submit", () => {
            report({kind: "memolex-password", identity: "", password: ""});
        }, true);
        report({kind: "memolex-ready", page});
        return true;
    }
    function findConsentTarget() {
        if (document.querySelector("form#form-password")) return null;
        let form = null;
        for (const candidate of document.querySelectorAll("form")) {
            if (!candidate.isConnected || candidate.method.toLowerCase() !== "post") continue;
            if (candidate.action === confirmURL) { form = candidate; break; }
        }
        if (!form && document.querySelector(".scope-list, .actions")) {
            for (const candidate of document.querySelectorAll(".actions form")) {
                if (!candidate.isConnected || candidate.method.toLowerCase() !== "post") continue;
                if (!candidate.action.startsWith(origin + basePath + "/")) continue;
                if (/\/(?:abort|cancel|deny|reject|logout|login)\/?$/i.test(candidate.action)) continue;
                if (candidate.querySelector('input[type="password"], input[name="code"], input[name="identity"]')) continue;
                if (candidate.querySelector('button.btn-primary[type="submit"], button.btn-primary:not([type]), input.btn-primary[type="submit"]')) {
                    form = candidate;
                    break;
                }
            }
        }
        if (!form) return null;
        const submit = findSubmitButton(form, true);
        if (!submit || submit.hasAttribute("formaction")) return null;
        return { form, submit };
    }
    function installConsent() {
        const target = findConsentTarget();
        if (!target) return false;
        const { form, submit } = target;
        if (form.dataset.memolexConsent === "1") return true;
        form.dataset.memolexConsent = "1";
        const page = crypto.randomUUID();
        let confirmed = false;
        function officialConsent() {
            return location.origin === origin && form.isConnected && form.method.toLowerCase() === "post" &&
                form.action.startsWith(origin + basePath + "/") &&
                !/\/(?:abort|cancel|deny|reject|logout|login)\/?$/i.test(form.action) &&
                !submit.hasAttribute("formaction");
        }
        window.memoLexConfirmConsent = (id, automatic) => {
            if (id !== page || confirmed || !officialConsent()) return;
            confirmed = true;
            if (!automatic) return;
            if (!hasVisibleError() && !needsVerification() && !submit.disabled) {
                form.requestSubmit(submit);
            } else {
                report({kind: "memolex-manual", page});
            }
        };
        report({kind: "memolex-consent-ready", page});
        return true;
    }
    function install() {
        return installLogin() || installConsent();
    }
    function checkPage() {
        if (needsVerification() || hasVisibleError()) report({kind: "memolex-manual"});
        if (!install()) {
            const observer = new MutationObserver(() => {
                if (needsVerification() || hasVisibleError()) report({kind: "memolex-manual"});
                if (install()) observer.disconnect();
            });
            observer.observe(document, {childList: true, subtree: true});
        }
    }
    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", checkPage, {once: true});
    } else {
        checkPage();
    }
})();
