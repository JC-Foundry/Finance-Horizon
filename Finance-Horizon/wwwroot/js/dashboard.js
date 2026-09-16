// Financial Horizon: dashboard editing.
//
// Every edit posts the form it came from and is answered with the part of the page that changed, which is swapped in
// place. A row is the usual answer: widening a panel changes how many columns its row draws, and adding or removing one
// decides whether the add box belongs there, so neither can be settled by replacing a panel alone. Where an edit
// changes which rows there are, the whole grid comes back instead.
//
// The answer says which it is rather than the request deciding, so a handler can change its mind without this knowing.
//
// Loaded in the head while the editor is open, beside the charting library, since a panel arriving here brings the
// scripts that create its components.

(function () {
    "use strict";

    function gridOf() {
        return document.querySelector("[data-dashboard-grid]");
    }

    function errorOf() {
        return document.querySelector("[data-dashboard-error]");
    }

    function showError(message) {
        var element = errorOf();
        if (!element) return;

        element.textContent = message;
        element.hidden = false;
    }

    function hideError() {
        var element = errorOf();
        if (element) element.hidden = true;
    }

    // Syncfusion components hold listeners and popups outside their own element, so they are destroyed rather than
    // simply dropped along with the markup they sit in. The same reasoning as wwwroot/js/reports.js.
    function destroyComponents(root) {
        root.querySelectorAll("*").forEach(function (element) {
            if (!element.ej2_instances) return;

            element.ej2_instances.slice().forEach(function (component) {
                if (component && typeof component.destroy === "function") component.destroy();
            });
        });
    }

    // Scripts arriving as markup never run, so each is swapped for a copy that will, in the order they came
    function runScripts(root) {
        root.querySelectorAll("script").forEach(function (original) {
            var script = document.createElement("script");

            Array.prototype.forEach.call(original.attributes, function (attribute) {
                script.setAttribute(attribute.name, attribute.value);
            });

            script.text = original.text;
            original.replaceWith(script);
        });
    }

    // What came back decides what it replaces: a whole grid, or the one row it names
    function swap(fresh) {
        var target = fresh.hasAttribute("data-dashboard-grid")
            ? gridOf()
            : document.querySelector('[data-dashboard-row="' + CSS.escape(fresh.getAttribute("data-dashboard-row")) + '"]');

        if (!target) throw new Error("The dashboard answered with something that replaces nothing.");

        destroyComponents(target);
        target.replaceWith(fresh);
        runScripts(fresh);
    }

    async function submit(form) {
        hideError();
        form.setAttribute("aria-busy", "true");

        try {
            var response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: { "X-Requested-With": "fetch" }
            });

            var body = await response.text();

            // A refusal answers with its reason rather than with markup, so the user is told which edit failed and why
            if (!response.ok) {
                showError(body || "That change could not be made.");
                return;
            }

            var template = document.createElement("template");
            template.innerHTML = body;

            var fresh = template.content.querySelector("[data-dashboard-grid], [data-dashboard-row]");
            if (!fresh) throw new Error("The dashboard answered without a row or a grid.");

            swap(fresh);
        } catch (e) {
            console.error("[Financial Horizon] " + e.message);
            showError("That change could not be made. Please try again.");
        } finally {
            form.removeAttribute("aria-busy");
        }
    }

    // Every edit sits inside the grid, including the ones inside a panel's modals, which the grid holds too. The
    // confirmation dialog in the layout runs first and re-submits the form once it has been answered, so a removal
    // reaches here only after it has been confirmed.
    document.addEventListener("submit", function (event) {
        var form = event.target;
        if (!form.matches || !form.closest || !form.closest("[data-dashboard-grid]")) return;
        if (form.dataset.confirm && form.dataset.confirmed !== "true") return;

        event.preventDefault();
        submit(form);
    });
})();
