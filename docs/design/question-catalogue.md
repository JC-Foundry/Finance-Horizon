# Question Catalogue

**Status: built.** All fifteen questions are built on the shared framework. None has been checked against real data yet,
so every threshold, and every choice of horizon a question reads, is a starting point; see the
[open questions](#open-questions).

A verdict answers a plain question about someone's money with a short answer and a detailed report. It is built from
**signals**, each measuring one thing about the data independently of any question, and it says plainly when it cannot
answer.

This document stands on its own. The rules every signal and question keep are those in
[Reports and Analysis](reports-and-analysis.md). The trend tiles (report 8b) state each account type's direction exactly as
every verdict judges it; see [One direction per subject](#one-direction-per-subject).

---

## The catalogue

| Verdict question | Main signals | What it is really judging |
|---|---|---|
| **Is my wealth accumulating?** | `Direction`, `SmoothedDirection`, `PeriodComparison`, `SameMonthsLastYear`, `Steadiness`, `UnusualMonths` | Whether savings are building while debit remains healthy/stable, rather than simply adding balances together |
| **Are my savings actually growing?** | `MonthlyMovement`, `Direction`, `SmoothedDirection`, `PeriodComparison`, `SameMonthsLastYear` | Whether savings growth is sustained rather than one good month |
| **Am I becoming more reliant on credit?** | `Direction`, `SmoothedDirection`, `MonthlyMovement`, `PeriodComparison`, `SameMonthsLastYear`, `ProjectedDirection` | Whether credit clearing amounts are structurally rising |
| **Is my credit usage under control?** | `Steadiness`, `UnusualMonths`, `SmoothedDirection`, `ProjectedDirection` | Stable/manageable credit versus increasing or increasingly erratic usage |
| **Are my finances more stable than they were?** | `Steadiness`, `UnusualMonths`, `PeriodComparison`, `MonthlyMovement` | Whether month-to-month swings are reducing and exceptional months are becoming less frequent |
| **Has my financial position improved recently?** | `PeriodComparison`, `Direction`, `SmoothedDirection`, `MonthlyMovement` | Recent 6 months versus the 6 before, supported by the underlying trend |
| **Am I better off than this time last year?** | `SameMonthsLastYear`, `PeriodComparison`, `Direction` | Proper like-for-like seasonal comparison |
| **Is this recent change a real trend or just a blip?** | `Direction`, `SmoothedDirection`, `Steadiness`, `UnusualMonths`, `MonthlyMovement` | Whether raw movement survives smoothing and isn't dominated by an anomaly |
| **Is my financial momentum improving or weakening?** | `PeriodComparison`, `MonthlyMovement`, `SmoothedDirection`, `Direction`, `ProjectedDirection` | Whether the *rate/direction of change* is itself getting better or worse |
| **Is my current trajectory sustainable?** | `SmoothedDirection`, `Steadiness`, `ProjectedDirection`, `CommitmentCost`, `UnusualMonths` | Whether current improvement/deterioration looks likely to persist |
| **Are my recurring commitments becoming a problem?** | `CommitmentCost`, `PeriodComparison`, `Direction`, possibly `ProjectedDirection` | Whether committed spending is materially increasing and beginning to pressure account trajectories |
| **Are rising commitments affecting my progress?** | `CommitmentCost`, `SmoothedDirection`, `PeriodComparison`, `ProjectedDirection` | Correlation between commitment growth and weaker savings/debit trajectory |
| **Am I recovering from a recent setback?** | `UnusualMonths`, `MonthlyMovement`, `SmoothedDirection`, `PeriodComparison` | Whether a large adverse month was temporary and the underlying position is rebuilding |
| **Am I on course to improve over the next year?** | `ProjectedDirection`, `SmoothedDirection`, `Direction`, `Steadiness`, `CommitmentCost` | Whether the projection agrees with what the recent historical signals are saying |
| **Is my financial picture genuinely changing?** | basically everything except perhaps `CommitmentCost` depending on context | A high-level synthesis asking whether the current state differs materially from historical normal |

---

## How a verdict is built

1. **Signals measure.** Every signal a question draws on returns a finding for each subject and horizon: a neutral
   conclusion, the figures it rests on, what it could have used and did use, and how confident it is.
2. **Each subject comes to one result.** Every dimension about a subject votes the same signals, so savings come to the
   same direction on every card that reads them. The question decides what counts as good news and what it reads
   alongside, never what the data is doing.
3. **Dimensions become an answer.** The question reads its dimensions' results together into one of a fixed set of
   readings, or says how far it could answer.
4. **Templates write it.** A short answer and a detailed report, from fixed sentences filled with figures from the
   findings. Nothing is generated.

### The pieces

| Piece | Where | What it does |
|---|---|---|
| `ISignal` and the signals | `Abstractions`, `Services/Verdicts/Signals` | Measure one thing each, for any question |
| `SignalFindings` | `Services/Verdicts` | Measures each signal at most once a request, however many questions draw on it |
| `VerdictAnalysis` | `Helpers/Verdicts` | Turns a dimension's findings into its result |
| `VerdictWording` | `Helpers/Verdicts` | Every sentence and phrase an answer is written from |
| `IVerdictQuestion` and `VerdictQuestion` | `Abstractions`, `Services/Verdicts/Questions` | Answers a question the shared way, from what the question declares |
| `QuestionDimensions` | `Services/Verdicts/Questions` | Each subject's dimension, with its name, good news and votes settled once |
| `VerdictService` | `Services/Verdicts` | The question catalogue: the registered questions |
| `_Verdict` | `Pages/Shared/Verdicts` | The short answer, with how it was reached beneath it |

Answers are shown on **Financial Verdicts**, a section of its own in the top bar beside Reports, which carries no rail
and opens with the Dashboard's three direction tiles above the questions.

### Adding a question

1. **A class deriving from `VerdictQuestion`**, in `Services/Verdicts/Questions`, declaring only:
   - its **definition**: an id from `QuestionIdDictionary`, the question, and what it is really judging
   - its **dimensions**, from `QuestionDimensions`: for each, a role, the signals read alongside as caveats, and
     `with { IsRequired = true }` where the question needs the subject at all. The votes are not the question's to choose
   - its **readings**: how the dimensions' results come to a named reading, each with the sentence its short answer opens
     with, and whether that reading is **good news, bad news or neither**. A question reading one subject switches over
     its result. A question reading several usually says what each type came to, such as a trend or a blip, and names a
     reading from those.
2. **One registration** as an `IVerdictQuestion`.

Nothing else changes. Readings are code rather than a rules engine, since a `switch` is easier to read, check and
follow.

**Reading helpers.** A reading that turns on more than a dimension's vote asks `VerdictQuestion`:

| Helper | Answers |
|---|---|
| `ClearConclusion` | What one signal concluded, over a horizon or its longest, where it did so clearly enough to rely on |
| `ClearDirection` | Which way one signal clearly pointed, at the first of the horizons given where it did |
| `CountedFinding` | A finding that counted however clearly, for its figures, such as a pace or the months that stood out |
| `DirectionOf` | The direction a dimension came to |
| `IsImprovement`, `IsWorsening` | Whether a direction is moving, and the way that is good news for the dimension or not |
| `StoodOutWithin` | The months that stood out within the dimension's last few months |
| `Present` | The results for the subjects the user has |

A way of reading that a second question needs joins these helpers rather than being copied.

### The signals, as built

| Signal | Kind | Weight | Horizons | Seen in report |
|---|---|---|---|---|
| `PeriodComparison` | Comparison | High | 3, 6, 24, 36 | 1 |
| `SameMonthsLastYear` | Comparison | High | 3, 6, 12 | 4 |
| `Direction` | Direction | Medium | 3, 6, 12 | 3 |
| `SmoothedDirection` | Direction | Low | 6, 12 | 8a |
| `MonthlyMovement` | Direction | Low | 6, 12 | 3 |
| `ProjectedDirection` | Direction | Low | 3, 6, 12 | 8e |
| `CommitmentCost` | Direction | High | 3, 6, 12 | 6 |
| `Steadiness` | Steadiness | Medium | 6, 12 | 3 |
| `UnusualMonths` | Unusual months | None | 12 | 8c |

Every signal but `CommitmentCost` is measured for each account type the user has open accounts of; `CommitmentCost` is
measured for recurring payments as a whole.

**`PeriodComparison` has no 12 month horizon, and carries the long run instead.** The last 12 months against the 12
before are the same months `SameMonthsLastYear` compares, so a 12 month finding would count the same comparison twice.
Two and three years are read here because nothing else can reach them: `SameMonthsLastYear` shifts its earlier stretch
back exactly one year, so any horizon past twelve would overlap the stretch it is compared with and set months against
themselves. A comparison against the months immediately before has no such limit.

Without them nothing reached further back than two years, whatever was recorded, so a current account that had climbed
out of an overdraft over four years had no signal that could see it.

**`Steadiness` votes only where a question judges how much something swings.** Everywhere else it is read alongside.

**`UnusualMonths` judges the 12 months before as well**, so a question can tell whether months standing out are
becoming more or less frequent. The months before are only judged where enough of the year before each of them moved.

**Account signals read the type's total**, as the reports and the Dashboard's trend tiles do, with each account counting
from its first recorded snapshot. Money moved into a newly tracked account therefore stays in the total rather than
reading as a fall. As in report 1, an account tracked with money already in it steps the total up where it starts, and a
month missing one account's snapshot dips. `ProjectedDirection` is the exception: it reuses report 8e's projection, which
works per account by its own design.

**The usual swing leaves out the months that stood out.** The line between about the same and a real change is the
spread of a year's movements, measured again without the months `UnusualMonths` names as having stood out, so one
exceptional month, such as a December bonus, does not make a year of real movement read as ordinary. `Steadiness`
measures swing the same way, on both sides of its comparison, so one exceptional month does not read as swinging more.

**The months left out are the months the answer names.** They are taken from `UnusualMonths` rather than found again by
a rule of its own. Measuring the outliers separately gave two answers on one card: it named October and December as
having stood out and then quoted a usual swing that had only left December aside. This is for verdicts, and the trend
tiles that state their direction, only: the reports keep the ordinary measure, and `UnusualMonths` and
`ProjectedDirection` keep their reports' own, so a verdict's usual swing can be narrower than report 8c's usual range.

**A direction's line widens with the stretch it judges.** For a comparison, the usual swing is the line as it stands.
For a direction, what matters is how far the figure moved in all across the window, so the line is half the usual swing
widened by the square root of the months, as
[Reports and Analysis](reports-and-analysis.md#how-a-direction-is-judged) sets out. Otherwise the whole move has to
beat a single month's swing once for every month in the window, which no real drift ever does.

A finding's **weighted confidence** is its signal's fixed weight multiplied by its confidence. Confidence is the weakest
of five parts, each from nothing to one: **coverage** (how much of what could have been recorded was), **length** (enough
history for the method), **freshness** (how current the figures are), **comparability** (whether the same accounts were
being tracked across everything the finding compares) and **clarity** (how far past the line between two conclusions the
finding sits). The first four together are the finding's **data**: how far what it rests on can be trusted, however close
to a line it sits.

**Comparability is what an account starting part way through costs a comparison.** A total adds up what was recorded, so
a card first tracked in October is genuinely in one stretch and not the other, and the step stays. The comparison across
it is still worth less than one between the same accounts throughout, and says so rather than reading as debt growing.

**Every signal is neutral.** Rising is never good news on its own: savings rising is wealth, and what is owed on a card
rising is not. The question decides.

### Dimensions

A dimension is one thing a question needs to know, usually one subject: savings, current accounts, cards or recurring
payments. Each has:

- **a role**: **lead**, without which a reading cannot be named wherever the user has the subject, or **supporting**,
  which adds a sentence and can turn one reading into another but never stops an answer
- **what counts as good news**, the same for a subject whatever the question: savings rising, current accounts holding
  or rising, and what is owed on cards and what recurring payments cost holding or falling
- **a measure**: which way the subject is heading, or, for a dimension judged by swing, how much it swings against the
  same months a year earlier. Only direction and comparison signals vote on which way, and only `Steadiness` votes on
  swing, where swinging less or as much is good news.
- **the signals that vote**, the same for a subject whatever the question
- **the signals read alongside as caveats**, such as steadiness and unusual months, which never vote but which a reading
  may use as a condition
- optionally, **required**: the question does not apply where the user has none of the subject, as a question about
  accumulating wealth needs savings

**A subject the user has no open accounts of is absent, which is not the same as not enough to say.** Someone with no
credit card owes nothing on one, rather than an unknown amount.

### One direction per subject

**Every question votes the same signals for a subject**, so a subject comes to one direction, one confidence and one
headline figure wherever it is stated: on every card, in every detailed report, and in the trend tiles above them.

| Subject | Votes | Measured by swing instead |
|---|---|---|
| Savings, current accounts, cards | `PeriodComparison`, `SameMonthsLastYear`, `Direction`, `SmoothedDirection`, `MonthlyMovement` | `Steadiness` |
| Recurring payments | `CommitmentCost` | |

**`ProjectedDirection` never votes.** It is a forecast of the same months rather than a reading of them, and the questions
that use it set where things are projected to go against where they have been. It is read alongside where a question
declares it, as questions 10 and 14 do.

**Why.** Each question used to choose its own votes. Measured against real data, one page described the same savings as
falling by £253.03 a month, falling by £233.62 a month, steady over the year, with no clear direction, much as the six
months before, and flat in the tile above them all. Every one followed from the signals that question happened to vote.
A reader cannot tell a question asking something different from the data being read differently, so questions now differ
only in their readings and framings.

**A question about the longer run reads its own findings for that**, rather than the subject being judged differently
for it:

- **3. More reliant on credit** treats a rise reached only by leaning on the recent months as a recent rise, which may be
  the time of year, rather than as reliance, which runs through the longer stretch.
- **7. Better off than this time last year** reads the year-on-year comparison itself, as it always has.
- **9. Momentum** never lets a direction reached by leaning on the recent months stand in for the longer run it sets them
  against.

### Subjects, recent and normal

**A general question reads every account type.** Where a question names no type, such as financial position,
stability or the picture changing, savings, current accounts and cards are each a lead dimension. Recurring payments are
read only where the catalogue lists `CommitmentCost`: as a supporting dimension, unless the question is about them.

**Recent is set per question.** The framework weighs the 3 month findings apart, which gives each dimension's recent
change. A question that means a different stretch reads that horizon itself, as improved recently reads the last 6
months against the 6 before.

**Normal is the averages before.** A question asking whether things differ from normal sets the recent months against
the same number of months before them and the same months a year earlier, which is what `PeriodComparison` and
`SameMonthsLastYear` measure. Nothing is set against all recorded history.

### From findings to a dimension's result

1. **Set aside what has too little behind it.** A finding that was not enough to say, or whose data is trusted below
   **0.4**, does not vote. It stays in the detailed report, with the reason. A caveat is read alongside on the same
   terms, and is left out otherwise.
2. **Put conclusions on one axis.** Rising and higher count as rising, flat and about the same as flat, falling and lower
   as falling. For swing, swinging more counts as rising, as steady as flat, and steadier as falling.
3. **Weigh them, a signal's weight once between its horizons.** Each finding that votes adds its weighted confidence to
   its direction, so one close to its line counts for little rather than nothing. A signal measuring the same subject at
   several horizons shares its weight between them, so three overlapping views of one movement carry one signal's weight
   between them rather than one each. Every horizon still votes, so where a signal's own horizons disagree the
   disagreement is kept rather than settled by picking one of them.
4. **Read three stretches apart.** The 3 month findings are weighed on their own, the 6 and 12 month findings together as
   the **settled run**, and anything longer as the **long run** behind it. A turn in the last few months is not averaged
   away by the year before it, and a comparison reaching back three years does not decide an answer about where things
   are heading now.
5. **Settle the result:**

| Result | When |
|---|---|
| **Rising**, **flat** or **falling** | The settled run's findings carry one direction |
| **Recent change** | As above, and the recent findings carry a different direction |
| **Rising**, **flat** or **falling**, going by the recent months | The settled run carries no direction, but leaning on the recent months does. Never confident |
| **Mixed** | Enough was recorded, but no direction is carried, even leaning on the recent months |
| | A mixed result still carries the recent months' direction where they have one, and says so |
| **Not enough to say** | Too little was recorded |
| **Absent** | The user has none of the subject |

A direction is **carried** where it holds at least **0.6** of the weight that voted. **Enough was recorded** where the
voting findings' data, each weighed by its signal, comes to at least **0.4** of what every finding in the group would
carry at full confidence. A recent change needs both of those in the recent group as well.

**Being close to call never makes for not enough to say.** Enough rests on the data alone, and clarity only decides how
much each finding's vote counts, so plenty recorded but close to call reads as mixed.

6. **Say how sure it is.** **Confident** where the winning direction holds at least 0.75 of the weight and at least 0.6
   of the possible weight voted; otherwise **fairly confident**. Shown in words, never as a percentage, which reads as a
   probability.

Every threshold is a constant in `VerdictAnalysis`, and a starting point to tune against real data.

### Leaning on the recent months

**Where the settled run carries no direction, the recent and settled findings vote again together, leaning on the recent
months**, before the result is called mixed:

- **Shorter horizons take more of their signal's weight**, in proportion to how few months they reach back: 3 months
  counts four times what 12 do, and 6 months twice.
- **A year-on-year comparison keeps half its weight.** It reaches back a year however short its horizon, so on its own it
  should not hold a clear recent turn at mixed. It is also what takes the season out, which is why it is halved rather
  than left out, and a strong one can still keep a result mixed.
- **The long run still never decides.**
- **The same 0.6 carries it.** A direction carried this way is **never confident**. It is said in the detailed report as
  "going by the recent months", and in the short answer by what the year-ago comparison says where that points another
  way, such as "though they are still higher than this time last year", or otherwise that the longer run is less clear.
- **Direction only.** How much something swings is judged against a year earlier by nature, so there is nothing more
  recent to lean on.

**Why.** Measured against real data, savings that rose from nothing to £2,654 and fell back to £240 were mixed on every
general question. Every direction reading over 3 and 6 months said falling, and what held them at mixed was the
year-on-year comparison saying higher at every horizon, because savings were close to nothing a year earlier. Weighting
the horizons alone changed nothing, since all three of that comparison's horizons agreed.

**Every question leans the same way.** Letting questions about the longer run decline to lean left them saying "no clear
direction" beside cards saying falling, about the same savings. They now take the shared direction and read the longer
run from their own findings; see [One direction per subject](#one-direction-per-subject).

### From dimensions to an answer

| Outcome | When |
|---|---|
| **Not applicable** | A required dimension is absent, or the user has no lead subject at all |
| **Answered** | Every lead dimension the user has reached a direction, and the question's readings name one |
| **Mixed** | Every lead dimension reached a direction but no reading fits, or none reached one and some were mixed |
| **Partly answered** | Some lead dimensions reached a direction and others did not, whether or not a reading was named |
| **Not enough to say** | No lead dimension reached a direction, and none was mixed |

**A reading is asked for wherever any lead reached a direction**, not only where every one did. A question reads its
readings from the findings rather than from the dimension results, and nearly all are written as "any type that...", so
one subject nobody could settle used to silence a question the rest of them answered perfectly well. Where a reading is
named without every lead the answer is still only partly answered, and the unresolved subject says so in its own
sentence rather than needing one of its own.

A dimension with a recent change is read by its longer direction, and its sentence adds what changed recently.

**A mixed dimension still says what the last few months did.** A subject can be higher than a year ago, flat across the
year and falling now, all truthfully, so nothing carries the settled run. Reporting only that it cannot be summed up
threw away the one part that was clear. The recent direction is carried through and the sentence reads "Your savings show
no clear direction, though they appear to have fallen over the last 3 months." It still names no reading, since the
dimension reached no direction.

### Writing it

**The short answer:**

1. An opening sentence: the reading's own, "This can only be partly answered for now.", or "There is no clear answer
   yet." Not enough to say has none, since each dimension's sentence says so, and why.
2. A sentence for each dimension the user has, in the order the question declares them, **framed by what the question
   asked rather than by what the subject did**. A dimension declares its framing, and the sentence is spoken from the
   findings already behind its result:

| Framing | Reads from | Sounds like |
|---|---|---|
| Direction | the direction signals | "Your savings have grown by about £200.00 a month over the last 12 months" |
| Against previous | `PeriodComparison` | "Your savings are higher than in the 6 months before" |
| Against last year | `SameMonthsLastYear` | "Your savings are much as they were this time last year" |
| Pace | how the last 3 months compare with the last 12, by the rule the question uses | "Your savings have fallen by about £320.00 a month over the last 3 months, after holding steady over the last 12" |
| Projection | `ProjectedDirection` | "Your savings are set to hold steady over the months ahead" |
| Persistence | whether the recent change holds up over the months the question judges, by the rule the question uses | "The recent change in your savings was not steady from month to month" |

A framing never changes what was concluded, and one that cannot read what it wants falls back to the direction rather
than saying something the data does not support. A dimension judged by swing says how it swings against a year ago,
whatever the framing.

**Why a framing at all.** Nine of the fifteen questions read the same three subjects, so describing the subject made
them print the same three sentences. Measured against real data, seven cards held not one sentence that did not also
appear on another, and "This can only be partly answered for now" opened ten of them. The framing is what makes one
question's answer read as an answer to that question.
That is the whole of it. **What the long run says, and which months stood out, are context rather than answer**, and
belong with their subject in the detailed report. In the short answer they appeared on eight cards and five cards
respectively, word for word, and made every question look like the one before it.

Steadiness is not mentioned in the short answer unless a reading uses it or a dimension is judged by it; it is shown in
the detailed report.

**Every reading says whether it is good news.** Good shows green, bad red, and neither the application's own accent, on
the reading's badge and as a top border on the card. The border is the design system's card accent, which takes its
colour from the tone class beside it. The hero treatments are not used for this: they fill the element with a tone
gradient, and their padding and their fill are the same class, so there is no way to take one without the other. It is declared by the reading rather than worked out
from its dimensions, because the same directions mean different things to different questions.

Two questions leave every reading neutral, deliberately. **Trend or blip** asks whether a change is real, not whether it
was welcome, and **sustainable trajectory** asks whether what is happening will carry on: a figure falling and set to
keep falling is set to continue. Colouring either would say something the question never asked.

An answer that reached no reading is never coloured. Partly answered, no clear answer and not enough to say all mean the
question could not be settled, which is not itself good or bad news.

**The detailed report**, closed until asked for, gives for each dimension the user has:

- its result, coloured by whether it is good news for the question
- **what it was measured against**, such as how much the subject usually swings, said once above the findings rather
  than repeated beneath every one of them. Only where more than one signal shares it: a measure only one signal uses
  stays on that signal's own findings, and names the series it read, since two swing figures standing side by side under
  one subject with nothing to tell them apart read as a contradiction rather than as two ways of looking at it
- **what counted**: each finding that voted, what it concluded, what it measured and over how long, most counted first,
  and whether it was close to call. A comparison names its own months, such as "Averaged £1,332.85 over Sep 2025 to Aug
  2026, against £53.67 over Sep 2024 to Aug 2025", since a reader cannot check a comparison whose stretches are only
  described
- **worth knowing**: the caveats that reached a conclusion
- **what could not count**: each finding set aside, what it concluded, and why
- **left out**: closed accounts, and accounts with nothing recorded
- a link from each finding to the report page that shows what it measures

Both say what they are **as at**: the open window's month, which is the earliest anchor among the findings wherever an
account was read. Taking the latest instead put a card that also reads recurring payments, whose prices run to today, a
month ahead of the account figures beside it and a month ahead of every other card on the page.

**Wording rules:**

- **Confidence shapes the verb.** Confident: "your savings have grown". Fairly confident: "your savings appear to have
  grown".
- **Movement is never called saving or income.** "Your savings have grown by", never "you saved".
- **A card's figure is what you owe on it**, never spending.
- **Amounts are only ever given for one subject.** Conclusions combine across types; figures never do.
- **Describe, never advise.**
- **Happening together is never called a cause.** "Rising while your savings weaken", never "because".
- **No words from the workings.** No signal, confidence score, weight or standard deviation. Why a finding could not
  count reads as what it means:

| Weakest part of its data | Reads as |
|---|---|
| Coverage | "Not every month was recorded" |
| Length | "There is not enough history yet" |
| Freshness | "The latest figures are from {month}" |
| Comparability | "Not every account was being tracked across all of these months" |

A signal that found there was not enough to say gives its own reason instead. A finding that counted while close to its
line says "Close to call, so it counted for little".

---

## 1. Is my wealth accumulating?

**Built.** Whether savings are building while current accounts stay healthy and steady, without adding balances together.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Savings | Lead, required | Rising | Shared | `Steadiness`, `UnusualMonths` |
| Current accounts | Lead | Flat or rising | The same | The same |

Cards are not a dimension: the questions about credit judge them.

| # | Savings | Current accounts | Reading | Opens with |
|---|---|---|---|---|
| 1 | Rising | Falling | **Savings growing, current accounts falling** | "Your savings are growing while your current accounts run down." |
| 2 | Rising | Flat or rising, and swinging more than a year ago | **Accumulating, less settled** | "Your wealth is accumulating, though your current accounts are swinging more than they were." |
| 3 | Rising | Anything else, or absent | **Accumulating** | "Your wealth is accumulating." |
| 4 | Flat | Falling | **Slipping** | "Your current accounts are running down while your savings stand still." |
| 5 | Flat | Anything else, or absent | **Holding** | "Your wealth is holding steady rather than accumulating." |
| 6 | Falling | Anything | **Not accumulating** | "You are drawing on your savings." |

With no savings accounts, the question does not apply: "You have no savings accounts being tracked, so this cannot be
answered yet."

**Healthy means not falling and not swinging more.** No signal reads a level, so a current account steadily overdrawn
would still read as healthy.

---

## 2. Are my savings actually growing?

**Built.** Whether savings growth is sustained rather than one good month.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Savings | Lead, required | Rising | Shared | None |

**Sustained means most months rose as well as the total**, read from `MonthlyMovement` where it concluded clearly. A year
carried by one good month rises overall while most of its months do not, and reads as uneven.

| # | Savings | Also | Reading | Opens with |
|---|---|---|---|---|
| 1 | Rising | Not rising over the last 3 months | **Growth stalling** | "Your savings have been growing, but not over the last few months." |
| 2 | Rising | Most months rose | **Growing steadily** | "Your savings are growing steadily, month after month." |
| 3 | Rising | Most months did not rise | **Growing unevenly** | "Your savings are growing, but not month after month: several months went the other way." |
| 4 | Rising | Months not clear | **Growing** | "Your savings are growing." |
| 5 | Flat or falling | Rising over the last 3 months | **Starting to grow** | "Your savings have started growing over the last few months, after a spell without growth." |
| 6 | Flat | | **Not growing** | "Your savings are holding steady rather than growing." |
| 7 | Falling | | **Shrinking** | "Your savings are falling rather than growing." |

---

## 3. Am I becoming more reliant on credit?

**Built.** Whether what is owed on cards is structurally rising.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Cards | Lead, required | Flat or falling | Shared | None |

**Structural means rising over the longer run with most months rising.** A rise over the last 3 months that is no higher
than the same 3 months a year earlier, read from `SameMonthsLastYear` where it concluded clearly, is the time of year
rather than reliance.

| # | Cards | Also | Reading | Opens with |
|---|---|---|---|---|
| 1 | Rising | Most months rose | **More reliant** | "You are becoming more reliant on credit: what you owe on cards has been rising month after month." |
| 2 | Rising | Most months did not rise | **Owing more, unevenly** | "What you owe on cards has risen, though not month after month." |
| 3 | Rising | Months not clear | **Owing more** | "What you owe on cards has risen." |
| 4 | Flat or falling | Rising over the last 3 months, no higher than a year earlier | **Up for the time of year** | "What you owe on cards has risen lately, but no more than at this time last year." |
| 5 | Flat or falling | Rising over the last 3 months | **Recently rising** | "What you owe on cards has started rising over the last few months." |
| 6 | Falling | | **Less reliant** | "You are becoming less reliant on credit: what you owe on cards is coming down." |
| 7 | Flat | | **Not more reliant** | "You are not becoming more reliant on credit: what you owe on cards is holding steady." |

With no credit cards, the question does not apply: "You have no credit cards being tracked, so this cannot be answered
yet."

---

## 4. Is my credit usage under control?

**Built.** Steady and manageable credit, against what is owed rising or swinging more than it did.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Cards | Lead, required | Flat or falling | Shared | `Steadiness`, `UnusualMonths` |

**Under control means not rising and not swinging more than a year ago**, the swing read from `Steadiness` where it
concluded clearly. Months that stood out are said beside the answer rather than deciding it, since one unusual month is
not erratic use.

| # | Cards | Swinging more | Reading | Opens with |
|---|---|---|---|---|
| 1 | Rising | Yes | **Rising and erratic** | "What you owe on cards is rising, and swinging more than it did." |
| 2 | Rising | No | **Rising** | "What you owe on cards is rising, so it is not fully under control." |
| 3 | Flat or falling | Yes | **Less settled** | "What you owe on cards is not rising, but it is swinging more than it did." |
| 4 | Falling | No | **Under control, coming down** | "Your credit use looks under control." |
| 5 | Flat | No | **Under control** | "Your credit use looks under control." |

Readings 4 and 5 open without restating the direction, since the sentence that follows gives it with the figures behind
it. An opening that answered the question and then said the same thing again made the answer read as two sentences of
one fact.

With no credit cards, the question does not apply, as for question 3.

---

## 5. Are my finances more stable than they were?

**Built.** Whether month-to-month swings are reducing, and months standing out are becoming less frequent.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Savings | Lead, judged by swing | Steadier or as steady | `Steadiness` | `UnusualMonths`, `PeriodComparison`, `MonthlyMovement` |
| Current accounts | The same | The same | The same | The same |
| Cards | The same | The same | The same | The same |

**Each type is judged on how much it swings against the same months a year earlier**, rather than on which way it is
heading. `PeriodComparison` and `MonthlyMovement` are shown alongside for context, and decide nothing.

**Months standing out are counted over the last 12 months against the 12 before**, added up across the types where both
years could be judged.

| # | Types | Months standing out | Reading | Opens with |
|---|---|---|---|---|
| 1 | Some steadier, some swinging more | | **Steadier and less steady** | "Some of your finances are steadier than they were, and some are swinging more." |
| 2 | Any swinging more | | **Less stable** | "Your finances are less stable than they were." |
| 3 | Any steadier | More than the year before | **Steadier, more months stood out** | "Your finances swing less than they did, though more months have stood out." |
| 4 | Any steadier | | **More stable** | "Your finances are more stable than they were." |
| 5 | All as steady | Fewer than the year before | **Fewer months standing out** | "Your finances swing about as much as they did, with fewer months standing out." |
| 6 | All as steady | More than the year before | **More months standing out** | "Your finances swing about as much as they did, but more months have stood out." |
| 7 | All as steady | As many, or not countable | **As stable** | "Your finances are about as stable as they were." |

---

## 6. Has my financial position improved recently?

**Built.** The last 6 months against the 6 before, backed by the underlying trend.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Savings | Lead | Rising | Shared | None |
| Current accounts | Lead | Flat or rising | The same | None |
| Cards | Lead | Flat or falling | The same | None |

**Each type is read from `PeriodComparison` over 6 months**, where it concluded clearly. It is **better** where that is
good news for the type, and **backed** where the type's direction is not bad news. It has **weakened** where the
comparison is bad news and the direction is not good news, and is **unchanged** where the comparison is about the same.

| # | Types | Reading | Opens with |
|---|---|---|---|
| 1 | Any weakened, and any better | **Better and worse** | "Your financial position has improved in some ways and weakened in others over the last 6 months." |
| 2 | Any weakened | **Weakened** | "Your financial position has weakened over the last 6 months." |
| 3 | Any better and backed | **Improved** | "Your financial position has improved over the last 6 months." |
| 4 | Any better, none backed | **Better, not yet a trend** | "Your last 6 months are better than the 6 before, though the longer trend does not back it up yet." |
| 5 | Every type unchanged | **Much the same** | "Your financial position is much the same as in the 6 months before." |

---

## 7. Am I better off than this time last year?

**Built.** A like-for-like comparison with the same months a year earlier, the season taken out.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Savings | Lead | Rising | Shared | None |
| Current accounts | Lead | Flat or rising | The same | None |
| Cards | Lead | Flat or falling | The same | None |

**This time of year is the most recent stretch that could be compared clearly**: `SameMonthsLastYear` over the last 3
months, or failing that 6, or 12.

| # | Types | Reading | Opens with |
|---|---|---|---|
| 1 | Some better, some worse | **Better and worse** | "You are better off than this time last year in some ways, and worse off in others." |
| 2 | Any better | **Better off** | "You are better off than this time last year." |
| 3 | Any worse | **Worse off** | "You are worse off than this time last year." |
| 4 | Every type about the same | **About the same** | "You are about as well off as this time last year." |

---

## 8. Is this recent change a real trend or just a blip?

**Built.** Whether raw movement survives smoothing and is not carried by a month that stood out.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Savings | Lead | Rising | Shared | `Steadiness`, `UnusualMonths` |
| Current accounts | Lead | Flat or rising | The same | The same |
| Cards | Lead | Flat or falling | The same | The same |

**A recent change is the raw direction**: `Direction` over the last 3 months, or failing that 6, where it clearly rose
or fell. It is a **real trend** where, over the last 6 months, `SmoothedDirection` agrees, `MonthlyMovement` does not
clearly point another way, and no month stood out. Otherwise it is a **blip**. Which way the change went is not the
question, so good news plays no part.

| # | Types | Reading | Opens with |
|---|---|---|---|
| 1 | Some trends, some blips | **Trend and blip** | "Some of the recent change looks like a real trend, and some like a blip." |
| 2 | Any trend | **Real trend** | "The recent change looks like a real trend." |
| 3 | Any blip | **Blip** | "The recent change looks like a blip rather than a trend." |
| 4 | No recent change | **No recent change** | "Nothing has changed enough recently to call it a trend or a blip." |

---

## 9. Is my financial momentum improving or weakening?

**Built.** Whether the rate and direction of change is itself getting better or worse.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Savings | Lead | Rising | Shared | None |
| Current accounts | Lead | Flat or rising | The same | None |
| Cards | Lead | Flat or falling | The same | None |

**Momentum sets the last 3 months against the last 12**, from `Direction` where it concluded clearly at each, or the
type's recent change and direction otherwise.

- **A turn is a change of momentum in itself.** Momentum improves where the recent direction is better news than the
  longer one, such as savings falling over the year and rising lately, and weakens where it is worse news.
- **Heading the same way, the pace decides.** From `Direction`'s average monthly movement, the pace **picks up** where
  the last 3 months move more than half as much again as the last 12, and **eases off** where they move under two thirds
  as much. Picking up the good news way improves momentum, and the other way weakens it; easing off does the opposite.
  A figure only counts where its finding points the way that stretch is read as going, and holding steady over both
  has no pace to compare.

**Each type's sentence is written from the same comparison**, `VerdictAnalysis.MomentumOf`, so it says which way each
stretch went and whether the type turned, picked up, eased off or held its pace. A stretch that held steady gives no
figure, since it moved no more than it usually swings.

| Comparison | Sounds like |
|---|---|
| Turned | "Your savings have fallen by about £320.00 a month over the last 3 months, after holding steady over the last 12" |
| Picked up | "What you owe on cards has been growing faster: by about £160.00 a month over the last 3 months, against £80.00 over the last 12" |
| Eased off | "Your savings have been growing more slowly: by about £20.00 a month over the last 3 months, against £60.00 over the last 12" |
| Holding, moving | "Your savings have kept growing at a similar pace: by about £45.00 a month over the last 3 months, against £40.00 over the last 12" |
| Holding, steady | "Your current accounts have held steady both over the last 3 months and over the last 12" |

**Why.** The sentence used to quote both figures without their direction or a judgement. Measured against real data, a
card read "Losing momentum" above savings that "moved £320.00 a month over the last 3 months, against £19.97 over the last
12", and cards that "moved £163.66 a month … against £78.94". The savings had fallen after a steady year, which is what
weakened momentum. The cards were steady over both, so their doubling decided nothing, but read as the bigger change.

| # | Types | Reading | Opens with |
|---|---|---|---|
| 1 | Some improving, some weakening | **Gaining and losing momentum** | "Your momentum is improving in some ways and weakening in others." |
| 2 | Any improving | **Gaining momentum** | "Your financial momentum is improving." |
| 3 | Any weakening | **Losing momentum** | "Your financial momentum is weakening." |
| 4 | Neither | **Steady momentum** | "Your financial momentum is holding steady." |

---

## 10. Is my current trajectory sustainable?

**Built.** Whether current improvement or deterioration looks likely to persist.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Savings | Lead | Rising | Shared | `ProjectedDirection`, `Steadiness`, `UnusualMonths` |
| Current accounts | Lead | Flat or rising | The same | The same |
| Cards | Lead | Flat or falling | The same | The same |
| Recurring payments | Supporting | Flat or falling | Shared | None |

**A type's trajectory is set to continue** where `ProjectedDirection` a year ahead, or failing that 6 months, clearly
heads the same way as `SmoothedDirection` over its longest clear horizon, the type is not swinging more than a year ago,
and no month stood out in the last 6. **It is not** where the projection could be read but any of the rest fails, and it
is **unclear** where the projection could not be read. Which way the trajectory heads is not the question: a figure
falling and set to keep falling is set to continue.

| # | Types | Recurring payments | Reading | Opens with |
|---|---|---|---|---|
| 1 | Some continuing, some not | | **Partly set to continue** | "Some of your current trajectory looks set to continue, and some does not." |
| 2 | Any not continuing | | **Unlikely to hold** | "Your current trajectory looks unlikely to hold." |
| 3 | Every type continuing | Rising | **Set to continue, commitments rising** | "Your current trajectory looks set to continue, though your recurring payments are creeping up." |
| 4 | Every type continuing | Anything else, or absent | **Set to continue** | "Your current trajectory looks set to continue." |

---

## 11. Are my recurring commitments becoming a problem?

**Built.** Whether what recurring payments cost is increasing and beginning to pressure the accounts.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Recurring payments | Lead, required | Flat or falling | Shared | None |
| Current accounts | Supporting | Flat or rising | Shared | None |
| Savings | Supporting | Rising | The same | None |

**Every change in cost counts**, since prices are exact. Pressure on the accounts is current accounts or savings heading
the way that is bad news for them.

**Reading 2 says "over the longer run" deliberately.** This question reads only the longer direction while question 12
counts a recent turn as weakening too, so on the same page one card said accounts were not weakening while the next said
they were. The difference is intended; saying which reading each used is what stops it reading as a contradiction.

| # | Recurring payments | Accounts | Reading | Opens with |
|---|---|---|---|---|
| 1 | Rising | Current accounts or savings falling | **May be becoming a problem** | "Your recurring payments are rising while your accounts weaken, so they may be becoming a problem." |
| 2 | Rising | Anything else | **Rising, not pressing yet** | "Your recurring payments are rising, though your accounts are not weakening over the longer run." |
| 3 | Flat | | **Not a problem** | "Your recurring payments are holding steady, so they are not becoming a problem." |
| 4 | Falling | | **Coming down** | "Your recurring payments are coming down." |

With no recurring payments, the question does not apply: "You have no recurring payments being tracked, so this cannot be
answered yet."

---

## 12. Are rising commitments affecting my progress?

**Built.** Whether what recurring payments cost is rising while savings or current accounts weaken over the same months.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Recurring payments | Lead, required | Flat or falling | Shared | None |
| Savings | Lead | Rising | Shared | None |
| Current accounts | Lead | Flat or rising | The same | None |

**Only happening together, never a cause.** A few years of monthly figures cannot show one causing the other. Unlike
question 11, the accounts lead, since progress is the question, and a recent turn the wrong way counts as weakening as
well as the longer direction.

| # | Recurring payments | Accounts | Reading | Opens with |
|---|---|---|---|---|
| 1 | Not rising | | **Commitments not rising** | "Your recurring payments are not rising, so they are not holding back your progress." |
| 2 | Rising | Savings or current accounts heading, or recently turned, the wrong way | **May be affecting progress** | "Your recurring payments are rising while your savings or current accounts weaken, so they may be holding back your progress." |
| 3 | Rising | Anything else | **Not affecting progress yet** | "Your recurring payments are rising, but your savings and current accounts are holding up." |

With no recurring payments, the question does not apply, as for question 11.

---

## 13. Am I recovering from a recent setback?

**Built.** Whether a large adverse month was temporary and the underlying position is rebuilding.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Savings | Lead | Rising | Shared | `UnusualMonths` |
| Current accounts | Lead | Flat or rising | The same | The same |
| Cards | Lead | Flat or falling | The same | The same |

**A setback is the latest month in the last 12 that stood out the wrong way**: a fall for savings and current accounts,
and a rise in what is owed on cards. For each type:

- **No setback** where its months could be judged and none stood out the wrong way, and **unclear** where they could not
  be judged
- **Too soon** where the setback was in the last 3 months
- **Recovering** where `PeriodComparison` over 3 months, or `SmoothedDirection` or `MonthlyMovement` over 6, clearly
  points the good news way
- **Not recovering** where any of those could be read clearly but none points the good news way, and **unclear** where
  none could

| # | Types | Reading | Opens with |
|---|---|---|---|
| 1 | Any not recovering | **Not recovering yet** | "You do not appear to be recovering from a recent setback yet." |
| 2 | Any too soon | **Too soon to tell** | "It is too soon to tell whether you are recovering from a recent setback." |
| 3 | Any recovering | **Recovering** | "You appear to be recovering from a recent setback." |
| 4 | Every type with no setback | **No recent setback** | "There has been no setback in the last year to recover from." |

---

## 14. Am I on course to improve over the next year?

**Built.** Whether the projection agrees with what the recent past says.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Savings | Lead | Rising | Shared | `ProjectedDirection`, `Steadiness` |
| Current accounts | Lead | Flat or rising | The same | The same |
| Cards | Lead | Flat or falling | The same | The same |
| Recurring payments | Supporting | Flat or falling | Shared | None |

**The projection is read alongside rather than voting**, so it can be set against the direction the recent past votes
for. For each type, from `ProjectedDirection` a year ahead, or failing that 6 months:

- **Improving** where the projection is good news and agrees with the type's direction
- **Not backed yet** where it is good news but the type's direction does not agree
- **Worsening** where it is bad news and agrees, and **unclear** where it is bad news but does not agree, or could not
  be read
- **Holding** where it is flat

| # | Types | Recurring payments | Reading | Opens with |
|---|---|---|---|---|
| 1 | Some improving, some worsening | | **Partly on course** | "Some of your finances look on course to improve over the next year, and some do not." |
| 2 | Any improving | Rising | **On course, commitments rising** | "You look on course to improve over the next year, though your recurring payments are creeping up." |
| 3 | Any improving | Anything else, or absent | **On course to improve** | "You look on course to improve over the next year." |
| 4 | Any worsening | | **Not on course** | "You do not look on course to improve over the next year." |
| 5 | Any not backed yet | | **Improvement not backed yet** | "The projection points to improvement over the next year, but your recent months do not back it up yet." |
| 6 | Every type holding | | **Holding steady** | "You look set to hold steady over the next year rather than improve." |

---

## 15. Is my financial picture genuinely changing?

**Built.** Whether where things stand now differs from the averages before.

| Dimension | Role | Good news | Votes | Caveats |
|---|---|---|---|---|
| Savings | Lead | Rising | Shared | `Steadiness`, `UnusualMonths` |
| Current accounts | Lead | Flat or rising | The same | The same |
| Cards | Lead | Flat or falling | The same | The same |

Recurring payments are not read: what they cost is its own question.

**Normal is the averages before**: `PeriodComparison` and `SameMonthsLastYear` over the last 3 months, or failing that
6. For each type:

- **Better** where either comparison, or a recent change, is good news, and **worse** where one is bad news
- **Changing** where it is both, or where neither but it swings clearly more or less than a year ago
- **Not changing** where neither, and either comparison is about the same
- **Unclear** otherwise

| # | Types | Reading | Opens with |
|---|---|---|---|
| 1 | Only better | **Changing for the better** | "Your financial picture is genuinely changing, for the better." |
| 2 | Only worse | **Changing for the worse** | "Your financial picture is genuinely changing, for the worse." |
| 3 | Any other change | **Changing** | "Your financial picture is genuinely changing, though not all one way." |
| 4 | Every type not changing | **Not changing** | "Your financial picture is much as it has been." |

---

## Rules every question keeps

- **Figures are never added across types.** A reading combines what each type concluded; an amount belongs to one subject.
- **Closed accounts are left out**, as every signal leaves them out, and the detailed report says so.
- **An absent subject is not an unknown one.**
- **Not enough to say is always an answer rather than a failure**, and only ever means too little was recorded.
- **Unclear is never read as no.** A reading that turns on a signal which could not be read clearly gives no clear answer
  rather than the reading for no: a projection that could not be read is not a trajectory unlikely to hold, and months
  that could not be judged are not a year without a setback.
- **Everything said can be seen.** Each finding links to the report page that shows it.

---

## Open questions

1. **Materially and structurally.** Some questions judge a change as material or structural. For now that means past the
   lines signals already draw, such as the usual swing, and `CommitmentCost` treats any change in cost as a real one.
   Whether a size against something else is wanted, such as commitments against the monthly movement of the accounts
   they are paid from.
2. **A lead without enough to say stops a reading. Settled: it no longer does.** A reading is asked for wherever any
   lead reached a direction, and the answer says it is only partly answered. What remains open is whether any reading
   should be *refused* for want of a particular lead, which no question currently declares.
3. **No credit cards.** Questions 3 and 4 do not apply without a card. Someone with none is arguably neither more reliant
   on credit nor out of control with it, so a plainer answer may fit.
4. **Caveats that decide nothing.** Some questions read signals alongside for the detailed report only, such as
   `PeriodComparison` and `MonthlyMovement` in question 5 and `Steadiness` in questions 8 and 14. Whether they earn their
   place.
5. **Question thresholds.** Beside the framework's own, each question's choices are starting points: momentum's pace
   picking up at half as much again, a setback in the last 3 months being too soon, 6 months for a month standing out in
   questions 8 and 10, and the projection read a year ahead before 6 months.
6. **Placement, settled.** Answers have their own section, Financial Verdicts, beside Reports in the top bar, with the
   Dashboard's direction tiles above them. Whether a short answer also belongs on the Dashboard itself is still open.
7. **Short answer length. Settled by shortening it.** A general question is now an opening and a sentence for each
   subject, with the long run and the months that stood out moved into the detailed report. Each subject still gets a
   sentence of its own rather than a clause, which is what keeps them readable.
8. **A level.** No signal reads where a figure stands, so a steadily overdrawn current account reads as healthy. Whether
   a signal for that is wanted.
9. **Framework thresholds.** Setting aside data trusted below 0.4, a direction carried at 0.6 of the weight, enough
   recorded at 0.4, and confident at 0.75 and 0.6, all to tune against real data. So is leaning on the recent months:
   horizons weighted by how few months they reach back, and a year-on-year comparison keeping half its weight.
