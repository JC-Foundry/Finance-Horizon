// Financial Horizon: chart support.
//
// Loaded in the head of a page of reports, alongside Syncfusion's bundle, so the handlers below exist before
// <ejs-scripts> creates the charts that name them.

(function () {
    "use strict";

    // A colour is declared as one of the theme's own tokens, such as var(--color-primary), so charts take their colours
    // from theme.css like everything else. The chart writes colours into SVG attributes, which cannot be relied on to
    // read a CSS variable, so each is resolved to its value first. Anything else comes back as it went in.
    function resolve(colour) {
        var token = /^var\((--[\w-]+)\)$/.exec(colour || "");
        return token ? getComputedStyle(document.documentElement).getPropertyValue(token[1]).trim() : colour;
    }

    // Before the chart renders: each series' own colour
    window.fhChartLoad = function (args) {
        args.chart.series.forEach(function (series) {
            var resolved = resolve(series.fill);
            if (resolved !== series.fill) series.fill = resolved;
        });
    };

    // As each point renders: a colour of its own where it has one, such as a movement's column coloured by whether it
    // is good news
    window.fhChartPointRender = function (args) {
        var resolved = resolve(args.fill);
        if (resolved !== args.fill) args.fill = resolved;
    };
})();
