(() => {
    const origin = "https://accounts.maimemo.com";
    if (window !== window.top || location.origin !== origin ||
        !/^\/interaction\/[^/]+(?:\/login)?\/?$/.test(location.pathname)) return;
    const loginURL = origin + location.pathname.replace(/(?:\/login)?\/?$/, "") + "/login";
    function report(message) {
        if (window.chrome?.webview) window.chrome.webview.postMessage(message);
        else window.webkit?.messageHandlers.MemoLexPassword?.postMessage(message);
    }
    function install() {
        const form = document.querySelector("form#form-password");
        const identity = form?.querySelector('input[name="identity"]');
        const password = form?.querySelector('input[name="password"][type="password"]');
        const submit = form?.querySelector('button[type="submit"]');
        function officialForm() {
            return location.origin === origin && form?.isConnected && form.method === "post" &&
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
                if (!needsVerification() && form.checkValidity() && !submit.disabled) {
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
    // Verification can be a separate page, or an inline challenge after submission.
    function needsVerification() {
        const challenge = document.querySelector('input[autocomplete="one-time-code"], iframe[title*="captcha" i], input[name="captcha"], input[name="code"]');
        return challenge && !challenge.disabled && challenge.getClientRects().length > 0 &&
            !challenge.closest("#form-verifycode"); // The standard page also offers SMS as an alternative.
    }
    function checkVerification() {
        if (needsVerification()) report({kind: "memolex-manual"});
    }
    document.addEventListener("DOMContentLoaded", checkVerification, {once: true});
    if (!install()) {
        const observer = new MutationObserver(() => { if (install()) observer.disconnect(); });
        observer.observe(document, {childList: true, subtree: true});
    }
})();
