# AI-Assisted Engineering Record

This record summarizes the actual Copilot-assisted activities in this assessment. Prompt entries are faithful summaries of the requests, not claims that they are verbatim exports. No screenshots or exported Copilot transcripts are claimed to exist. The current workspace did not contain this file before this update; the record is reconstructed from the conversation history.

## 1. Requirement Analysis

- **Tool and mode:** GitHub Copilot Chat, Ask.
- **Prompt record:** Analyze `docs/REQUIREMENTS.md` as a senior architect. Identify functional requirements, invariants, workflows, prerequisite/waitlist policy alternatives, edge cases, concurrency, tests, architecture, and ambiguities. Do not edit files or generate code. Follow-up prompts asked to refine the analysis using review observations and distinguish explicit assessment requirements from recommendations.
- **AI response summary:** Identified enrollment, waitlisting, dropping, prerequisite rules, state invariants, and a proportional in-memory service design. The follow-up established the chosen policy: recheck eligibility on entry and promotion; skip and retain ineligible waitlisted learners without blocking eligible learners behind them.
- **Suggestions:** The explicit skip-and-retain policy and stated assumptions were accepted. Clarifications supplied by later user instructions were incorporated.
- **Files affected:** None.
- **Verification:** Compared the analysis with the acceptance criteria in `docs/REQUIREMENTS.md`; this was analysis, not executable verification.
- **Outcome:** The analysis informed design decisions; no repository files were changed in this activity.

## 2. Technical Research

- **Tool and mode:** GitHub Copilot Chat, Ask.
- **Prompt record:** Research FIFO collection choices, synchronization (`lock`, `SemaphoreSlim`, thread-safe collections), proportionate application design, and xUnit approaches for a single-course in-memory .NET 10 implementation. Prioritize Microsoft/.NET and xUnit documentation, explain trade-offs, and provide source URLs. Do not code or edit files.
- **AI response summary:** Compared `Queue<T>`, `LinkedList<T>`, and `List<T>`; recommended a list scan because skipped entries must remain in their queue positions. Recommended one shared lock for multi-step operations and behavior-focused xUnit tests.
- **Sources cited in the response:** [Queue<T>](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.queue-1), [LinkedList<T>](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.linkedlist-1), [C# lock statement](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/lock), [SemaphoreSlim](https://learn.microsoft.com/en-us/dotnet/api/system.threading.semaphoreslim), and [xUnit](https://xunit.net/).
- **Suggestions:** `List<WaitlistEntry>` and one shared lock were accepted. A more complex queue index and `SemaphoreSlim` were not selected for this bounded synchronous service.
- **Files affected:** None.
- **Verification:** Those decisions are reflected in the code and project configuration. Web-page captures are not stored in the repository; source links are recorded above.
- **Outcome:** Research informed decisions but did not itself verify runtime behavior.

## 3. Architecture Planning

- **Tool and mode:** GitHub Copilot Chat, Ask (not Plan mode).
- **Prompt record:** Prepare and refine a code-free implementation plan based on the requirements, existing three-project structure, and agreed choices: .NET 10, console application, one offering, in-memory state, list-based FIFO, skip-and-retain policy, eligibility revalidation, shared offering lock, no repository/database/frontend, and xUnit. Include file placement and reasons.
- **AI response summary:** Kept `CourseRegistration.Core`, `CourseRegistration.Cli`, and `CourseRegistration.Tests`; placed models and service in Core, demonstration in CLI, and workflow tests in Tests. Refinements emphasized read-only snapshots, ID-based uniqueness, typed statuses, and private promotion behavior.
- **Suggestions:** Existing project boundaries and a single service were accepted. Suggestions conflicting with the explicit constraints were superseded, including publicly mutable collections or public arbitrary promotion.
- **Files affected:** None.
- **Verification:** Compared the planned project/file placement with `CourseRegistration.slnx` and project references. Planning itself is not runtime-verifiable.
- **Outcome:** The plan informed later implementation; this activity changed no files.

## 4. Domain Model Implementation

- **Tool and mode:** GitHub Copilot coding agent, Agent/workspace edit.
- **Prompt record:** Implement only `CourseOffering`, `Learner`, `WaitlistEntry`, and typed `OperationResult` in Core. Use nullable-aware C#, constructor validation, immutable IDs, controlled eligibility updates, safe read-only collection snapshots, no external dependencies, and do not modify CLI/tests or implement the service.
- **AI response summary:** Added the four models. A later engineering refinement added one offering-owned synchronization object, synchronized snapshots and internal mutations, and made the eligibility updater internal.
- **Suggestions:** The minimal model split and defensive snapshots were accepted. The initial public eligibility updater was changed to internal after review. Collection mutations remained internal.
- **Files affected:** `src/CourseRegistration.Core/Models/CourseOffering.cs`, `Learner.cs`, `WaitlistEntry.cs`, and `OperationResult.cs`.
- **Verification:** `dotnet build CourseRegistration.slnx` succeeded after the model changes.
- **Outcome:** Build success verified compilation; concurrency behavior was not claimed verified at that stage.

## 5. EnrollmentService Implementation

- **Tool and mode:** GitHub Copilot coding agent, Agent/workspace edit.
- **Prompt record:** Implement `EnrollmentService` using the existing offering lock for enrollment, drop-plus-promotion, and waitlisted eligibility updates. Preserve ID-based duplicate rules and capacity, keep promotion private, revalidate eligibility, skip but retain ineligible entries, return typed statuses, and do not implement CLI/tests or add infrastructure.
- **AI response summary:** Added the service, an internal atomic waitlist-to-enrollment operation, and result statuses for eligibility updates and non-waitlisted learners.
- **Suggestions:** The shared-lock service boundary, private promotion helper, and ID-based checks were accepted. The internal offering move and two statuses were added because the existing API lacked the operations needed to preserve the stated invariants.
- **Files affected:** `src/CourseRegistration.Core/Services/EnrollmentService.cs`, `CourseOffering.cs`, and `OperationResult.cs`.
- **Verification:** `dotnet build CourseRegistration.slnx` succeeded for Core, CLI, and Tests.
- **Outcome:** Compilation was verified. Concurrency correctness awaited focused tests.

## 6. Test Generation and Correction

- **Tool and mode:** GitHub Copilot coding agent, Agent/workspace edit.
- **Prompt record:** Add xUnit tests for enrollment, drops, FIFO/promotion/eligibility transitions, and concurrent requests for the last seat. Assert statuses and actual state; keep setup independent; do not change production code; run build and tests.
- **AI response summary:** Added the four named behavior test files. The initial test run had **5 failed, 27 passed, 0 skipped, 32 total**. The five failures were promotion fixtures that tried to place initially ineligible learners on the waitlist, contrary to the service's enrollment rule.
- **Suggestions:** The test intent was retained, but fixtures were corrected to enqueue learners while eligible and then change eligibility through `UpdateWaitlistedLearnerEligibility`. Production code was not changed to make the tests pass.
- **Files affected:** `EnrollmentTests.cs`, `DropTests.cs`, `WaitlistPromotionTests.cs`, and `ConcurrencyTests.cs`; `WaitlistPromotionTests.cs` was corrected after the initial failures.
- **Verification:** After fixture correction, `dotnet test CourseRegistration.slnx` reported **32 passed, 0 failed, 0 skipped**. At that time, the empty starter `UnitTest1.Test1` was still included in the total.
- **Concurrency timeout refinement:** A later prompt requested a 10-second readiness timeout, release of the start gate on timeout, and safe awaiting of worker tasks. The timeout cleanup was added only to `ConcurrencyTests.cs`. Its first test run passed all 32 but emitted xUnit2020 for `Assert.True(false, ...)`; this was changed to `Assert.Fail(...)`. The timeout path has not been deliberately forced by a test.
- **Historical final result:** The earlier recorded command, `dotnet test CourseRegistration.slnx --configuration Release`, reported **32 passed, 0 failed, 0 skipped** while the empty starter `UnitTest1.Test1` was present.
- **Latest verification (2026-12-29):** Ran `dotnet test --list-tests`, which listed **31** test cases, followed by `dotnet test --configuration Release`, which reported **31 passed, 0 failed, 0 skipped**. The empty starter test has since been removed; the current test directory contains the four named test files only.

## 7. CLI Demonstration

- **Tool and mode:** GitHub Copilot coding agent, Agent/workspace edit.
- **Prompt record:** Modify only `src/CourseRegistration.Cli/Program.cs`: create capacity 3, enroll L001-L005, display each status/message, make L004 ineligible through the service, drop L001, report promotion and final ordered state/count. Use public APIs only.
- **AI response summary:** The demo queues L004 before L005; after L004's eligibility update, dropping L001 skips and retains L004 and promotes L005.
- **Suggestions:** Accepted. No domain or test files were changed for this task.
- **Files affected:** `src/CourseRegistration.Cli/Program.cs`.
- **Verification:** `dotnet build CourseRegistration.slnx` succeeded and `dotnet run --project src/CourseRegistration.Cli` completed successfully.
- **Actual captured CLI output:**

```text
Course registration demonstration
Offering capacity: 3

Enrollment requests:
L001: Enrolled - The learner was enrolled.
L002: Enrolled - The learner was enrolled.
L003: Enrolled - The learner was enrolled.
L004: AddedToWaitlist - The learner was added to the waitlist.
L005: AddedToWaitlist - The learner was added to the waitlist.

Waitlist eligibility change:
L004: EligibilityUpdated - The learner's prerequisite eligibility was updated.
L004 remains in its FIFO position; eligibility will be checked again during promotion.

Drop and promotion:
L001: Dropped - The learner was dropped and learner 'L005' was promoted.
Promoted learner: L005

Final state:
Enrolled (3/3): L002, L003, L005
Waitlist (FIFO):
- L004 (prerequisites not met)
```

## 8. AI-Assisted Code Review

- **Tool and mode:** GitHub Copilot Chat, Ask.
- **Prompt record:** Review the implementation against all seven acceptance criteria, focusing on business logic, concurrency, quality, tests, CLI, and production readiness. Do not change files; report severity and distinguish defects from gaps and optional improvements.
- **AI response summary:** No confirmed functional defect was identified in enrollment, drop, prerequisite, or FIFO behavior. The review identified missing assessment documentation, noted the concurrency readiness wait had no timeout, and suggested concurrent drop/promotion coverage and a combined cross-collection snapshot as optional follow-ups.
- **Suggestions:** Documentation was subsequently prepared. The readiness timeout was implemented in `ConcurrencyTests.cs` after a separate prompt. Concurrent drop stress coverage and a combined snapshot remain optional and were not added.
- **Files affected:** The review itself changed none. The later timeout refinement affected `ConcurrencyTests.cs`; documentation activities create/update this record and `README.md`.
- **Verification:** The review was static. The latest Release test result, rerun on 2026-12-29, is **31 passed, 0 failed, 0 skipped**. CLI verification is recorded above. The review does not establish cross-process or distributed concurrency behavior.
- **Outcome:** No production change was made from the review itself.

## 9. Documentation Updates

- **Tool and mode:** GitHub Copilot coding agent, Agent/workspace edit.
- **Prompt record:** Inspect the current README, design specification, AI-use record, requirements, evidence notes, project/test structure; run `dotnet test --list-tests` and `dotnet test --configuration Release`; update documentation to match current behavior and actual test output, preserve prior results, and do not modify code or tests.
- **AI response summary:** Confirmed the empty starter test was no longer present, the test listing contained 31 cases, and the Release run passed all 31. Updated README and design coverage counts and recorded this verification while retaining the historical 32-test results.
- **Suggestions:** The verified 31-case count and updated test coverage descriptions were accepted. Historical results were preserved rather than rewritten. No code, tests, architecture, screenshots, or external evidence were added.
- **Files affected:** `README.md`, `docs/DESIGN.md`, and `docs/AI-USAGE.md`.
- **Verification:** Before documentation edits, `dotnet test --list-tests` listed 31 cases and `dotnet test --configuration Release` reported 31 passed, 0 failed, 0 skipped. Final documentation consistency was checked against those outputs.
- **Outcome:** Documentation updated only; implementation and test logic were unchanged.

## Evidence Still to Capture

- Raw Copilot Ask/Agent exports or screenshots, if the evaluator requires them. This document is a faithful summary, not an exported transcript.
- Screenshots or archived terminal captures, if required. The actual CLI text output is recorded above, but no screenshot is claimed.
- `Course-Registration-Rubric-Score.md`, if supplied by the assessment owner; it was not present in the received materials.
- Archived technical-research source pages, if required; source URLs are included above, but page captures are not stored.
