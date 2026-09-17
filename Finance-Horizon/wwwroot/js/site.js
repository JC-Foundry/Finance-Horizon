// Financial Horizon — application entry script.
//
// Deliberately a classic script rather than a module, so ordinary page behaviour added here runs
// in document order instead of being deferred. The jc-tailwind-ui layers are ES modules with named
// exports and no auto-init, so they cannot be reached by a static import from here. A dynamic
// import(), which a classic script is allowed to use, pulls each one in and initialises it.

(function () {
    "use strict";

    // Absolute paths: a dynamic import from a classic script resolves against the document, not
    // this file, so a relative specifier would break on any page below the root.
    function load(path, initialise, label) {
        import(path)
            .then(initialise)
            .catch(function (error) {
                console.error("[Financial Horizon] " + label + " failed to load.", error);
            });
    }

    // Delete confirmation. Nothing in this application can be restored once deleted, so any form
    // carrying data-confirm is held here until the dialog in the layout has been answered.
    // data-confirm-title and data-confirm-ok reword the heading and the button for that form alone.
    //
    // The dialog is opened directly rather than through the design system's data-modal-open, because
    // that opens on click and this has to open on submit, after the form has been intercepted.
    function initConfirm() {
        var modal = document.getElementById("confirmModal");
        if (!modal) return;

        var titleEl = modal.querySelector("[data-confirm-title]");
        var bodyEl = modal.querySelector("[data-confirm-body]");
        var okBtn = modal.querySelector("[data-confirm-ok]");
        var phraseWrap = modal.querySelector("[data-confirm-phrase-wrap]");
        var phraseInput = modal.querySelector("[data-confirm-phrase-input]");
        var phraseText = modal.querySelector("[data-confirm-phrase-text]");
        var defaultTitle = titleEl ? titleEl.textContent : "";
        var defaultOk = okBtn ? okBtn.textContent : "";
        var pending = null;
        var requiredPhrase = null;

        // Compared without case or surrounding space: the point is a deliberate act of typing, not a
        // spelling test.
        function phraseMatches() {
            if (requiredPhrase === null) return true;
            if (!phraseInput) return false;
            return phraseInput.value.trim().toLowerCase() === requiredPhrase.trim().toLowerCase();
        }

        function syncOk() {
            if (okBtn) okBtn.disabled = !phraseMatches();
        }

        // Called for every form, so a form without a phrase clears whatever the last one asked for rather
        // than inheriting a disabled button.
        function setPhrase(phrase) {
            requiredPhrase = phrase || null;
            if (phraseWrap) phraseWrap.hidden = requiredPhrase === null;
            if (phraseText) phraseText.textContent = requiredPhrase || "";
            if (phraseInput) phraseInput.value = "";
            syncOk();
        }

        if (phraseInput) phraseInput.addEventListener("input", syncOk);

        // Capture phase, so the submit is stopped before anything else can act on it.
        document.addEventListener("submit", function (event) {
            var form = event.target;
            if (!form || typeof form.getAttribute !== "function") return;

            var message = form.getAttribute("data-confirm");
            if (!message || form.dataset.confirmed === "true") return;

            event.preventDefault();
            pending = form;

            if (bodyEl) bodyEl.textContent = message;
            if (titleEl) titleEl.textContent = form.getAttribute("data-confirm-title") || defaultTitle;
            if (okBtn) okBtn.textContent = form.getAttribute("data-confirm-ok") || defaultOk;
            setPhrase(form.getAttribute("data-confirm-phrase"));

            modal.classList.add("open");
            if (requiredPhrase !== null && phraseInput) phraseInput.focus();
        }, true);

        if (okBtn) {
            okBtn.addEventListener("click", function () {
                // Belt and braces: the button is disabled until the phrase matches, but a click that
                // arrives anyway must not get through on the strength of the markup alone.
                if (!pending || !phraseMatches()) return;

                var form = pending;
                pending = null;
                setPhrase(null);
                modal.classList.remove("open");

                // Flagged before resubmitting, so the listener above lets it through this time.
                form.dataset.confirmed = "true";
                if (form.requestSubmit) form.requestSubmit();
                else form.submit();
            });
        }

        // ui.js already closes the dialog on Cancel and on a backdrop click. Both mean the answer
        // was no, so the form being held is released rather than left waiting for the next Confirm.
        modal.addEventListener("click", function (event) {
            var target = event.target;
            if (target === modal || (target.closest && target.closest("[data-modal-close]"))) {
                pending = null;
                setPhrase(null);
            }
        });
    }

    // The snapshot prompt is pinned beneath the top bar from desktop widths, and whatever a page pins itself has to
    // sit below it. Its text wraps, so its height is measured rather than assumed, and handed to site.css, which adds
    // it only at the widths where the prompt is pinned. Measured again whenever it changes, as the window resizes.
    function initSnapshotPrompt() {
        var prompt = document.querySelector("[data-snapshot-prompt]");
        if (!prompt || !("ResizeObserver" in window)) return;

        new ResizeObserver(function () {
            document.documentElement.style.setProperty("--app-snapshot-prompt-height", prompt.offsetHeight + "px");
        }).observe(prompt);
    }

    function start() {
        // Modals, toasts, offcanvas, dropdowns, tabs, back-to-top.
        load("/js/ui.js", function (ui) { ui.initUI(); }, "Interactive layer");

        // Scroll reveal. A no-op in browsers with native scroll-driven animation, which is why the
        // head script only sets js-reveal where the JS path is actually needed.
        load("/js/reveal.js", function (reveal) { reveal.initReveal(); }, "Scroll reveal");

        initConfirm();
        initSnapshotPrompt();
    }

    // Both initialisers read the DOM, so wait for it if this ever moves out of the end of <body>.
    if (document.readyState === "loading")
        document.addEventListener("DOMContentLoaded", start);
    else
        start();
})();
