# Projections

**Status: built.** Settled in discussion and built in the same session, then extended with what-ifs. This covers where
each kind of money is heading and what cancelling a recurring payment would change: report 8e, Projected account value,
the only report on the Projections page. Projected commitments (8d) was dropped; see
[Projected commitments (8d), dropped](#projected-commitments-8d-dropped).

This document stands on its own. The rules it keeps are those in [Reports and Analysis](reports-and-analysis.md), and
the report it is built on is report 1 in [Report Types](report-types.md). Where it departs from either, it says so and
why.

---

## The question

> Where is each kind of money heading if things carry on as they are?

Every other report looks back. This one looks forward from the open window, and says how far either way a figure could
reasonably run as well as where it is heading. A single line would read as a promise; the band is what keeps it honest.

It belongs to the trend and outlook family, which is why it is numbered 8e.

---

## 8e. Projected account value

### A) Chart

- **One chart per account type**, as tabs, built on report 1: the total of the type's chosen accounts, or of all of them
  where none are chosen. Types are never added together.
- **The three months up to the open window as recorded, then the projection.** A projection of 3, 6 or 12 months
  therefore draws a chart covering 6, 9 or 15 months. With September 2026 open and a 6 month projection, the chart runs
  from June 2026 to March 2027.
- **Three series, all in the type's colour:**
  - **Recorded**: a solid monotonic spline, with a marker on each reading.
  - **Projected**: a dashed monotonic spline with no markers, since none of its points is a reading.
  - **High and low**: a faint spline range area either side of the projection, drawn beneath both lines.
- **Recorded and projected join at the open window**, where the band has no width: nothing about that month is uncertain
  yet. The open window's point is the figure the projection starts from; see [Where it starts](#where-it-starts).
- **The value axis starts at zero**, as report 1's does, unless a debit figure goes below it.
- **Where too little is recorded to project**, the recorded months are shown on their own, with a line saying so.
- **Cancelling payments redraws the projection**, with the projection without cancelling kept beside it; see
  [What-ifs](#what-ifs-cancelling-a-recurring-payment).

### B) Grouping and filters

- **Projection**: 3, 6 or 12 months ahead, 6 by default.
- **No range.** Every range ends at the open window and a projection runs past it, so how far ahead is an option of its
  own rather than a range that breaks that rule.
- **An account filter on each chart**: multi-select within its type, as in report 1.
- **Payments to cancel**: switched on beneath each chart.
- **Tooltips**:
  - a recorded month reads as in report 1
  - the open window gives the starting figure, how many accounts were recorded that month, and each account counted at
    an earlier month's figure, such as "Easy saver: £1,200.00 as recorded in July 2026"
  - a projected month gives the projected figure, its high and its low

### C) The question it answers

> Where is each kind of money heading if things carry on as they are?

### D) Usefulness *(proposed)*: 7/10

| Type | Score | Why |
|---|---|---|
| Savings | 8 | A steady pace gives a narrow band, so the line says something worth acting on. |
| Credit | 6 | Shows a December spike coming and whether debt is building, but spending is lumpy, so the band is wide. |
| Debit | 4 | A float swinging with the pay cycle. A nearly flat line in a wide band is the honest answer, and not much more. |

Held back by needing history, and by resting on the recent past carrying on.

---

## How a projection is worked out

Each month ahead moves by the **pace** plus that month's **shape**. The line is the starting figure plus those movements
added up, and the band is how far monthly wobble could build up either side of it.

### Movements are worked out per account

Every figure below is built from each account's own movements, which are then added up within the type. None is taken
from the difference between two totals, which is how report 3 measures movement.

That matters here in a way it does not in report 3. A total steps up where an account starts counting, and dips where a
snapshot is missing. Report 3 shows that once, and it is the user's to explain or record. A projection would repeat it:
the shape reads the same month from earlier years, so an account added last October with £5,000 would be projected to
gain another £5,000 this October.

**An account only moves across a month where it is recorded at both ends**, so neither artefact exists in the movements.

### Where it starts

**The open window's total, with any account not yet recorded for it counted at its latest earlier figure.** An account
counts from its first recorded snapshot, as in every total, however long ago its latest figure was.

This departs from the rule that nothing is carried forward. At the start of every window some accounts are not yet
recorded, and a projection starting from a partial total would run low by those accounts for its whole length, not for
one month. The open window's point on this chart is therefore the starting figure, and differs from report 1's only
where that month is not fully recorded. Its tooltip names every account counted at an earlier figure.

Where no projection is drawn, the open window is shown as recorded, as report 1 shows it.

### Pace

**Each account's average monthly movement over twice the horizon, added up**: 6 months of history for a 3 month
projection, 12 for 6 months, and 24 for 12 months.

Averaging each account on its own and then adding the averages up, rather than averaging the type's monthly totals,
means a month one account has not been recorded for yet does not pull the pace down for all the others. Where every
account is recorded every month, the two are the same figure.

**A change across a gap is spread evenly over the months it covers**, for the pace and the band only. £300 between April
and July reads as £100 in each of May, June and July. The pace can then be measured however patchily months were
recorded. The shape never spreads a gap, or a December spike would be smeared into November.

### Shape

**How the same month moved in earlier years, against each year's own average.** For each month ahead, and for each of
up to three earlier years where that month is recorded:

1. that month's movement in the earlier year, added up across the accounts recorded at both ends of it
2. less that earlier year's own average monthly movement

The results are averaged across whichever years have one. **Every year recorded counts**: one year is used where only
one is recorded, and two where two are. A month recorded in no earlier year has no shape, and moves by the pace alone.

Each earlier year is the twelve months ending at the open window that many years back. With September 2026 open, last
year is October 2025 to September 2026. Every month ahead, even twelve months out, is compared with a month already
recorded rather than with a projection, which is why the longest projection is twelve months.

**The shape is applied in full.** Averaging across up to three years already tones a one-off down: a December that
repeats survives it, while a one-off repair last October is halved by a second year and cut to a third by a third.

#### Why pace plus shape, rather than a blend

Blending last year's movement with the pace mixes last year's pace in with last year's shape:

| Case | Blend: 0.7 last year, 0.3 pace | Pace plus shape |
|---|---|---|
| Savings: +£200 a month last year, +£400 a month now | £260 a month, well under the current pace | £400 a month, since last year had no shape |
| Credit: flat last year except December +£800 and January −£800, and +£50 a month now | December £575, other months £15 | December £850, January −£750, other months £50 |

Across a full year of recorded months the shape adds up to nothing, since each month is measured against its own year's
average. A twelve month projection therefore ends where the pace alone would take it, and earlier years only decide the
path.

### High and low

**One standard deviation of the type's monthly movements over the lookback, widened by the square root of how many
months ahead.** The movements are each account's spread movements, added up month by month, so money moving between two
accounts of the same type cancels out rather than widening the band.

The square root is how monthly wobble builds up: a figure that wobbles by £100 in a month neither stays within £100 over
a year nor wobbles by £1,200.

| Band after k months | Savings, SD £40, at 12 months | Debit, SD £280, at 12 months |
|---|---|---|
| Constant | ±£40 | ±£280 |
| **SD × √k (used)** | **±£139** | **±£970** |
| SD × k | ±£480 | ±£3,360 |

Debit's line is nearly flat inside a wide band, which is the honest picture of a float swinging with the pay cycle.

### Below zero

**Only debit goes below zero.** A current account can be overdrawn, but savings and what is owed on a card cannot. For
savings and credit the line stops at zero and each month after it carries on from there, since money that has run out
cannot run out further. The band's low stops at zero too.

### Enough history

**Six months with anything recorded for the chosen accounts, anywhere in the lookback**, the open window included. A
projection from six months is less reliable than one from twenty four, and is still made. With fewer, the chart shows
the recorded months and says that not enough has been recorded yet.

The band also needs at least two months of movement to be measured from. Six recorded months only fail to give that
where no account was recorded more than once, and the chart then says the same.

### Worked through

September 2026 open, savings at £10,000, a 3 month projection. Suppose the pace is +£200 a month, the standard deviation
£60, and the shapes are nothing for October, +£50 for November and −£150 for December:

| Month | Movement | Projected | Low | High |
|---|---|---|---|---|
| September | | £10,000 | £10,000 | £10,000 |
| October | +£200 | £10,200 | £10,140 | £10,260 |
| November | +£250 | £10,450 | £10,365 | £10,535 |
| December | +£50 | £10,500 | £10,396 | £10,604 |

November's band is £60 × √2, about £85, and December's £60 × √3, about £104.

---

## What-ifs: cancelling a recurring payment

Beneath each chart, the recurring payments paid from that type's accounts can each be switched on, to ask what the
projection would look like if that payment were cancelled. The projection is drawn again with what each cancelled
payment would have cost kept, and the projection without cancelling stays in view.

### Which payments are listed

- **Linked to one of the chart's accounts**: an open account of the chart's type, following the account filter. A
  payment linked to no account cannot say where its saving would go, so it is left out, and a line above the charts says
  how many were.
- **Not cancelled**, and **costing something within the months projected**.
- **Largest first**, each with its name, the account it is paid from where the type has more than one, and what it costs
  a month as it stands: at today's price, or at its first price where it has not started yet.
- **Nothing is listed where a type cannot be projected yet**, since there is no projection to change.

### What cancelling saves

- **In each month projected, the payment's monthly equivalent, pro-rated by days.** A payment that starts, stops or
  changes price part way through a month counts for the days each price applies, so a price change already entered for
  January counts from January, and one ending in November saves nothing after it. A yearly bill is spread as a twelfth a
  month, since the month it is billed in is not known. This is the pro-rating Reports and Analysis proposes for a figure
  that needs one value for a month.
- **A saving adds to a debit or savings figure, and takes away from what is owed on a card.** Otherwise the two work
  identically.
- **It builds up month on month.** The saving is added to each month's movement before the floor, so cancelling £15 a
  month shows £180 higher, or £180 less owed, after twelve months, and it can never take savings or credit below zero.
- **The band keeps its width**, since cancelling a payment makes the months ahead no more or less certain.
- **The full saving is counted, even for a payment that started recently.** The pace comes from months when a payment
  was being paid, so for a payment that ran through the lookback its whole cost is already in the pace, and keeping it is
  right. A payment that started recently has barely reached the pace, so its saving is overstated. The page says plainly
  that it assumes the saving is kept.

### Chart

- **Nothing switched on**: exactly as above.
- **Something switched on**:
  - **High and low** and **Projected** follow the what-if, in the type's colour
  - **Without cancelling** is the projection as it was, as a dashed line in a muted colour, with no band
  - both start from the open window's figure, and **Recorded** is unchanged
- **Tooltips**: a what-if month adds how far it is from the projection without cancelling, such as "£180.00 more than
  without cancelling". A month without cancelling gives only its figure.

### Beneath the list

- **When anything is switched on, what it adds up to**: "Cancelling these saves £45.00 a month, £540.00 more by March
  2027", or "£540.00 less owed" for credit. The monthly figure adds up the payments' costs as listed. The end figure is
  the gap between the two lines as drawn, so it stays right where a line meets zero.
- **Always**: "This assumes you keep what each cancelled payment would have cost."

### Filters

- **Payments switched on travel with the refresh**, as every filter does, so they survive changing the projection, and
  reset when the page is reloaded. A payment hidden by the account filter is no longer listed, so it is switched off
  again when its account is shown.
- **Each list only changes its own chart.** A payment is paid from one account, which is one type, so a saving is never
  added across types.

---

## Projected commitments (8d), dropped

The what-ifs replace it. A chart of what commitments will cost could only draw today's figures, flat, for the whole
projection:

- **what a recurring payment is for is not recorded**, so nothing says how it might change
- **a subscription's future price is unknown**, and could go either way
- **a direct debit, PCP or finance payment does not change** at all

A price change already entered is the only thing known about the future, and the what-ifs count it.

---

## Rules it keeps

- **Never added across types.**
- **Closed accounts are left out**, from the start figure, the history and every movement.
- **An account counts from its first recorded snapshot.**
- **Recorded months are shown as report 1 shows them**, with no point where nothing was recorded.
- **Credit reads the other way round**, with report 1's reminder that lower is better.
- **Cancelled payments cost nothing**, so they are never offered as a what-if.

## Where it departs, stated deliberately

- **Movements are per account, not between totals**, so an account starting or a missing snapshot is never projected
  forward.
- **The starting figure carries accounts forward**, so a month part way through being recorded does not pull the
  projection down.
- **A change across a gap is spread** for the pace and the band.

---

## Foundation changes it made

- **A spline range area style**, drawing a band between a low and a high at each point, which a point can now carry.
- **A projected series**, drawn dashed and with no markers.
- **A notice on a time series chart**, for something it could not draw.
- **A shared sample standard deviation**, used by the wobble behind reports 8b and 8c as well as by the band.
- **Switches beneath a chart**, posted with the report's filter and read by the report refresh as the pickers are.
- **A message above a report's tabs**, for something about the report as a whole.
- **A monthly cost pro-rated by days**, for a payment in a given month.
- **Adjustments to a projection**, one for each month ahead, added before the floor.
- **8e reads the commitments data** as well as the positions data, and takes recurring payments in its filter.
- **The Projections page is live** in the Reports rail and the catalogue.

---

## Open questions

- **A 3 month projection counts part of the season twice.** Its pace is measured over six months, which do not cancel the
  season out the way twelve and twenty four do, and the shape then adds the season again. For a card that rises £800
  every December and clears it every January, with December open, the pace is +£133 a month: January is projected at
  +£133 − £800, and February and March rise by £133 each when the card is really flat. Taking each lookback month's
  shape out of its movement before averaging would fix it.
- **The pace rests on each account's two end readings.** An average of monthly movements always comes to the change from
  the lookback's first reading to its last, divided by the months between, so every reading in between cancels out. A
  current account read just before payday at one end and just after at the other moves the whole projection. A line
  fitted through every reading in the lookback, or smoothing before averaging, would use all of them.
- **The band includes seasonal swings.** A strongly seasonal type gets a wider band than its predictable months need.
- **A month part recorded at the open window** still counts towards the band, lower by the accounts not yet recorded,
  which can widen it slightly.
- **An account added part way through the lookback** has its pace measured over the few months it has.
- **A carried forward figure can be any age.** An account not recorded for a year still counts at its last figure.
- **Spreading a gap evenly narrows the band** slightly, since a gap's months cannot differ from one another.
- **The near months of different projections disagree**, since each measures its pace over a different stretch.
  Switching from 3 months to 12 moves the first three.
- **Once a line reaches zero the shape no longer adds up to nothing**, since the months after carry on from zero.
- **The Dashboard verdict and a projection can disagree.** The verdict weighs how the recorded months have moved, while a
  projection's pace rests on each account's two end readings and is not smoothed. The projection never votes on the
  verdict, so the two are free to differ.
- **A recently started payment's saving is overstated**, since its cost has barely reached the pace. Accepted, and said
  on the page.
- **A yearly bill is spread evenly**, so cancelling one shows a steady rise rather than a step in the month it would have
  been billed, while the shape may still draw last year's dip in that month.
- **The summary's monthly figure uses prices as they stand**, while the lines use the prices entered for each month, so
  the two can differ where a price change is already entered.
- **Payments switched on reset when the page is reloaded**, as every filter does.
- **Every threshold is a starting point**, to tune against real data: twice the horizon, three years, six months, and
  one standard deviation widened by the square root.
- **The 6 month default** was chosen while building.
