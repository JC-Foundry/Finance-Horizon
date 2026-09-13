# Reports and Analysis

**Status: in progress.** This is a discussion written up, not a settled design. The shape of the section and
the rules every report obeys are reasonably firm; the catalogue itself is not written yet, and several
questions below are genuinely open.

What this settles is what the data can be asked, what it must never be asked, and the handful of rules every
report has to apply the same way. The catalogue, and the design of any individual report, come later.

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

---

## Rules every report obeys

**Gaps are not plotted.** A missing May means April joins June directly: no zero, no carried-forward point,
no broken line. The page states that missing snapshots are not plotted. Across two intervals the slope reads
as a two-month move, which is fair.

**Movement charts are the exception.** A bar labelled June that actually holds April-to-June change is
misleading, because the whole premise of the bar is that it is one month. A movement chart omits the bar
rather than showing a double period under a single month's label.

**Closed accounts are ignored.** We cannot tell whether a closed account held money or where that money
went, so it is treated as no longer tracked rather than as a balance that vanished.

**Credit reads in the opposite direction**, as it already does in the ledger.

**Short series are a per-report concern.** A new user has one or two points and a trend line through three
is noise wearing a suit, but how each report behaves there is settled when that report is designed.

---

## What blocks specific reports

**`PaymentOccurrence` needs a pass.** Its only job in reporting is normalising to a monthly equivalent, so
every member should make its divisor obvious. `BiAnnual` fails in both directions, and `Biennial` is no
better in ordinary speech; `SixMonthly` cannot be misread. `Daily` is worth questioning, since it is unclear
what is billed daily, and **fortnightly** is a real gap that currently has to be mis-filed. Note the values
are int-backed, so any stored row using a removed member becomes invalid: `AccountType` was renumbered once
already with no migration covering it, and this would be a second instance of the same debt.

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
  most applications do it.
- **Whether the absent net worth figure is confirmed** as a deliberate omission rather than an oversight.

---

## Deferred

- The report catalogue itself: which reports exist, how they are grouped, how they are named.
- The design of any individual report, including how each behaves on a short or sparse series.
- What the Dashboard shows, block by block, and how the verdict above is rendered.
- Currency, still implicit throughout.
- Importing historical data is built; reporting over imported months needs no special handling, but a long
  backfill changes what a "short series" means.
