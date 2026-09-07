// Finance Horizon — application entry script.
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
                console.error("[Finance Horizon] " + label + " failed to load.", error);
            });
    }

    function start() {
        // Modals, toasts, offcanvas, dropdowns, tabs, back-to-top.
        load("/js/ui.js", function (ui) { ui.initUI(); }, "Interactive layer");

        // Scroll reveal. A no-op in browsers with native scroll-driven animation, which is why the
        // head script only sets js-reveal where the JS path is actually needed.
        load("/js/reveal.js", function (reveal) { reveal.initReveal(); }, "Scroll reveal");
    }

    // Both initialisers read the DOM, so wait for it if this ever moves out of the end of <body>.
    if (document.readyState === "loading")
        document.addEventListener("DOMContentLoaded", start);
    else
        start();
})();
