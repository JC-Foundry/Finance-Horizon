# Reports and Analysis

**Status: in progress.** This is a discussion written up, not a settled design. The shape of the section, the
rules every report obeys, the filters and how recurring payments are read over time are reasonably firm. The
foundation beneath the reports is proposed and not yet built. The catalogue itself is not written, and several
questions below are genuinely open.

What this settles is what the data can be asked, what it must never be asked, and the handful of rules every
report has to apply the same way. The foundation and its patterns come first; the catalogue, and the design of
any individual report, come after.

---

## The question the section exists to answer

> Am I financially stable, increasing wealth, or trending downwards?

That is the reason the product exists. It is deliberately a step back from individual transactions: the
landing page sells "does not track individual transactions" as the point, so reporting has to earn its keep
from a thin, wide dataset rather than a rich one.

Everything here is read-only. Reports interpret the record; History is the record.

---

## What the data actually is

A **monthly series of point-in-time positions**, one figure per account per month:

- debit and savings accounts carry a balance
- credit accounts carry a clearing amount, being what is owed to clear the card

Alongside it, a set of **recurring commitments with a temporal price history**, so what a payment cost and
when that changed is answerable, and **notes** attached to individual snapshots.

What there is not: transactions, categories, income, budgets or targets. Currency is still implicit.

---

## The governing rule: never sum across account types

**General guidance rather than an absolute, but the default.** The precise form is *never summed*, not
*never together*:

- an **individual account** is always legitimate
- a **total within a type** is always legitimate
- a **total across types** is where it stops

That leaves room for all three types in one frame, as three lines, small multiples or a composition, so long
as no single figure is their sum. The types stay legible and the eye does the comparing rather than the
arithmetic.

### Why

Each type means something different:

- **Savings** is accumulation. Up is wealth.
- **Debit** is float. Up is not wealth, it is only unspent; down might be a transfer to savings, or spending.
- **Credit** is obligation, and reads in the opposite direction.

The concrete case: moving £500 from a current account into savings nets to **zero** in a combined graph. The
single most important healthy behaviour in the product is invisible unless the types are kept apart. Mixing
them does not merely blur the picture, it deletes the thing worth seeing.

### The consequence, stated deliberately

Followed through, this means **Financial Horizon has no net worth figure**, since that number is exactly the
mixed one. Most finance applications lead with it.

Omitting it is defensible on more than taste. The level of a combined position is arbitrary by up to a
month's pay depending on a preference (below), and the credit figure means different things for someone who
clears their card than for someone carrying a balance. A net worth built on those two would be confidently
wrong, and a footnote does not fix a number people read at a glance.

**This must stay a stated decision rather than an unbuilt feature**, or it gets added later to fill a gap on
the dashboard.

### Stacked and composition charts

A stacked chart's top edge is a sum, and a pie is a composition, so both draw a total whether or not the number
is printed. They are therefore tools for **recurring payments**, where a total is legitimate and the question
is which commitments take up a sizeable share.

Across account types they are **never used with credit**. Whether debit and savings may share a stack is
undecided: it does less damage than a net figure, since the bands still show money moving between them, but
its top edge is still the combined position.

---

## The verdict is a pattern, not a number

With no single figure, the answer to the core question is read across three trajectories:

| Savings | Debit | Credit | Reading |
|---|---|---|---|
| rising | flat | flat | Building. The good case. |
| flat | rising | rising | Living on credit while the float inflates. Warning. |
| falling | flat | flat | Drawing down. May well be deliberate. |
| flat | falling | rising | Sliding. |

This is arguably a better answer than a number: it says *why* things are as they are, where a single figure
only says *that* they are.

### How a direction is judged

A type is **rising or falling only when it moved further across the window than half its usual monthly swing, widened
by the square root of the months, allows for**; otherwise it is flat. Both are read from the type's rolling average
rather than its raw totals, and the standard deviation is measured over the last 12 months.

**The square root is how monthly wobble builds up**, as it is when a projection's band is drawn. An earlier form of
this rule set the *average* monthly movement against a single month's swing, which asks for the whole move to beat
that swing once for every month in the window. The bar therefore rose in step with the window, and a figure swinging
by £565 a month had to move £6,787 across a year before it could be called anything but flat. Real year-long falls
read as steady. Judged against the square root instead, a six month fall of £1,518 against a £566 swing is a fall,
while the same figure ending the year where it started is still correctly flat.

The spread is of the movements, not the values. A total climbing steadily has values spread far apart purely because
it is climbing, so measuring against them would call a strong trend flat, whereas the spread of the movements is how
much the figure normally wobbles. A steady saver therefore reads as rising, and a current account swinging with the pay
cycle reads as flat, without a threshold being set by hand for either.

**Half a standard deviation, not one.** At a whole standard deviation, cards owing £947 more across a year and £491 more
across three months both read as steady, which is not what anyone looking at those figures would call them. Half is
still a starting point, to be tuned against real data. It applies to direction only: comparisons keep the whole usual
swing as their line, since setting an average over a stretch against a single month's swing already calls a difference
readily, and an unusual month keeps two standard deviations, since at one it would be one month in three.

---

## Why the level is not meaningful, and movement is

The snapshot convention preference records whether figures are taken before or after payday. It distorts a
combined position, and not in the simple way it first appears.

Worked through, with pay of £950:

- **Recording after payday:** £1,000 in the bank, £800 on the card. Position £200. Correct.
- **Recording before payday:** £50 in the bank, £800 on the card. Position minus £750, when the same person
  will clear the card from pay that has not landed yet.

If pay were constant this would be a fixed offset and the shape of the line would survive it. It is not that
clean: recording before payday subtracts a liability whose funding is deliberately excluded from the assets,
so when card spending spikes the position dips by the whole spike with nothing offsetting it. **The series is
more volatile than the person's finances actually are.**

Two conclusions follow:

- The absolute level of a position is not meaningful in itself and **is not comparable between users**.
- Therefore **only movement carries information**, which is the second reason the section leans on movement
  rather than level.

**Movement is also the closest thing to income that exists here.** With no income recorded, change in
position is the only signal of accumulation or drawdown. It genuinely conflates saving, spending and
interest, so the wording must not call it a savings rate.

---

## Commitments lead, positions lag

Everything above is retrospective. The recurring payment rates are not: they describe what is *contracted
to* happen, and their history says whether fixed outgoings are creeping upward.

"Your commitments cost £140 a month more than two years ago" is a warning that can be acted on, months
before it shows as a flattening savings line. Pairing a leading indicator with a lagging one looks like the
strongest thing this dataset can do, and it needs no snapshots at all.

### Cancelled subscriptions

**Deleting a recurring payment is cancelling it.** A cancelled subscription is plotted up to the day it was
deleted, and nothing after it.

This deliberately differs from closed accounts, which are ignored. A closed account's balance disappearing is
ambiguous: we cannot tell where the money went. A subscription that stops costing money is not ambiguous. The
step down is real, and it is exactly the saving these reports exist to show. It also matches what closing an
account already means: the record stops, and the history stays.

The day it was deleted may be later than the day the payment actually ended, where someone tidies up after the
fact. That is accepted, in the same way a closed account is judged by the day it was closed. Because rates are
split by day, a payment created by mistake and deleted soon afterwards contributes only those few days.

**Deleting a payment leaves its rates in place.** Rates are also deleted one at a time when a past or future
rate was entered by mistake, and those stay out of every report. If deleting a payment took its rates with it,
its real history and its corrections would look the same afterwards. Leaving them in place means a deleted rate
always means one entered by mistake.

A filter can **hide cancelled subscriptions**. Switching it on rewrites the past, since last year's total drops
by whatever was being paid for them then, so it is a view someone chooses rather than the default. It changes
nothing about the present, because a cancelled subscription costs nothing at the end of any range.

### Rates are split by day

A rate change takes effect on the day it happens, not at a month boundary. With £10 from April to 10 September
and £12 from 11 September:

- a chart of **the price itself** steps on 11 September: £10 from April to the start of September, £12 from
  the 11th onwards
- *(proposed)* a figure that needs **one value for the month**, such as a monthly cost column, a share of this
  month or a yearly total, is pro-rated by days: ten days at £10 and twenty at £12 gives **£11.33** for
  September

Every amount is normalised by its occurrence to a monthly and a yearly equivalent, once, when the data is loaded,
so every report agrees on what a payment costs. A chart plots the equivalent matching its range, monthly or yearly,
and shows the actual rate as billed alongside it. A yearly equivalent is what the price costs over a year: £10 a
month is £120 a year, and £50 a year is £4.17 a month.

---

## Filters

Reports take filters from the start. Ranges come from a fixed set, never from one arbitrary date to another.

- **Monthly:** 3, 6, 9 and 12 months, possibly 24.
- **Yearly:** 3, 5, 8 and 10 years, **rolling** rather than calendar: month to month, so September to
  September. A rolling year is never partial, and compares like with like in the same way the ledger's "vs
  same month last year" does.

Calendar years may follow as a third kind of range. That is why a range is a kind and a count, drawn from a
fixed list of allowed combinations, rather than a flat set of names.

**Every range ends at the open window's month**, the month the application is currently asking for. If that
month is not recorded yet it is simply not plotted, like any other gap.

Within a yearly range:

- a **balance** is read every month up to 5 years, and every third month beyond that, with a gap where a month read
  is missing. The years are what the range is *measured* between, not what a balance line draws: a movement across a
  year and a commitment totalled over one need the two ends, but a balance has a figure for every month in between
- a **commitment** is the total across the rolling year
- a **movement** is the change between the year's two ends

**The number in a range is the time it covers, not the points it draws.** With the open window on September
2026:

- **6 months:** a balance line runs from March to September, seven points, and a movement chart has six bars,
  April to September, the first measured from March
- **3 years:** a balance line runs from September 2023 to September 2026, **37 points, one a month**, a movement chart has
  three bars, and commitments are totalled over three rolling years, each October to September
- **10 years:** a balance line runs from September 2016 to September 2026, **41 points, one every third month**

A balance chart and a movement chart of the same range therefore cover exactly the same stretch of time.

**How densely a balance is drawn, and what it is measured between, are different things.** They were the same list
until a yearly range was seen with real history behind it: a three year chart drew four points and threw away
thirty-three recorded months. Up to 5 years every month is drawn; beyond that every third, which is the only place a
recorded figure is passed over and is what keeps a decade readable rather than noisy. The step counts back from the
open window, so the latest month is never the one dropped.

The axis is unaffected: a balance is drawn against dates and labels itself a year apart whatever it plots between
them, which is why this costs the charts nothing.

**Subject.** Depending on the report, a filter narrows to an account or to a recurring payment. Which reports
take which is settled with each report.

---

## Rules every report obeys

**Gaps are not plotted.** A missing May means April joins June directly: no zero, no carried-forward point,
no broken line. The page states that missing snapshots are not plotted. Across two intervals the slope reads
as a two-month move, which is fair.

**Movement charts are the exception.** A bar labelled June that actually holds April-to-June change is
misleading, because the whole premise of the bar is that it is one month. A movement chart omits the bar
rather than showing a double period under a single month's label.

**A total adds up what was recorded.** A month missing one account's snapshot still has a total within its type,
lower by that account's figure. Reports show the data as it stands, and the missing snapshot is the user's to record.
A month is only a gap when none of the accounts counting towards the total was recorded. A movement between two
totals is the difference between them as recorded, so a missing snapshot shows as a fall and then a rise; it is only
left out where either total has nothing recorded at all.

**An account counts towards a total from its first recorded snapshot**, so an account added without its history is
not treated as missing from every month before it. Where an account starts counting the chart says so, or the step
up reads as money gained.

**Closed accounts are ignored.** We cannot tell whether a closed account held money or where that money
went, so it is treated as no longer tracked rather than as a balance that vanished. Cancelled subscriptions
are treated differently; see [Cancelled subscriptions](#cancelled-subscriptions).

**Credit reads in the opposite direction**, as it already does in the ledger.

**Short series are a per-report concern.** A new user has one or two points and a trend line through three
is noise wearing a suit, but how each report behaves there is settled when that report is designed.

---

## The foundation (proposed)

Built before any individual report, because every report and the Dashboard stand on it.

**Data, cached per user.** Reports never query the database themselves. Two sets of data are loaded per user
and cached separately:

- **positions:** accounts, and each account's snapshot series
- **commitments:** recurring payments, deleted ones included up to the day each was deleted, and their rate
  timelines normalised to monthly equivalents

Each carries the snapshot settings its ranges are anchored on. Full history is loaded, so filters are applied
in memory and never form part of what is cached. What is cached is plain, read-only data belonging to
reports, not database entities.

**Five minutes, no invalidation.** The cache expires five minutes after it was loaded, however often it is
read in between, and nothing clears it early. Reports and the Dashboard can therefore lag a snapshot just
recorded, or a preference just changed, by up to five minutes. That is accepted in exchange for not scattering
invalidation calls through every service that writes. If the lag proves to matter, a single hook where
changes are saved could expire a user's data without any service knowing about it.

**The snapshot due prompt does not use it.** It stays on the record cache, which is cleared when a snapshot is
recorded. Otherwise the prompt would outlive the recording by up to five minutes, and its absence would stop
meaning anything.

**A catalogue.** Every report has a fixed slug, which is also its address, and a definition: title, the
question it answers, group, icon, which subject it filters by if any, which ranges it allows, and its default
range. The Reports rail and the index are both built from it.

**Builders.** Each report is built by its own builder from the cached data and a filter. A builder touches no
database, which keeps it cheap and lets the Dashboard reuse it.

**Blocks.** A report is a list of blocks rather than a single chart, because some of the strongest things this
data says are not charts at all: the verdict, a figure, a sentence. A chart is one of a small number of shapes,
and each shape has its own drawing styles:

- a **time series**: named series of dated values, drawn as lines, steps, areas or columns
- a **category** chart: labelled values, drawn as a pie, a doughnut or bars

The shape follows from what the data is, and the style is a choice the report makes, so a pie can never be
asked to draw a time series. A missing month is left out of a series rather than given an empty value, which
is what makes a line join across a gap. A series carries its account type where it has one, which decides its
colour and whether a rise is good news.

**Rendering.** One partial per kind of block, and only the chart partials know about the charting library.
Movement charts use a date axis rather than month labels, so an omitted month leaves a visible empty slot
instead of its neighbours closing up as though they were consecutive.

**Pages and refresh.** Reports are grouped into pages, set out in [Report Types](report-types.md). Each report on a
page is its own partial with its own filters, and changing a filter refreshes that report alone rather than the page.
Filters are never part of the page's address: they travel with the refresh. The refresh is one shared mechanism, so
every report page uses the same one rather than each writing its own.

**Analysis.** Every report is a short chain of shared operations over two kinds of series:

- a **monthly series**, a value per month with a missing month simply absent, for everything read from snapshots
- a **step series**, a value holding from one date until the next change, for everything read from rates

For snapshots the operations are selecting accounts, totalling within a type, sampling at a range's readings,
movements across spans, a rolling mean, shifting by whole years, measuring wobble, judging direction and flagging
unusual movements. For commitments they are normalising a rate to its yearly and monthly equivalents, building a
payment's rate timeline, reading it on a date, and aligning change dates across payments so they stack. Each is pure,
taking data and returning data. A report's builder chooses what goes in and chains them, so a calculation is written
once however many reports use it, and the Dashboard reuses the same ones.

---

## What blocks specific reports

**`PaymentOccurrence` needs a pass, and now blocks the foundation.** Monthly equivalents are worked out when the
commitments data loads, so every member should make its divisor obvious. `BiAnnual` fails in both directions,
and `Biennial` is no better in ordinary speech; `SixMonthly` cannot be misread. `Daily` is worth questioning,
since it is unclear what is billed daily, and **fortnightly** is a real gap that currently has to be mis-filed.
Stored values are development data, so members can be renamed or renumbered without a migration.

**Credit holds no outstanding balance.** Only the clearing amount is recorded, so "what if I paid an extra
fifty a month" cannot be answered. This is a model question, not a reporting one.

**Preference changes are not dated per field.** The audit stamp is on the settings record as a whole, so a
change to any preference moves it. That matters because changing the payday convention puts a step in the
series that we can neither detect nor explain, and changing the snapshot day or the month offset changes
which month a snapshot *belongs to*, and that same change already moves the window every closed account is
judged against. A small history against the two or three fields that alter the meaning of past data would
fix it.

---

## Projections, ordered by what they cost

**Free today.** "If I cancel these three, I save £X a month" is arithmetic on current rates. No new data, no
model change.

**Needs a model change.** Anything about paying down debt needs an outstanding balance that is not recorded.

**Applicability differs by type**, which is a further argument for keeping them apart. Savings has a trend
worth extrapolating. Credit has one, in the other direction. Debit is a float that oscillates around a
working level, and a trend line through it is mostly noise presented as insight. A combined projection would
be meaningless rather than merely imprecise.

---

## Open questions

- **Relative measures.** "What share of my money is in savings", or whether credit is large against the
  assets behind it, compares the types without summing them. Does that sit inside the guidance, or is it the
  kind of thing the guidance exists to discourage?
- **Closed accounts and history.** Excluded from current reports is settled. Whether their *past* is also
  excluded is not. Keeping it puts a step down at closure that reads as losing money; dropping it keeps the
  series internally consistent but means last year's chart changes when an account is closed today. The past
  stops being immutable either way, and that should be a conscious choice.
- **How the catalogue is organised.** By question (are you building, are you coping, are you owing more,
  what are you locked into) or by chart type. The first follows from the core question; the second is how
  most applications do it. A group on each report's definition allows either.
- **Whether the absent net worth figure is confirmed** as a deliberate omission rather than an oversight.
- **Stacking debit and savings together.** Never with credit; whether debit and savings may share a stack is
  undecided.
- **Pro-rating a month's cost by days**, as proposed under [Rates are split by day](#rates-are-split-by-day).
- **Whether a 24 month range is offered.**

---

## Deferred

- The report catalogue itself: which reports exist, how they are grouped, how they are named.
- The design of any individual report, including how each behaves on a short or sparse series, and which
  subject it filters by.
- What the Dashboard shows beyond the verdict, block by block. The verdict itself is set out in
  [Report Types](report-types.md).
- Currency, still implicit throughout.
- Importing historical data is built; reporting over imported months needs no special handling, but a long
  backfill changes what a "short series" means.
