// Financial Horizon: report refresh.
//
// Every report on a page is its own section with its own filters. Changing one posts that report's filter to the
// page's Report handler, which answers with the report alone, and the section is swapped for it. Nothing reaches the
// page's address. Any page drawing reports through the Reports/_Report partial gets this without writing any of it.
//
// Loaded in the head of a page of reports, so the picker handler below exists before <ejs-scripts> creates the
// pickers that name it.

(function () {
    "use strict";

    // Long enough that several changes made in quick succession send one request rather than one each
    var REFRESH_DELAY_MS = 350;

    // Timers and requests in flight, by report id rather than by element, since a refresh replaces the element it
    // started from
    var pending = {};

    function sectionOf(element) {
        return element && element.closest ? element.closest("[data-report]") : null;
    }

    function componentOf(element) {
        return element && element.ej2_instances && element.ej2_instances.length ? element.ej2_instances[0] : null;
    }

    function schedule(section) {
        if (!section) return;

        var id = section.getAttribute("data-report");
        var state = pending[id] || (pending[id] = {});

        clearTimeout(state.timer);
        state.timer = setTimeout(function () { refresh(id); }, REFRESH_DELAY_MS);
    }

    // The form's own fields, each picker's choices, and the switches that are on beneath a chart. A Syncfusion picker
    // holds its value on its component rather than in a form field, so it is read from there, and the switches sit in a
    // chart's tab, outside the form.
    function filterOf(section) {
        var data = new FormData(section.querySelector("[data-report-form]"));

        section.querySelectorAll("[data-report-picker]").forEach(function (wrapper) {
            var picker = componentOf(document.getElementById(wrapper.getAttribute("data-report-picker-for")));
            if (!picker || !picker.value) return;

            picker.value.forEach(function (value) {
                data.append(wrapper.getAttribute("data-report-picker"), value);
            });
        });

        section.querySelectorAll("[data-report-toggles]").forEach(function (list) {
            list.querySelectorAll("[data-report-toggle]:checked").forEach(function (toggle) {
                data.append(list.getAttribute("data-report-toggles"), toggle.value);
            });
        });

        return data;
    }

    // Syncfusion components hold listeners and popups outside their own element, so they are destroyed rather than
    // simply dropped along with the section they sit in
    function destroyComponents(section) {
        section.querySelectorAll("*").forEach(function (element) {
            if (!element.ej2_instances) return;

            element.ej2_instances.slice().forEach(function (component) {
                if (component && typeof component.destroy === "function") component.destroy();
            });
        });
    }

    // Scripts arriving as markup never run, so each is swapped for a copy that will, in the order they came
    function runScripts(section) {
        section.querySelectorAll("script").forEach(function (original) {
            var script = document.createElement("script");

            Array.prototype.forEach.call(original.attributes, function (attribute) {
                script.setAttribute(attribute.name, attribute.value);
            });

            script.text = original.text;
            original.replaceWith(script);
        });
    }

    // ---- Tabs -------------------------------------------------------------
    // The design system's own handler switches tabs by class. Doing the same here as well means the result does not
    // depend on which handler runs first, and adds what it leaves out: the selected state for assistive technology,
    // and redrawing charts, which have no width to draw into while their tab is hidden.

    function activateTab(tab) {
        var list = tab.closest("[data-report-tabs]");
        var pane = document.querySelector(tab.getAttribute("data-tab-target"));
        if (!list || !pane) return null;

        list.querySelectorAll("[data-report-tab]").forEach(function (other) {
            other.classList.toggle("active", other === tab);
            other.setAttribute("aria-selected", other === tab ? "true" : "false");
        });

        Array.prototype.forEach.call(pane.parentElement.children, function (other) {
            other.classList.toggle("active", other === pane);
        });

        return pane;
    }

    // Only a chart drawn at the wrong width is redrawn, which is one drawn while its tab was hidden. One already drawn
    // across its pane is left alone, so switching back and forth redraws nothing.
    function redrawCharts(pane) {
        pane.querySelectorAll("*").forEach(function (element) {
            var component = componentOf(element);
            if (!component || typeof component.getModuleName !== "function" || component.getModuleName() !== "chart")
                return;

            var drawing = element.querySelector("svg");
            var drawnWidth = drawing ? drawing.getBoundingClientRect().width : 0;

            if (Math.abs(drawnWidth - element.clientWidth) > 1) component.refresh();
        });
    }

    // Reopens the tab that was open before a refresh, matched by its block's title, which the refresh keeps
    function restoreTab(section, key) {
        if (!key) return;

        var tab = section.querySelector('[data-report-tab="' + CSS.escape(key) + '"]');
        if (tab) activateTab(tab);
    }

    // ---- Refresh ----------------------------------------------------------

    async function refresh(id) {
        var section = document.querySelector('[data-report="' + CSS.escape(id) + '"]');
        if (!section) return;

        // A newer change supersedes a request still on its way, so an older answer can never land on top of it
        var state = pending[id];
        if (state.controller) state.controller.abort();
        var controller = state.controller = new AbortController();

        var error = section.querySelector("[data-report-error]");
        if (error) error.hidden = true;
        section.setAttribute("aria-busy", "true");

        try {
            var response = await fetch(section.querySelector("[data-report-form]").action, {
                method: "POST",
                body: filterOf(section),
                signal: controller.signal,
                headers: { "X-Requested-With": "fetch" }
            });

            if (!response.ok) throw new Error("The report refresh failed with " + response.status + ".");

            var template = document.createElement("template");
            template.innerHTML = await response.text();

            var fresh = template.content.querySelector("[data-report]");
            if (!fresh) throw new Error("The report refresh answered without a report.");

            var openTab = section.querySelector("[data-report-tab].active");

            destroyComponents(section);
            section.replaceWith(fresh);

            // Before the scripts run, so the open tab's charts are created in a pane that is showing
            restoreTab(fresh, openTab ? openTab.getAttribute("data-report-tab") : null);
            runScripts(fresh);
        } catch (e) {
            if (e.name === "AbortError") return;

            console.error("[Financial Horizon] " + e.message);
            section.removeAttribute("aria-busy");
            if (error) error.hidden = false;
        } finally {
            if (state.controller === controller) state.controller = null;
        }
    }

    // ---- Events -----------------------------------------------------------

    // Any of a report's own fields changing, or a switch beneath one of its charts
    document.addEventListener("change", function (event) {
        if (!event.target.closest) return;

        if (event.target.closest("[data-report-form]") || event.target.matches("[data-report-toggle]"))
            schedule(sectionOf(event.target));
    });

    // Enter in a field would otherwise post the whole page
    document.addEventListener("submit", function (event) {
        if (!event.target.matches || !event.target.matches("[data-report-form]")) return;

        event.preventDefault();
        schedule(sectionOf(event.target));
    });

    document.addEventListener("click", function (event) {
        var tab = event.target.closest && event.target.closest("[data-report-tab]");
        if (!tab) return;

        var pane = activateTab(tab);
        if (pane) redrawCharts(pane);
    });

    // Named on each picker, and called by Syncfusion when its choices change. The picker only fires once it loses
    // focus, so choosing several accounts refreshes once.
    window.fhReportPickerChanged = function (args) {
        if (args && args.isInteracted === false) return;

        var element = (args && args.element) || (this && this.element);
        if (element) {
            schedule(sectionOf(element));
            return;
        }

        // Where the change does not say which picker it came from, it came from whichever picker no longer holds the
        // choices its report was drawn with
        document.querySelectorAll("[data-report-picker]").forEach(function (wrapper) {
            var picker = componentOf(document.getElementById(wrapper.getAttribute("data-report-picker-for")));
            var chosen = picker && picker.value ? picker.value.slice().sort().join(",") : "";

            if (chosen !== (wrapper.getAttribute("data-report-picker-drawn") || "")) schedule(sectionOf(wrapper));
        });
    };
})();
