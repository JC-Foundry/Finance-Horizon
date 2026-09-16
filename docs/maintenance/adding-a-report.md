# Adding a Report

What it takes to add a report, in the order it is done, and the things that have caught people out.

This is a maintenance document, not a design one. What reports are for, and the rules they all obey, are in
[Reports and Analysis](../design/reports-and-analysis.md); the catalogue itself is in
[Report Types](../design/report-types.md).

---

## The shape of it

A report is **a builder that turns cached data and a filter into a list of blocks**. It touches no database, renders
nothing, and knows nothing about the page it lands on. Everything else follows from that.

```
ReportIdDictionary   the slug
IReportBuilder       Definition + Build
ServiceRegistration  registered, which is what puts it in the catalogue
ReportPages          which page shows it
```

**The registered builders are the catalogue.** A report cannot be listed without existing, or exist without being
listed, and nothing anywhere holds a second list to keep in step.

---

## The four steps

### 1. Give it an id

A fixed slug in `Models/Reports/ReportIdDictionary.cs`, such as `account-value`. It is the report's name in code, in
its page's declaration, and in a dashboard panel that points at it, so it never changes once anything has stored it.

### 2. Write the builder

In `Services/Reports/Builders`, implementing `IReportBuilder`:

```csharp
public ReportDefinition Definition { get; } = new(
    ReportIdDictionary.Whatever,
    "Title",                       // how it is headed
    "The question it answers?",    // how the catalogue leads people to it
    "bi bi-graph-up",              // a Bootstrap Icons class
    ReportSubject.Accounts,        // None, Accounts, RecurringPayments; flags, so both is legal
    ReportRange.All,               // the ranges offered, in the order listed
    ReportRange.TwelveMonths)      // the default, which must be one of them
{
    Options = [ /* choices particular to this report */ ]
};

public async Task<IReadOnlyList<ReportBlock>> Build(ReportFilter filter) { … }
```

`Subject` decides which chosen ids reach the filter: `ReportService` passes accounts only where `Accounts` is set and
payments only where `RecurringPayments` is. Ask for neither and both arrive empty however many a form posts.

**A report with no range** leaves `Ranges` empty and `DefaultRange` null. Report 7 is the example. `filter.Range` is
then null and `filter.RequiredRange` throws, which is deliberate: it is the accessor for a report that always has one.

**Report-specific options** are `ReportOption(Key, Label, Choices, DefaultValue)`, each `ReportChoice(Value, Label)`.
They are posted as `Options[key]`, and `ReportOption.Allows` is what decides whether a posted value is real.

### 3. Register it

In `Extensions/ServiceRegistration.cs`:

```csharp
services.AddScoped<IReportBuilder, WhateverReport>();
```

Forget this and the report does not exist. Register the same id twice and `ReportService`'s constructor throws at
startup, which is the intended failure: it is a mistake in code, not something a request can cause.

> **Prefer a small edit to this file.** A blank line in it carries trailing whitespace that full-file rewrites have
> stripped twice.

### 4. Put it on a page

Add the id to a page in `Models/Reports/ReportPages.cs`. The Reports rail, the catalogue on the Overview, and
`ReportPageModel`'s refusal to build a report that is not on the page it was posted to all read from there.

A page's own model only names itself; `ReportPageModel` does the rest.

---

## Building blocks

| Block | Drawn by | For |
|---|---|---|
| `TimeSeriesChart` | `_TimeSeriesChart` | named series of dated values |
| `CategoryChart` | `_CategoryChart` | labelled values: pie, doughnut, bars |
| `ReportLists` | `_ReportLists` | entries rather than a shape |
| `ReportMessage` | inline | something about the report as a whole |

`_ReportBlocks.PartialFor` **throws for a block it has no partial for**, rather than skipping it, so a report can never
quietly draw less than it built. A new kind of block therefore needs a partial in the same commit.

**One block is drawn on its own; several become tabs**, one at a time across the full width. That is the shape a report
with a chart per account type takes. `ReportMessage` is the exception and sits above the tabs.

### Where the data comes from

Inject `PositionsCache` or `CommitmentsCache`. Both are per user and expire five minutes after loading, with no
invalidation, so a report may lag a change by that long. **Never query the database from a builder.**

The analysis helpers in `Helpers/Reports` are pure and shared, and are where a calculation belongs if a second report
could want it:

- `PositionAnalysis`: selecting accounts, totalling within a type, notes
- `SeriesAnalysis`: readings, movements, rolling mean, shifting by years, wobble, direction, unusual months
- `CommitmentAnalysis`: equivalents, rate timelines, aligning change dates
- `TypeCharts.For(data, filter)`: one `TypeChartSource` per type the user has, each with its accounts, its picker, its
  colour, and whether a rise is good news. This is what makes a chart-per-type report a few lines.
- `ReportTooltips`, `CommitmentPickers`

---

## Traps

**Tailwind does not scan C#.** A colour returned from a builder is a **theme token name** such as `primary` or
`success`, resolved in `wwwroot/js/charts.js`; it is not a class. Returning a utility class from a builder gives you a
class that never reaches the stylesheet and a chart with no colour.

**A range's anchors are not the months it draws.** `GetPeriods` returns `Readings`, where a figure is plotted, and
`Spans`, what a movement or a commitment is measured across. For a rolling year range these differ: spans step a year,
readings step a month up to 5 years and three months beyond. Take `Readings` for a balance and `Spans` for a movement,
and do not rebuild one from the other.

**Column charts use a category axis, everything else a date axis.** A chart holding any `Column` or `StackedColumn`
series gets a slot per period, so a month with nothing shows as an empty slot and no column is halved at either end.
Everything else is plotted against dates with the range's bounds, so a line joins across a gap. This is why a movement
chart omits a bar rather than drawing a double period under one month's label.

**Never sum across account types.** A total within a type is always legitimate; a total across them is where it stops.
Stacked and composition charts draw a total whether or not it is printed, so they belong to recurring payments.

**Tooltips are written on the server**, so figures are formatted in the application's culture rather than the browser's.

**The chart sanitiser is on**, because tooltips carry notes the user typed. Annotation text is HTML-encoded by the
partial, since the chart draws it as markup.

**`<ejs-scripts>` creates components as soon as it runs.** A refreshed report carries its own; a whole page must not, or
every component is created twice. `ReportView.IsRefresh` is what decides.

**Syncfusion is pinned.** `_ReportScripts` names 33.2.15 in two addresses, and both must match the package reference or
the client script and the tag helpers disagree about what they are drawing.

**Unknown attributes on a Syncfusion tag helper pass through silently.** A misspelled property does nothing and says
nothing: `e-accumulationchart-center` only moves a doughnut, while its centre label is `e-accumulationchart-centerlabel`.
Check a property against the package before relying on it.

---

## What you get without asking

**The dashboard picks it up.** `PanelCatalogue` is built from `ReportService.Catalogue`, so a new report can be added to
a dashboard the moment it is registered. Two things follow:

- Its **preferred span** is `Wide` where it offers a range, otherwise `Auto`. If it reads perfectly well narrow despite
  having a range, add it to `PanelCatalogue.NarrowReports`.
- Its filters are hidden on a panel. `_Report` sets `ReportView.HideFiltersKey` in view data and the block partials read
  it. **A new block partial that draws pickers or toggles must honour that key**, or a dashboard panel will show
  controls that can do nothing, since a panel never refreshes.

**Panel options work for free.** A dashboard panel can be pinned to a range and to the report's own options through
`PanelOptionsHelper`, which validates against the definition using the same `TryParse`, `Offers` and `Allows` the report
service uses.

**Filters can never break it.** `ReportService.TryBuild` falls back rather than refusing: a range the report does not
offer, or an option value it does not declare, quietly becomes the default.

---

## Checklist

- [ ] Slug in `ReportIdDictionary`
- [ ] Builder in `Services/Reports/Builders`, reading a cache and no database
- [ ] Registered as `IReportBuilder`
- [ ] Added to a page in `ReportPages`
- [ ] Every design system class and Tailwind utility checked against the compiled stylesheet
- [ ] Every Syncfusion property checked against the package
- [ ] Looked at narrow, as a dashboard panel, with its filters hidden
- [ ] `docs/design/report-types.md` updated, since that is the catalogue of record
