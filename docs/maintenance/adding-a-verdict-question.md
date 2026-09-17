# Adding a Verdict Question

What it takes to add a question to the verdict catalogue, in the order it is done, and the things that have caught
people out.

This is a maintenance document, not a design one. What a verdict is, how one is reached, and every question already in
the catalogue are in [Question Catalogue](../design/question-catalogue.md).

---

## The shape of it

A question **declares what it needs to know and how the answers combine**. It measures nothing itself: the signals do
that, once each per request, however many questions draw on them. So adding a question that uses existing signals is
cheap. Adding one that needs a *new* signal is a different and larger job.

```
QuestionIdDictionary   the slug
VerdictQuestion        Definition, Dimensions, readings, Read()
ServiceRegistration    registered, which is what puts it in the catalogue
```

Nothing else changes. Readings are code rather than a rules engine, because a `switch` is easier to read, check and
follow than a table of conditions.

---

## The three steps

### 1. Give it an id

A fixed slug in `Models/Verdicts/QuestionIdDictionary.cs`. It is the question's name in code and in a dashboard panel
pointing at it, so it does not change once anything has stored it.

### 2. Write the question

In `Services/Verdicts/Questions`, deriving from `VerdictQuestion` and declaring four things.

**Its definition**: the id, the question as the user reads it, and what it is really judging.

**Its dimensions**, from `QuestionDimensions`, which settles each subject's name, what counts as good news, and what votes
once:

```csharp
private static readonly VerdictDimension Savings =
    QuestionDimensions.Savings(DimensionRole.Lead, Caveats)
    with { IsRequired = true, Framing = DimensionFraming.AgainstLastYear };
```

| Part | Means |
|---|---|
| `Lead` | without it a reading cannot be named wherever the user has the subject |
| `Supporting` | adds a sentence and can turn one reading into another, but never stops an answer |
| `IsRequired` | the question does not apply at all where the user has none of the subject |
| `Caveats` | read alongside for the detailed report, and usable as a condition, but never voting |
| `Measure` | `Direction`, or `Steadiness` for a dimension judged by how much it swings |
| `Framing` | how the short answer describes this subject **for this question** |
| `FramingMonths` | the horizon the framing speaks from, which should be the one the reading judges |

**The votes are not yours to choose.** Every question votes the same signals for a subject, set in
`QuestionDimensions.AccountVotes` and `CommitmentVotes`, so a subject comes to one direction on every card and in the
trend tiles. A question that needs a particular signal's view reads it in `Read()`, from the votes or from what it
declares alongside, rather than by changing what decides the direction.

**Its readings**: one `VerdictReading(Id, Name, Opening)` per named outcome, each declaring whether it is good news:

```csharp
private static readonly VerdictReading Improved = new("improved", "Improved",
    "Your financial position has improved over the last 6 months.") { Sentiment = VerdictSentiment.Good };
```

`Sentiment` defaults to `Neutral`, which is the safe way round: an unjudged reading shows in the application's own
colour rather than being coloured green or red by accident. It drives the badge and a dashboard panel's top border.

**Its `Read()`**: a switch from the dimensions' results to a reading, or null where none fits.

### 3. Register it

```csharp
services.AddScoped<IVerdictQuestion, WhateverQuestion>();
```

Forget it and the question does not exist. Use an id twice and `VerdictService`'s constructor throws at startup.

---

## The signals available

| Signal | Kind | Weight | Horizons |
|---|---|---|---|
| `PeriodComparison` | Comparison | High | 3, 6, 24, 36 |
| `SameMonthsLastYear` | Comparison | High | 3, 6, 12 |
| `CommitmentCost` | Direction | High | 3, 6, 12 |
| `Direction` | Direction | Medium | 3, 6, 12 |
| `Steadiness` | Steadiness | Medium | 6, 12 |
| `SmoothedDirection` | Direction | Low | 6, 12 |
| `MonthlyMovement` | Direction | Low | 6, 12 |
| `ProjectedDirection` | Direction | Low | 3, 6, 12 |
| `UnusualMonths` | UnusualMonths | **None** | 12 |

`PeriodComparison` has no 12 month horizon because the twelve months before the last twelve are the same months
`SameMonthsLastYear` compares. It carries 24 and 36 instead, because its earlier stretch never overlaps itself and
nothing else can reach that far.

Every signal but `CommitmentCost` is measured for each account type the user has; `CommitmentCost` is measured for
recurring payments as a whole.

---

## Traps

**A signal that cannot vote throws, at request time.** `VerdictAnalysis.Judge` refuses a vote from a signal whose kind
does not suit the dimension's measure, or that carries no weight, with an `InvalidOperationException`. The compiler will
not catch it. In practice:

- **`UnusualMonths` can never vote.** Weight `None`. It is a caveat, always.
- **`Steadiness` votes only on a dimension whose `Measure` is `Steadiness`.** Everywhere else it is a caveat.
- **Only Direction and Comparison signals vote** on a dimension measured by direction.

**A conclusion has to belong to its signal's kind.** `SignalFinding` throws in its initialiser otherwise. A Direction
signal concludes Rising, Flat or Falling; a Comparison one Higher, About the same or Lower; a Steadiness one Steadier,
As steady or Swinging more; `UnusualMonths` one of its two. Every kind may conclude Not enough to say.

**`Read()` is asked even when a lead did not resolve.** It is called wherever *any* lead reached a direction, so readings
must be written as "any type that…" rather than assuming every dimension settled. A reading named without every lead
still answers as partly answered. Reading a dimension's `Outcome` directly in a `switch` is what makes a question unable
to answer at all when one subject is Mixed, which may be right, and is right for "Is my wealth accumulating?", but it
should be a decision rather than an accident.

**A direction may have leaned on the recent months.** Where a subject's settled run pulls several ways, the framework
votes again leaning on the recent months before calling it mixed, and marks the result `LeansOnRecent`. A question about
the longer run reads that mark rather than taking such a direction as settled: question 3 treats a rise reached that way
as a recent rise rather than reliance, and question 9 never lets it stand in for the longer run.

**Absent is not "not enough to say".** Someone with no credit card owes nothing on one, rather than an unknown amount.
`IsRequired` is how a question says it does not apply.

**Unclear is never read as no.** A reading that turns on a signal which could not be read clearly must give no clear
answer rather than the reading for no. A projection that could not be read is not a trajectory unlikely to hold.

**Pick a framing, or the card will read like its neighbours.** Nine questions read the same three subjects, and
describing the subject rather than answering the question made seven cards share every sentence they had. `Direction`
is the default and is right where the question really is about which way things are heading; otherwise choose the
framing that matches what the question turns on.

---

## Reading helpers

`VerdictQuestion` gives `Read()` a small set, and **a way of reading that a second question needs joins these rather
than being copied**:

| Helper | Answers |
|---|---|
| `ClearConclusion` | what one signal concluded, clearly enough to rely on |
| `ClearDirection` | which way one signal clearly pointed, at the first of the horizons given |
| `CountedFinding` | a finding that counted however clearly, for its figures |
| `DirectionOf` | the direction a dimension came to |
| `IsImprovement`, `IsWorsening` | whether a direction is moving, and the way that is good news |
| `StoodOutWithin` | the months that stood out within a dimension's last few |
| `Present` | the results for the subjects the user has |

`ClearConclusion` passes over a finding sitting close to its line: it is no basis for naming a reading. `CountedFinding`
does not, because a figure is a figure whatever its clarity.

---

## Wording rules

Every sentence lives in `VerdictWording`. Nothing is generated.

- **No words from the workings.** No signal, confidence score, weight or standard deviation.
- **Confidence shapes the verb.** "Your savings have grown" when confident, "appear to have grown" when not.
- **Movement is never called saving or income**, and a card's figure is what is owed on it, never spending.
- **Amounts are only ever given for one subject.** Conclusions combine across types; figures never do.
- **Describe, never advise.**
- **Happening together is never called a cause.** "Rising while your savings weaken", never "because".

---

## What you get without asking

- **The dashboard picks it up.** `PanelCatalogue` reads `VerdictService.Catalogue`, so the question can be a panel as
  soon as it is registered. Verdict panels prefer `Auto` width and share the section's icon.
- **Signals are measured once.** `SignalFindings` measures each signal at most once a request, so a question that draws
  on signals other questions already use costs almost nothing.
- **A single answer is available** through `VerdictService.Answer(id)`, which is what a dashboard panel uses rather than
  answering all fifteen.

---

## Checklist

- [ ] Slug in `QuestionIdDictionary`
- [ ] Class in `Services/Verdicts/Questions` declaring only its definition, dimensions, readings and `Read()`
- [ ] Any signal it needs beyond the shared votes declared as a caveat, never added as a vote
- [ ] Readings written as "any type that…", not assuming every lead resolved
- [ ] Every reading's `Sentiment` considered, including the ones that are genuinely neutral
- [ ] A framing chosen deliberately, with `FramingMonths` matching the horizon the reading judges
- [ ] A reading about the longer run checks `LeansOnRecent`
- [ ] Registered as `IVerdictQuestion`
- [ ] Read on the Verdicts page against real data, not just built
- [ ] `docs/design/question-catalogue.md` updated, since that is the catalogue of record
