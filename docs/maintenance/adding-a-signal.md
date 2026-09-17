# Adding a Signal

What it takes to add a signal to the catalogue, in the order it is done, and the things that have caught people out.

This is a maintenance document, not a design one. What signals are, how findings become an answer, and the catalogue
itself are in [Question Catalogue](../design/question-catalogue.md). Adding a *question* that draws on signals already
here is a smaller job: see [Adding a Verdict Question](adding-a-verdict-question.md).

---

## The shape of it

A signal **measures one thing about the data, for any question to draw on**. It is question-independent and neutral: it
says which way something moved, never whether that is good news, because that depends on the subject and on what is
being asked.

```
SignalIdDictionary    the slug
ISignal               Definition + Measure()
ServiceRegistration   registered, which is what puts it in the catalogue
```

**A signal reads cached report data through the same analysis helpers the reports use**, so it can never disagree with
the report that shows what it measures. That link is not decoration: each finding carries a `ReportId`, and the detailed
report turns it into "See it in its report". A signal nobody can go and look at is a signal nobody can check.

---

## The three steps

### 1. Give it an id

A fixed slug in `Models/Verdicts/SignalIdDictionary.cs`. Questions name signals by it, and `SignalFindings` throws if a
question names one that is not registered.

### 2. Write the signal

There are two shapes, and which you need depends on the subject.

**Reading where accounts stand: derive from `PositionSignal`.** It settles once what every such signal shares, and gives
you a finding per account type the user has open accounts of, at each of the signal's horizons:

```csharp
public class WhateverSignal : PositionSignal
{
    public WhateverSignal(PositionsCache positions) : base(positions) { }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.Whatever,
        "Whatever",                                   // how the detailed report heads it
        "What it measures, in a sentence.",           // shown beneath, for the reader
        SignalKind.Direction,
        SignalWeight.Medium,
        SignalHorizons.All)
    {
        ReportId = ReportIdDictionary.Movement        // where it can be seen
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context) { … }
}
```

`MeasureFor` is called once per type per horizon. The context carries the type, its open accounts, its closed ones, the
type's **total** as a monthly series, the open window, and the months that stood out.

**Reading anything else: implement `ISignal` directly**, as `CommitmentCostSignal` does for recurring payments. Then
`Measure()` is yours, and it returns a finding per subject per horizon.

### 3. Register it

```csharp
services.AddScoped<ISignal, WhateverSignal>();
```

Forget it and every question naming it throws. Use an id twice and `SignalFindings`' constructor throws at startup.

---

## What the base gives you

Deriving from `PositionSignal` is worth it for these, and using them is what keeps signals agreeing with one another:

| Member | Does |
|---|---|
| `MeasureComparison` | one stretch of months against another, with the usual swing as the line |
| `MeasureDirection` | which way a series is heading, judged as the Dashboard tiles judge it |
| `UsualMovements` | the type's total's movements over the year up to the open window |
| `EvidenceFor` | what the signal could have had and what it used, across any windows |
| `Freshness` | how current the figures are |
| `ClarityAgainstLine` | how far past the line between two conclusions a figure sits |
| `Finding`, `NotEnough` | building the finding itself |
| `Share`, `MonthsFrom`, `MonthsBetween`, `ValuesBetween`, `MonthRange` | the small things |
| `MovementLine`, `UsualSwingLine` | the detail lines, worded the same way everywhere |

**Account signals read the type's total, not each account.** Per account, money moved into a newly tracked account
reads as a fall, because that account's first month has no movement. `ProjectedDirection` is the one exception, because
it reuses report 8e's projection, which works per account by its own design.

---

## Choosing the definition

**Kind** decides which conclusions are legal and where the signal may vote:

| Kind | May conclude |
|---|---|
| `Direction` | Rising, Flat, Falling |
| `Comparison` | Higher, About the same, Lower |
| `Steadiness` | Steadier, As steady, Swinging more |
| `UnusualMonths` | Nothing unusual, Some months stood out |

Any kind may conclude `NotEnoughToSay`. **`SignalFinding` throws in its initialiser** for a conclusion that does not
belong to its kind, so this is caught the first time the signal runs rather than at compile time.

**Weight** is `High`, `Medium`, `Low` or `None`. The existing spread is deliberate: a comparison loses nothing about the
months it compares, so it weighs most; an average gives up how the months ran, so it sits in the middle; a count of
months, or a smoothed figure that blurs where a change happened, weighs least.

**`None` means the signal can never vote.** `UnusualMonths` carries it, and `VerdictAnalysis.Judge` throws if a question
lists a weightless signal among a dimension's votes. Use it for something that is a caveat by nature.

**Horizons** come from `SignalHorizons`: `All` (3, 6, 12), `ThreeAndSix`, `SixAndTwelve`, `Year`, or `ShortAndLongRun`
(3, 6, 24, 36). A finding is made for each, and the framework weighs them in three groups: the recent months, the
settled run, and the long run behind it. Where a result leans on the recent months, a signal's shorter horizons take
more of its weight.

**`IsYearOnYear`** marks a signal that sets the recent months against the same months a year earlier at every horizon,
as `SameMonthsLastYear` does. It keeps half its weight where a mixed result leans on the recent months, since it reaches
back a year however short its horizon. Set it on anything else that compares with a year ago.

---

## Confidence, which is where the care goes

`SignalConfidence` has five parts, each from nothing to one, and **a finding is only as confident as its weakest part**:

| Part | Is |
|---|---|
| `Coverage` | how much of what could have been recorded was |
| `Length` | whether there was enough history for the method |
| `Freshness` | how current the figures are |
| `Comparability` | whether the same accounts were tracked across everything compared |
| `Clarity` | how far past the line between two conclusions it sits |

The first four together are the finding's **data**. Clarity is kept apart deliberately: a finding near a line on plenty
of data reads as close to call rather than as too little to go on, and **only too little data can set a finding aside**.
One close to its line still votes, for as little as its clarity allows.

`Comparability` defaults to one and is what an account first recorded part way through a comparison costs it. Measure it
by the **figures** those accounts contribute rather than by counting accounts, so a small account opened recently costs
far less than a card that has carried most of the total.

---

## Traps

**Clarity has to be measured against the same line the conclusion used.** If a judgement compares a total move against
a widened line, clarity must too. Measuring one against the line and the other against a month's swing gives a finding
that is confident and wrong, and nothing will tell you.

**The usual swing leaves out the months that stood out, and the caller names them.** `SeriesAnalysis.SpreadWithout` and
`WobbleWithout` take the months to exclude rather than finding their own, so that what a verdict tells someone stood out
is exactly what its swing left out. Measuring outliers again by a rule of its own gave two answers on one card.
`PositionSignalContext.StoodOut` is the set to pass.

**This trimming is for verdicts only.** The reports and the Dashboard's trend tiles keep the ordinary spread, so a
verdict's usual swing can be narrower than report 8c's usual range. That is intended, and saying so in the signal's
remarks saves the next reader working it out.

**A finding that concludes nothing still carries evidence.** Use `NotEnough`, give it the reason in its own words, and
set `Length` to how much of the history the method wanted was there. The detailed report shows why a finding could not
count, and "There is not enough history yet" comes from that number.

**Say why, not how.** Detail lines are read by the user. No signal names, no confidence scores, no weights, no standard
deviations. `UsualSwingLine` and `MovementLine` exist so that the same fact is worded the same way wherever it appears.

**Put a shared measure in `Context`, not `Details`.** Several findings about one subject measure against the same swing;
repeating it under each made the rows look like separate reasons for one conclusion. The detailed report shows a
`Context` line once per subject where more than one signal shares it.

**Anchor on the open window unless prices are involved.** Account signals use `data.OpenWindow`; `CommitmentCost` uses
today, because prices are known to the day. That difference is why a card reading both used to say it was "as at" a
month later than the rest of the page, and why an answer now takes the earliest anchor among its findings.

---

## After it exists

A new signal changes nothing on its own. It is measured only where it votes or a question reads it alongside, and
`SignalFindings` measures it at most once a request however many questions do.

**Votes are shared, not per question.** `QuestionDimensions.AccountVotes` and `CommitmentVotes` decide a subject's
direction for every question and the trend tiles at once, so a subject reads the same on every card. Adding a signal
there **changes every answer that reads the subject, and the tiles**. Reading it alongside in one question changes only
the readings that use it. Read the affected cards against real data rather than trusting that the signal is correct in
isolation.

---

## Checklist

- [ ] Slug in `SignalIdDictionary`
- [ ] Derived from `PositionSignal` where it reads accounts; `ISignal` otherwise
- [ ] Kind, weight and horizons chosen deliberately, and every conclusion legal for the kind
- [ ] `ReportId` set, so a reader can go and look at what it measures
- [ ] `IsYearOnYear` set where it compares with the same months a year earlier
- [ ] All five parts of confidence considered, including the ones that are simply one
- [ ] Clarity measured against the same line the conclusion used
- [ ] The months that stood out passed in rather than found again
- [ ] Detail lines free of any word from the workings
- [ ] Registered as `ISignal`
- [ ] Decided whether it joins the shared votes or is only read alongside
- [ ] Every card and the trend tiles read against real data where it votes
- [ ] `docs/design/question-catalogue.md` updated, since its signal table is the record
