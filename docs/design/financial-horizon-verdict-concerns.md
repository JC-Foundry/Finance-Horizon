# Verdicts — Concerns and Issues

## Scope

This document records concerns and issues with the current verdict system only.

It is **not** a feature backlog and does **not** propose new signals, new verdict questions, or additional reporting features. The focus is on whether verdicts correctly interpret the evidence they already have, whether their wording is accurate, and whether the reasoning shown to the user is trustworthy.

---

## 1. The final verdict must agree with the evidence it cites

The first implementation of **“Is my wealth accumulating?”** returned **Holding**, while the underlying data showed:

- current/debit accounts were broadly steady;
- savings were materially lower;
- recent savings were substantially below earlier periods;
- December 2025 was identified as an unusual high savings month.

The conclusion therefore did not match the evidence being presented.

A bug was subsequently found and patched, after which the same data returned **Not accumulating** with the explanation that savings were being drawn down while current accounts remained steady.

This is an important failure mode to guard against. A verdict can have individually correct signals and still be wrong if the synthesis/aggregation step combines them incorrectly.

---

## 2. Stable data in one account type must not mask material deterioration in another

For a broad verdict such as **“Is my wealth accumulating?”**, a stable current-account position should not automatically neutralise a materially falling savings position.

In the observed data:

- debit/current accounts were broadly stable;
- savings were clearly falling.

Calling the overall position **Holding** flattened two materially different stories into a neutral result.

The verdict needs to preserve the significance of a strong negative movement rather than treating opposing or neutral account-type signals as though they simply cancel each other out.

---

## 3. Anomalies must not accidentally reverse the interpretation

Unusual months are useful context, but identifying an anomaly must not allow it to distort the overall conclusion.

The savings data contained a large positive spike in December 2025. That month was correctly recognised as unusual.

However, because it was an unusually **high** month, treating it as exceptional should make the underlying downward savings trend clearer, not make the series appear more stable.

The direction of an anomaly matters. An unusually positive month and an unusually negative month cannot have the same interpretive effect.

---

## 4. Overlapping evidence must not be mistaken for independent confirmation

Several signals can analyse heavily overlapping periods.

For example, the details report can show:

- the latest 12 months against the previous 12 months;
- the latest 12 months against the same months a year earlier;
- the latest 6 months against the previous 6 months;
- the latest 3 months against the previous 3 months.

These are useful views, but they are not necessarily four independent pieces of evidence. Some are derived from much of the same underlying snapshot data.

If every agreeing comparison contributes equally to confidence, the verdict may become artificially confident because the same movement has effectively been counted several times.

The same concern applies whenever multiple signals are different interpretations of substantially the same period.

---

## 5. Confidence must reflect data coverage as well as agreement

A label such as **“Falling, confident”** should mean more than “several calculations returned Falling”.

Confidence should not become high simply because several overlapping signals agree.

Missing snapshots, short history, sparse observations, or unusually volatile data should reduce how strongly the verdict presents its conclusion, even when the available signals point in the same direction.

Missing data should not automatically prevent a verdict, but it should affect how much confidence can reasonably be placed in it.

---

## 6. Verdict labels must match the exact question being answered

The verdict status should answer the question, not act as a generic good/bad/neutral classification.

Current examples do this well:

- **Is my wealth accumulating?** → **Not accumulating**
- **Are my savings actually growing?** → **Shrinking**
- **Am I becoming more reliant on credit?** → **Not more reliant**

This distinction needs to remain deliberate.

For example, **Not accumulating** is not identical to **Declining**. A person could have broadly stable wealth and therefore not be accumulating, without actually moving backwards.

Likewise, stable credit usage does not mean credit usage is inherently healthy; it only means there is no evidence from the analysed data that reliance is increasing.

---

## 7. The verdict must not claim more than the stored data represents

Credit snapshots currently represent the recorded **clearing amount**, not necessarily the user's total outstanding revolving debt or complete credit position.

Wording such as:

> “what you owe on cards is holding steady”

may therefore be stronger than the underlying data justifies.

The verdict should describe what Financial Horizon actually measures rather than silently broadening that into a different financial concept.

This is especially important because verdict wording sounds authoritative and may be read more literally than chart labels.

---

## 8. Explanations should avoid causal claims that the data cannot establish

Financial Horizon deliberately does not track transactions or spending categories.

A verdict can establish that:

- savings are falling;
- credit clearing amounts are rising;
- recurring commitments are increasing;
- a position is more volatile;
- one period is weaker than another.

It cannot automatically establish **why** those things happened.

For example, **“You are drawing on your savings”** is understandable wording for a falling savings balance, but it should not evolve into claims such as a particular expense, behaviour, or recurring payment *caused* that decline unless the stored data genuinely establishes that relationship.

The verdict system should remain an interpretation of recorded financial positions, not invent a transaction history.

---

## 9. Supporting prose should not merely repeat the badge

Some current wording is slightly repetitive.

For example:

> “You are not becoming more reliant on credit: what you owe on cards is holding steady. What you owe on cards appears to have held steady over the last 12 months.”

Both sentences communicate almost the same evidence.

The headline sentence should answer the question, while the following sentence should add useful evidence, scale, timeframe, qualification, or context rather than restating the same conclusion.

---

## 10. The details report needs clear, natural descriptions of each comparison

The evidence view is valuable because it makes the verdict inspectable, but some generated headings currently read awkwardly, for example:

> “This stretch against the last Over 12 months”

and:

> “Against the same months last year Over 12 months”

The underlying calculations may be correct while the wording makes them harder to understand.

Because this section is effectively the audit trail for the verdict, its descriptions need to make the compared periods immediately obvious.

---

## 11. Repeated contextual statistics can become noise

The details report currently repeats context such as:

> “Usually swings by about £302.36 a month, leaving aside months that stood out”

under multiple period comparisons.

That statistic is useful context, but repetition can make several signal rows look more distinct than they really are and makes the evidence section harder to scan.

The concern is not the existence of the statistic; it is ensuring the details view communicates the reasoning hierarchy clearly instead of presenting every repeated value as another separate reason for the conclusion.

---

## 12. Mixed evidence should remain visibly mixed

Signals are expected to disagree sometimes.

That disagreement is meaningful and should not automatically be averaged away into a neutral-looking answer.

Examples include:

- current direction falling while the smoothed direction remains flat;
- short-term improvement while the 12-month position remains worse;
- stable debit accounts alongside declining savings;
- historical improvement while the projection points the other way.

A sophisticated verdict should reflect whether evidence genuinely converges, is mixed, or is insufficient rather than forcing every set of inputs into a single apparently certain direction.

---

## 13. The details view must remain an explanation of the verdict, not a data dump

The expandable **“How this was reached”** section is an important part of the verdict design.

Its purpose is to show:

1. what evidence mattered;
2. what each piece of evidence said;
3. how strongly it supported the conclusion;
4. where the user can inspect the underlying report.

The section becomes less useful if it simply lists every available calculation without making clear why the final verdict followed from them.

The key trust requirement is that a user should be able to expand a verdict and reasonably say:

> “I can see why Financial Horizon reached that conclusion.”

---

## 14. The same input data should produce internally consistent verdicts

Related verdict questions may legitimately produce different labels because they answer different questions, but they should not contradict each other without an explainable reason.

For the current example:

- **Is my wealth accumulating?** → **Not accumulating**
- **Are my savings actually growing?** → **Shrinking**
- current accounts → broadly steady

These conclusions fit together.

A problem would exist if, from the same snapshots and timeframe, one verdict described savings as shrinking while another broad verdict treated savings as steady without showing why its interpretation differed.

Consistency between related verdicts is therefore an important sanity check on the system.

---

## Summary

The main concern with verdicts is not whether Financial Horizon has enough calculations. It already has multiple useful ways of interpreting the same financial history.

The risk is in the **synthesis layer**: turning those calculations into a conclusion that is proportionate, semantically accurate, internally consistent, and no more certain than the evidence allows.

A trustworthy verdict should therefore:

- agree with the evidence shown beneath it;
- avoid allowing neutral data to hide material deterioration elsewhere;
- handle anomalies according to their direction and effect;
- avoid double-counting overlapping evidence;
- make confidence reflect data quality and coverage;
- answer the exact question being asked;
- describe only what the stored data actually represents;
- avoid unsupported causal claims;
- use concise, non-repetitive prose;
- make its audit trail understandable;
- preserve genuine disagreement between signals;
- remain consistent with related verdicts derived from the same data.

---

# Verification against the recorded data

**Status: checked against the running application on 2026-09-16.** Every figure below was read from the History
ledger and the Reports pages. The direction arithmetic was reproduced independently from the ledger figures and
agrees with the application to the penny, so the findings are about what the method does, not about a
miscalculation.

Individual account names are deliberately left out. The type totals are what every signal reads, and they are what
the argument rests on.

## What was looked at

The whole recorded history, August 2020 to the open window of August 2026; the Accounts, Movement and Recurring
Payments pages; the Dashboard trend tiles; and all fifteen verdict cards with their detailed reports.

## What the data actually shows

| Subject | Shape |
|---|---|
| Savings | Nothing above zero from 2022 to mid 2025. £0.33 in September 2025, rising to **£2,653.85 in December 2025**, then falling in all but two months to **£240.00 in August 2026**. |
| Current accounts | Genuinely rising across years, from about minus £1,400 through 2023 to about £2,174 now, choppy throughout. |
| Cards | Zero until a credit card began being tracked in **October 2025**, then £1,814.79 rising to £2,219.95. |

The savings chart on the Accounts page is a peak and a return to the floor. Report 1 labels the month the card
starts counting, so its step up is explained there. Nothing in the verdicts carries that label.

## What the verdicts say about savings

One series, described three ways across the fifteen cards:

| Cards | Wording |
|---|---|
| 1, 2, 15 | "Your savings show no clear direction" |
| 6, 8, 9, 10, 14 | "Your savings **have held steady** over the last 12 months" |
| 5 | "Your savings are swinging more than a year ago" |

Card 8 goes furthest: **"No recent change. Nothing has changed enough recently to call it a trend or a blip"**, in a
month where savings fell £881.98.

## The mechanism

Reproduced from the ledger, and matching the application exactly:

```
movements  Oct +1300.46  Nov −298.73  Dec +1651.79  Jan −497.69  Feb −397.97
           Mar +1.51  Apr +40.30  May −600.00  Jun −198.88  Jul +120.86  Aug −881.98

ordinary spread  £744.91      usual swing, as quoted on the card   £565.59
average over 12 months  +£19.97    over 6 months  −£253.03    over 3 months  −£320.00
→ flat at every horizon, because every average sits inside ±£565.59
```

Three faults compound here.

### A. An average of consecutive movements is only its two end readings

The monthly movements sum to the last figure less the first, so the twelve month average of **+£19.97** is nothing
more than (£240.00 − £0.33) ÷ 12. A rise to £2,653.85 and a fall back to the floor cancels out by construction, and
every reading in between counts for nothing. `Direction` and `SmoothedDirection` both inherit this, and so does a
projection's pace, which `docs/design/projections.md` already raises as an open question. The same weakness reaches
verdicts, where it decides an answer rather than a line on a chart.

### B. The line is measured over a stretch that is not the one being judged

The usual swing is measured over twelve months whatever the horizon. The falls of £253.03 a month over six months
and £320.00 a month over three months are therefore both tested against a spread set by last autumn's spikes. The
last six movements on their own spread by £402.37. A quiet but declining stretch is being judged against a noisy
one, and reads as ordinary.

This is a stated trade-off in [Report Types](report-types.md), taken so that a short window has enough movements
behind it. It is worth revisiting now there is data showing what it costs.

### C. A month can stand out for one purpose and not for another

Card 1 names **October 2025 and December 2025** as months that stood out. The usual swing quoted immediately
beneath it, £565.59, trims **December only**. `FlagUnusual` measures each month against the twelve before it, while
`SteadySpread` trims anything more than two spreads from the window's mean, and the two disagree about October.

Worse, December's +£1,651.79 is left out of the spread but still counted in the average that is compared against
it. The month is exceptional when setting the line and ordinary when measuring against it.

### D. The test is far stricter than it reads, and gets stricter the longer the window

This is the sharpest form of A and B together, and it is the fault worth fixing first.

The rule is written as "rising or falling only where the average monthly movement over the window is larger than
one standard deviation of the monthly movements". Rearranged, since the average is the total over the number of
months, that asks for

```
|total move over n months|  >  usual swing × n
```

Monthly wobble does not build up that way. It builds up with the square root of the months, which
[Projections](projections.md) already states plainly when setting a projection's band: a figure that wobbles by
£100 in a month neither stays within £100 over a year nor wobbles by £1,200. The direction test uses the second of
those, so the bar rises in step with the window. Over twelve months savings would have to move more than
£565.59 × 12, about **£6,787**, before it could be called anything but steady.

Tested against the square root instead, with everything else left alone:

| Window | Total move | Now | Against swing × √n | And with the flagged months left out of the swing |
|---|---|---|---|---|
| 3 months | −£960.00 | Flat | Flat | **Falling** |
| 6 months | −£1,518.19 | Flat | **Falling** | **Falling** |
| 12 months | +£239.67 | Flat | Flat | Flat |

The twelve month reading stays flat, which is right: over twelve months savings went from £0.33 to £240.00 and
genuinely did not go far. The six month fall is recognised. Both worked examples in
[Report Types](report-types.md) still come out as written, the steady saver rising and the current account flat, so
the change sharpens the rule rather than replacing it.

## The concerns, checked one by one

**Confirmed, with the symptom found as described:**

| # | What was found |
|---|---|
| 3 | Confirmed, and narrower than stated. The fault is the asymmetry in C above, not the direction of the anomaly as such. |
| 4 | Confirmed and sharper. `SameMonthsLastYear` votes at 3, 6 and 12 months, all "Higher", all at high weight: three votes from the single fact that savings were near zero a year ago. |
| 7 | Confirmed, with a cause. The card total mixes in a card first tracked in October 2025, so "what you owe on cards appears to have grown" is partly an artefact of tracking beginning. |
| 9 | Confirmed verbatim on card 4. |
| 10 | Confirmed verbatim. The heading is a signal's title concatenated with its horizon. |
| 11 | Confirmed verbatim. The same usual swing line is repeated beneath every row of a dimension. |
| 14 | Confirmed, and stronger than stated. **Cards 11 and 12 contradict each other outright**: "your accounts are not weakening yet" beside "your savings or current accounts weaken". Cards 4 and 7 likewise disagree about cards holding steady or having grown. |
| 2 | Confirmed as an outcome. The cause is not neutral data cancelling a fall out, it is the fall never being recognised as one. |

**Not confirmed:**

- **1.** The document records a patch after which card 1 read **Not accumulating**. It does not read that now. It
  reads "This can only be partly answered for now. Your savings show no clear direction." The behaviour has moved
  again since the concerns were written.
- **6.** Labels do track their own questions. No change needed.
- **12.** The opposite is happening. Disagreement between signals is preserved faithfully, and the result is an
  answer that tells the reader nothing. The fault is in how a mixed result is reported, not in mixed results being
  flattened.

**Found while checking, and not in the concerns above:**

- **The date a card is "as at" is not the same across the page.** Cards 1 to 9 say *As at August 2026*; cards 10,
  11 and 12 say *As at September 2026*, about the same figures. The answer takes the latest anchor across its
  findings, and commitments run to today rather than to the open window.

## Conclusion

The signals are sound. Each was checked against the ledger and each is arithmetically right. The concerns about
double counting, confidence and repetition are all real, but they are second order.

The first order fault is in the rule for judging direction, and it is a fault in the rule itself rather than in the
code, which implements what is written. **A move has to beat the usual swing multiplied by the number of months,
when wobble only builds up with the square root of them.** The bar therefore rises the longer the window, and a
real six month fall of £1,518.19 is called steady. Everything in A, B and C above feeds this, and it is what makes
cards 6, 8, 9, 10 and 14 say something the chart plainly contradicts.

Fixing the wording concerns, 9 to 11, will not change a single answer. Fixing this changes several, and it also
changes the Dashboard's trend tiles, which judge direction by the same rule.
