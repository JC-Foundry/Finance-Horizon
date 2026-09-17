## 1. Account value over time

**Status: agreed.**

One of the rawest reports: the data as recorded, added up within a type, with no analysis or projection.

### A) Chart

- **One chart per account type** the user has: savings, debit and credit. Each draws **one spline area: the total of
  that type's chosen accounts**, or of all of them where none are chosen. What the figure means changes between types,
  so types never share a chart or a total. The credit chart says that lower is better, rather than inverting its axis.
- **Monotonic spline**, so the curve never overshoots between readings. A peak or a dip only ever appears where a
  figure was actually recorded; the default spline can invent one that never happened.
- **A marker on each reading.** The reading is the fact, and the curve only joins them.
- **The value axis starts at zero**, since this is a view of level, and an axis fitted to the data makes a small
  wobble look dramatic.
- A month is only left out when none of the chart's counted accounts was recorded for it, and the area joins across
  the gap.

### B) Grouping and filters

- **An account filter on each chart**: multi-select, offering only that chart's type. Choosing a single account shows
  that account on its own.
- **Range**: one for the whole report, every range offered, 12 months by default.
- **Notes in the tooltip**: hovering over a reading shows the notes recorded against it, each with its account's name,
  since a total can gather notes from several accounts.

A total raises three decisions, all agreed:

1. **A month missing one account's snapshot still has a total**: whatever was recorded, added up. Reports show the
   data as it stands, and a missing snapshot is the user's to record. The tooltip says how many of the counted
   accounts the total holds, such as "2 of 3 accounts", so a dip from a missing figure can be told apart from a real
   fall.
2. **An account starts counting from its first recorded snapshot.** Counting from the start of the range would treat
   an account added without its history as missing from every earlier month. The step up where tracking begins is
   labelled on the chart, such as "Savings account added", or it reads as money gained.
3. **Closed accounts are left out entirely**, following the rule every report obeys. Counting them until they closed
   would put a step down that reads as losing money. The cost, accepted, is that past totals change when an account is
   closed.

### C) The question it answers

> Where does each kind of money stand, and which way is it heading?

Descriptive rather than interpretive: the three trajectories the verdict is read from, not the verdict itself.

### D) Usefulness: 8/10

| Type | Score | Why |
|---|---|---|
| Savings | 9 | Total savings is the line the product exists to show. |
| Credit | 7 | Total owed creeping up is a real early warning. |
| Debit | 5 | Still swings with the pay cycle and the recording convention, but a total cancels out moves between current accounts. |

The closest chart to the core question, and rule-safe because nothing is ever added across types.

### Foundation changes it needs

- **A spline area style**, drawn as a monotonic spline.
- **Notes in the positions data**, carried on a plotted point with each note's account name, so the tooltip can show
  them.
- **More than one account in a filter.** The filter currently narrows to a single subject. One list of chosen accounts
  is enough: each chart's filter only offers its own type, so each chart takes the chosen accounts of its type and
  totals all of them where none were chosen.
- **A total within a type**, applying the three decisions above, and shared with the Dashboard rather than worked out
  by this report alone.

## 3. Month-to-month movement

**Status: agreed.**

### A) Chart

- **Columns, one chart per account type**, laid out as in report 1. A rise sits above zero and a fall below it.
- **Coloured by whether the movement is good news**, not by account type: success for an improvement, danger for a
  worsening. Reversed for credit, where a rise is more owed. That is the meaning the theme already gives those colours.
- **A column is left out where either end has nothing recorded at all**, so a column labelled June never holds the
  change from April.

### B) Grouping and filters

- **An account filter on each chart**: multi-select within its type, as in report 1.
- **Range**: one for the whole report, every range offered, 12 months by default. A monthly range gives a column per
  month. A rolling year range gives a column per year, measured from the anchor month in one year to the next.
- **Tooltip**: the change, the two totals it is measured between, and the month's notes with their account names. How
  many accounts each total holds, as in report 1.

Decisions, all agreed:

1. **A movement is the difference between the two totals as recorded**, following report 1: a missing snapshot is the
   user's to record, and the report shows the data as it stands. A missing account therefore shows as a fall, and as a
   rise once it is recorded. No movement is worked out where either total has nothing recorded at all.
2. **Its own report**, not a switch on report 1. The design doc argues movement is where the information is, so it has
   its own place in the catalogue.
3. **Colour means good or bad news**, not account type.

### C) The question it answers

> Am I building or drawing down, and by how much?

Movement is the closest thing to income the data holds, but it mixes saving, spending and interest, so the wording
never calls it a savings rate.

### D) Usefulness: 8/10

| Type | Score | Why |
|---|---|---|
| Savings | 9 | Putting money away, the healthiest habit, shows as a column every month. A £500 transfer shows here as a rise and on debit as a fall, rather than cancelling out. |
| Credit | 7 | A run of worsening columns is debt building up. |
| Debit | 3 | Month-to-month change in a current account is mostly the pay cycle. |

### Foundation changes it needs

- **Movement across spans**: each column is plotted at the end of a span from the range's periods, measured from the
  reading before it.
- **Colour per column from good or bad news**: a series needs to know whether a rise is an improvement, and the chart
  colours each column from its sign.
- **The same total within a type** as report 1, and the same notes in the tooltip.

## 4. Year-on-year comparison

**Status: agreed.**

### A) Chart

- **One chart per account type**, as before.
- **One spline per year**: the current rolling year solid, and *(proposed)* each earlier year fainter the further back
  it is. Monotonic, as in report 1. No areas, since overlapping fills would hide one another.
- **The months along the bottom are this year's**, and every earlier year is drawn against the same months, so
  September sits over September.
- A month with nothing recorded is left out of its own year's line, and the line joins across.

### B) Grouping and filters

- **An account filter on each chart**: multi-select within its type. Totals follow report 1.
- **Range**: always the rolling twelve months ending at the open window's month, or calendar years if that kind of
  range is added later.
- **Earlier years**: up to three overlaid. *(Proposed)* One by default.
- **Tooltip**: each year's figure for the month, and how far this year is from each.
- An earlier year with nothing recorded draws no line, rather than an empty entry in the legend.

Decisions, all agreed:

1. **Rolling twelve months**, or calendar years if that kind of range is added later.
2. **Splines rather than grouped columns**: the shape of the year matters more than any single month.
3. **Up to three earlier years.**

### C) The question it answers

> Am I ahead of or behind where I was this time last year?

Comparing the same point in the year takes out the season, such as a December spike on the card, and much of the
recording convention's effect.

### D) Usefulness: 6/10

| Type | Score | Why |
|---|---|---|
| Credit | 7 | Shows whether this December is worse than last, which a plain trend blurs. |
| Savings | 6 | Report 1 already shows the trajectory, so overlaying the year adds less. |
| Debit | 5 | Its best report: comparing the same point in the year cancels much of the pay cycle. |

Held back by needing thirteen months of history before it shows anything, and by reports 1 and 3 covering much of it.

### Foundation changes it needs

- **A spline style**, monotonic, alongside the spline area.
- **A report-specific filter option**: how many earlier years to overlay. The filter so far holds only a range and
  accounts.
- **Earlier years drawn against this year's months**: each earlier year's points are moved forward by whole years to
  line up, while the tooltip still says which year a figure belongs to.
- **Styling per series**, so an earlier year can be drawn fainter.

## 5. Account comparison

**Status: agreed.**

Each account on its own, compared with the others of its type. Its own report, shown on the Accounts page beside
report 1's totals.

### A) Chart

- **One chart per account type**, one monotonic spline per account. No areas, since overlapping fills would hide one
  another.
- **Colours from the charting library's own palette**, not the account type's shades, which run out after three
  accounts. The chart only ever shows one type, so its colours need to tell accounts apart rather than types.
- A month with nothing recorded is left out of that account's line, and the line joins across.

### B) Grouping and filters

- **An account filter on each chart**: multi-select within its type.
- **Range**: every range, 12 months by default.
- **Tooltip**: each account's figure for the month, and its notes.
- *(Proposed)* A type with only one account draws no chart, since there is nothing to compare.

Decisions, all agreed:

1. **Its own report**, on the Accounts page beside report 1.
2. **The charting library's palette.**
3. **Figures as recorded**: no "change since the start of the range" view. Every report so far plots the data as it
   stands.

### C) The question it answers

> Which of my accounts is doing the work, and which is standing still?

### D) Usefulness: 5/10

| Type | Score | Why |
|---|---|---|
| Savings | 6 | Spots a stagnant account, or the one quietly doing all the saving. |
| Credit | 6 | Shows which card the debt sits on. |
| Debit | 3 | Several current accounts wobbling with the pay cycle compare poorly. |

Held back because many people have one account per type, and because report 1 can already show a single account.

### Foundation changes it needs

- **A series with no colour of its own**, left to the charting library's palette. Every series currently falls back to
  a theme colour.
- **More than one report on a page**: this one shares the Accounts page with reports 1 and 8a.

## 6. Recurring payment cost over time

**Status: agreed.**

The leading indicator: what is contracted to happen, rather than what has already happened to a balance.

### A) Chart

- **A stacked step area, one layer per recurring payment**, every payment shown however many there are.
- **Step rather than spline**: a price holds until it changes, and a curve would suggest a gradual rise that never
  happened.
- **Stacked**, since commitments are one kind of money and a total of them is legitimate. The top edge is what is
  committed in all.
- **Steps on the day a price changed**, as rates are split by day. Every layer carries a point at every date any
  payment's price changed, so the layers stack cleanly.
- **Plotted as an equivalent in the range's own unit**: a monthly equivalent in a monthly range, and a yearly
  equivalent in a yearly range, so an annual bill never shows as a spike. A yearly equivalent is what the price costs
  over a year: a £10 monthly subscription is £120 yearly, and a £50 yearly subscription is £50 yearly and £4.17 monthly.
- A cancelled subscription's layer ends on the day it was deleted.

### B) Grouping and filters

- **Range**: every range, 12 months by default.
- **Account**: multi-select, narrowing to the payments linked to the chosen accounts. With none chosen, every payment
  shows, linked to an account or not.
- **Payments**: multi-select, to look at some commitments on their own.
- **Hide cancelled subscriptions**, off by default, as the design doc sets out.
- **Tooltip**: each payment's plotted equivalent, and its actual rate as billed, such as "£120 yearly".

Decisions, all agreed:

1. **The equivalent in the range's unit is plotted**, and the actual rate is shown in the tooltip.
2. **Every payment is its own layer**, however many there are.
3. **No grouping by account.** An account filter narrows the payments instead.
4. **Multi-select filters** for both accounts and payments.

### C) The question it answers

> What am I committed to paying, and is it creeping up?

### D) Usefulness: 9/10

The design doc calls pairing commitments with the account trajectories the strongest thing this dataset can do. It
warns months before a savings line flattens, it is historically honest because it reads the rate history, and the
account type rules never come into it. Held back only by depending on prices being kept up to date.

### Foundation changes it needs

- **The commitments data**: recurring payments, deleted ones included up to the day each was deleted, with their rate
  timelines and monthly and yearly equivalents worked out once when loaded.
- **The `PaymentOccurrence` pass**, which the equivalents depend on.
- **A stacked step area style.** The charting library has one.
- **Points at every change date** across all layers, added by the report so the stack lines up.
- **A report-specific filter option** for hiding cancelled subscriptions, as report 4 needs for earlier years.

## 7. Recurring payment breakdown

**Status: agreed.**

What the commitments running today add up to, and where that total goes.

### A) Chart

- **Two views of the same report**, switched by a filter option rather than built as two reports:
  - **A doughnut**, with the total in the middle. Reads well for a handful of payments.
  - **Horizontal bars, largest first**, with the total above them. Stays readable however many payments there are.
- **The total is shown prominently**, such as "£312 a month". Commitments are one kind of money, so their total is
  legitimate.
- **Every payment is shown**, as in report 6.

### B) Grouping and filters

- **Today only.** The rates running today; there is no range.
- **View**: doughnut or bars.
- **Unit**: monthly or yearly equivalent, since there is no range to decide it. The tooltip shows the actual rate as
  billed, as in report 6.
- **Account**: narrows to the payments linked to the chosen account, as in report 6.
- No option to hide cancelled subscriptions: a cancelled subscription costs nothing today, so it never appears.

Decisions, all agreed:

1. **Doughnut and bars as two views of one report.** One report with a view option is simpler than two, since the
   filter already needs report-specific options for reports 4 and 6.
2. **Today only.**
3. **A monthly or yearly switch.**
4. **Cancellation what-ifs later**: switching payments off to see what cancelling them would save is the design doc's
   "free today" projection, and belongs with the outlook reports.

### C) The question it answers

> Where does my £X a month of commitments go?

### D) Usefulness: 7/10

Actionable, simple and rule-safe, and **the one report useful from the first day**: it needs rates, not months of
snapshots. Held back by being a single moment rather than a trend; report 6 is what shows commitments creeping up.

### Foundation changes it needs

- **A report with no range.** A definition currently has to offer at least one.
- **Report-specific filter options** for the view and the unit.
- **The category chart drawn in both styles**, doughnut and bars, with a total alongside.
- **The commitments data** from report 6.

## 8. Trend and outlook

A family rather than one report: rolling averages, direction, unusual movements and projected commitments. Each is
taken on its own. This is where the data stops being plotted as recorded and starts being interpreted, which is what
the family is for.

## 8a. Rolling average per account type

**Status: agreed.**

### A) Chart

- **One chart per account type**, as in report 1.
- **The rolling average as a solid monotonic spline**, drawn over **the actual total**, faint. *(Proposed)* The total
  as a faint spline area, as report 1 draws it. Showing both keeps the smoothing honest, since what was smoothed stays
  in view.
- **The faint total stays even though report 1 draws the same total on the same page**: having it beneath the average
  makes the two easier to compare.

### B) Grouping and filters

- **An account filter on each chart**: multi-select within its type. Totals follow report 1.
- **Window**: a choice of how many months each point averages: 3, 6 or 12. *(Proposed)* 3 by default.
- **Range**: monthly ranges only, 12 months by default. A rolling average across yearly readings means little.
- **The first points average months from before the range**, which the cached data already holds.
- **Tooltip**: the average, the actual total, and how many months the average covers.

Decisions, all agreed:

1. **The actual total is drawn faintly beneath the average**, even on the same page as report 1.
2. **The window is a choice**, not fixed.
3. **Monthly ranges only.**
4. **A window averages whatever months it holds**, following totals adding up what was recorded. A point is only left
   out where nothing was recorded anywhere in its window.

### C) The question it answers

> Underneath the month-to-month noise, which way is each kind of money really heading?

### D) Usefulness: 8/10

| Type | Score | Why |
|---|---|---|
| Debit | 8 | Finally makes debit readable: the design doc calls it a float swinging around a working level, and this shows the level. |
| Credit | 7 | Smooths one-off spending spikes, to show whether debt is really growing. |
| Savings | 6 | Savings are already smooth, so averaging adds little. |

Held back by needing a window's worth of history before its first point.

### Foundation changes it needs

- **Style and emphasis per series, not per chart.** A chart currently has one style for every series; this one draws
  a faint area and a solid spline together, as report 4 draws earlier years fainter.
- **A report-specific filter option** for the window.
- **A rolling average over a type's totals**, reading months before the range where the window reaches back.

## 8b. Direction: the verdict

**Status: agreed.**

The design doc's verdict made visible: whether each kind of money is rising, flat or falling. More a statement than a
chart, and the first report built mainly from blocks other than charts. Shown on the Dashboard and at the top of
Financial Verdicts, not as a page in Reports.

**A tile states the direction every verdict states for its type**, judged by the same votes from the same findings; see
[One direction per subject](question-catalogue.md#one-direction-per-subject). It used to be a measurement of its own, one
smoothed series judged over a year, and was labelled as such so it would not be mistaken for the considered answer. That
did not stop it contradicting the cards beneath it: measured against real data it read savings as flat above answers
that all said they were falling.

### A) Presentation

- **Three tiles**, one each for savings, debit and credit. Each shows a direction (rising, steady, falling, or no clear
  direction), the headline figure and months the short answers quote, a line where the direction leaned on the recent
  months or turned recently, and a small sparkline of the type's rolling average from report 8a.
- **Colour follows good or bad news**, reversed for credit, as in report 3.
- **No verdict sentence.** The tiles speak for themselves, and the answers beneath them say the rest.

### B) Grouping and filters

- **None.** A tile takes no filters at all.
- **No account filter.** The verdict is about all of someone's money, and excluding an account would weaken it.
- **"Not enough history yet"** until there is enough to judge by.

### How a direction is judged

*This was how a tile judged direction on its own. Tiles now take a verdict's result, whose rule is in
[Question Catalogue](question-catalogue.md#from-findings-to-a-dimensions-result); the direction signals behind it still
judge a single series as set out here.*

- **On the rolling average** from report 8a, not the raw totals, so debit's swings with the pay cycle are smoothed
  first.
- **Rising or falling only when the type moved further across the window than half its usual monthly swing, widened by
  the square root of the months, allows for.** Otherwise it is flat. The square root is how monthly wobble builds up, as
  it is when a projection's band is drawn: setting the average movement against a single month's swing instead asks
  the whole move to beat that swing once for every month, so the bar rises with the window and a real year-long drift
  reads as flat.
- **The standard deviation is of the movements, not the values.** A savings total climbing steadily has values spread
  far apart purely because it is climbing, so measuring against the values would call a strong trend flat. The spread
  of the movements measures how much the figure normally wobbles from one month to the next.
- **The wobble is measured over the last 12 months**, never less, because a short window holds too few movements for a
  stable measure. The tile's window is now that same year, so the two coincide here; elsewhere, where a shorter window
  is judged, the baseline is still the full year behind it.
- **Half a standard deviation**, a starting point to be tuned against real data. It was one, until cards owing £947 more
  across a year and £491 more across three months both read as steady.

Worked through:

| Type | Monthly movements | Moved in all | Typical wobble | Has to beat | Direction |
|---|---|---|---|---|---|
| Savings | +£180, +£220, +£200 | +£600 | £40 | £35 | Rising: it moved far further than three months of wobble. |
| Debit | +£300, −£250, +£100 | +£150 | £280 | £242 | Flat: the move is lost in the wobble. |

The line is half the swing, widened by the square root of three: £40 becomes £35 and £280 becomes £242.

A steady saver reads as rising and a current account swinging with the pay cycle reads as flat, with nothing tuned by
hand for either.

Decisions, all agreed:

1. **The direction is the verdict's**, so a tile and the answers beside it can never disagree.
2. **No verdict sentence.**
3. **No account filter.**
4. **No choice of window.**

### C) The question it answers

> Am I financially stable, increasing wealth, or trending downwards?

### D) Usefulness: 9/10

The product's reason for existing. Held back by risk rather than value: a confidently wrong verdict does more harm
than none, and everything rests on how flat is judged.

### Foundation changes it needs

- **Blocks other than charts**: a tile carrying a direction, a change and a sparkline.
- **A direction judged per type**, built for the Dashboard from the same rolling average as report 8a.

## 8c. Unusual movements

**Status: agreed.**

Months that were not normal, measured against the same idea of normal wobble as report 8b. Shown on the Movement page,
beside reports 3 and 4.

### A) Presentation

- **Two lists**, newest first:
  - **per account**: a single account's movement that was out of the ordinary
  - **per type**: a type total's movement that was out of the ordinary
- Each entry gives the month, the account or type, the movement, how unusual it was, such as "about three times its
  usual movement", and any snapshot notes from that month.
- **A standalone report**, not markers on the other charts.

### B) Grouping and filters

- **Range**: every range, 12 months by default.
- **An account filter per type**: multi-select, as elsewhere. The per-type list totals the chosen accounts, following
  report 1.
- **A movement is unusual beyond two standard deviations** of the monthly movements.

### How a movement is judged

- *(Proposed)* **On raw movements**, not the rolling average. Smoothing would hide exactly the single-month spike this
  report exists to find.
- *(Proposed)* **Against the 12 months before the month**, not including it, so a spike does not inflate the wobble it
  is measured against.
- **A movement needs a figure at both ends.** For a single account, a month either side of a gap has no movement. For a
  type total, a missing snapshot shows as a fall, as it does in report 3, and may well be flagged.
- *(Proposed)* **Not judged until there are around six earlier movements** to measure normal by.

Decisions, all agreed:

1. **A standalone list.**
2. **Per account and per type, as two separate lists.**
3. **Two standard deviations**, fixed.
4. **No link to History.** An unusual movement may be perfectly genuine. It can reveal a mistyped figure, but it is
   never presented as a mistake.
5. **On the Movement page.**

### C) The question it answers

> What happened that was not normal?

### D) Usefulness: 6/10

Good for explaining spikes, especially alongside notes, and a mistyped figure tends to show up here. Held back by not
answering the core question, by needing about a year of history to know what normal is, and by the risk of noise if
too much is flagged.

### Foundation changes it needs

- **A list block**, the first report output that is neither a chart nor a tile.
- **The same measure of normal wobble** as report 8b, applied to raw movements and to single accounts as well as type
  totals.

## 8d. Projected commitments

**Status: deferred.**

What commitments will cost over the coming months, from today's rates and any scheduled future rates. Deferred along
with projections and "what if" modelling as a whole, including the cancellation what-if from report 7, which will be
designed together later.

## Pages

**Status: agreed.**

Reports are grouped into pages, and each page is an entry in the Reports rail.

| Rail entry | Reports |
|---|---|
| Overview | None. The catalogue: it lists the reports and the questions they answer, and summarises nothing, as the information architecture sets out. |
| Accounts | 1. Account value over time; 5. Account comparison; 8a. Rolling average per account type |
| Movement | 3. Month-to-month movement; 4. Year-on-year comparison; 8c. Unusual movements |
| Recurring Payments | 6. Recurring payment cost over time; 7. Recurring payment breakdown |
| Projections | None yet. Drawn disabled in the rail until projections are designed. |

**The Dashboard carries report 8b**, the verdict, which appears nowhere in Reports.

**Each report is its own partial on its page, with its own filters.** The reports sharing a page do not share ranges:
on Accounts, report 8a only takes monthly ranges while reports 1 and 5 take every range, and on Movement, report 4 takes
none at all. Account filters stay on each chart, as agreed per report.

**Changing a filter refreshes that report alone**, not the page. Filters are never part of the page's address or query
string: they travel with the refresh. The refresh is one shared mechanism, reused by every report page rather than
written for each.

**A report with a chart for each type shows them as tabs**, one type at a time across the full width, rather than side
by side. Three charts do not divide evenly into two columns, and three columns leave too little width for a year of
months. The tab chosen stays open when the report refreshes.

## Summary

| # | Report | Page | Status | Usefulness |
|---|---|---|---|---|
| 1 | Account value over time | Accounts | Agreed | 8 |
| 3 | Month-to-month movement | Movement | Agreed | 8 |
| 4 | Year-on-year comparison | Movement | Agreed | 6 |
| 5 | Account comparison | Accounts | Agreed | 5 |
| 6 | Recurring payment cost over time | Recurring Payments | Agreed | 9 |
| 7 | Recurring payment breakdown | Recurring Payments | Agreed | 7 |
| 8a | Rolling average per account type | Accounts | Agreed | 8 |
| 8b | Direction: the verdict | Dashboard | Agreed | 9 |
| 8c | Unusual movements | Movement | Agreed | 6 |
| 8d | Projected commitments | Projections | Deferred with projections and what-ifs | |
