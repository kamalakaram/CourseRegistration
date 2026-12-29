# Course Registration Waitlist

## Objective

This repository implements the bounded course-registration slice in `docs/REQUIREMENTS.md`: enrollment in one offering, dropping, prerequisite enforcement, and FIFO waitlist promotion. The goal is a runnable and testable service example, not a complete registration platform.

## Feature Overview

- Enrolls eligible learners while capacity remains.
- Adds eligible learners to the FIFO waitlist when the offering is full.
- Rejects duplicate learner IDs and learners who do not meet prerequisites.
- On drop, promotes the earliest currently eligible waitlisted learner.
- Skips and retains waitlisted learners who are currently ineligible.
- Serializes state-changing workflows with one lock owned by the offering.
- Includes a console demonstration and xUnit tests, including concurrent last-seat enrollment.

## Technology and Projects

- .NET 10 / C# with nullable reference types enabled.
- xUnit 2.9.3 and Microsoft.NET.Test.Sdk 17.14.1.
- `src/CourseRegistration.Core`: models and `EnrollmentService`.
- `src/CourseRegistration.Cli`: console demonstration.
- `tests/CourseRegistration.Tests`: automated tests.
- `CourseRegistration.slnx`: solution entry point.

There is no database, frontend, repository abstraction, or external runtime dependency beyond the .NET SDK and project packages.

## Prerequisites and Setup

Install the .NET 10 SDK. Clone the repository using its assigned remote URL, then enter the repository directory:

```sh
git clone <repository-url>
cd CourseRegistration
dotnet restore CourseRegistration.slnx
```

The assessment materials did not include a repository URL; replace `<repository-url>` with the URL provided by the project owner.

## Build, Run, and Test

Build the complete solution:

```sh
dotnet build CourseRegistration.slnx
```

Run the console demonstration:

```sh
dotnet run --project src/CourseRegistration.Cli
```

Run the xUnit suite:

```sh
dotnet test CourseRegistration.slnx
```

List discovered tests:

```sh
dotnet test --list-tests
```

Run the Release configuration used for the latest verification:

```sh
dotnet test --configuration Release
```

The four test files contain 31 automated xUnit test cases, counting each `[Theory]` data row. `dotnet test --list-tests` listed 31 cases. `dotnet test --configuration Release` reported 31 passed, 0 failed, and 0 skipped on 2026-12-29. The empty starter `UnitTest1.Test1` is no longer present.

## Expected Demonstration

The demo enrolls L001-L003, waitlists L004-L005, changes L004's eligibility to false, then drops L001. L004 is skipped and retained, and L005 is promoted. The observed final state is:

```text
Enrolled (3/3): L002, L003, L005
Waitlist (FIFO):
- L004 (prerequisites not met)
```

The observed enrollment, update, and drop results are:

```text
L001: Enrolled - The learner was enrolled.
L002: Enrolled - The learner was enrolled.
L003: Enrolled - The learner was enrolled.
L004: AddedToWaitlist - The learner was added to the waitlist.
L005: AddedToWaitlist - The learner was added to the waitlist.
L004: EligibilityUpdated - The learner's prerequisite eligibility was updated.
L001: Dropped - The learner was dropped and learner 'L005' was promoted.
Promoted learner: L005
```

## Business Assumptions

- The application manages exactly one `CourseOffering` in memory.
- Learner IDs are non-empty strings and are the identity key for duplicate checks.
- Prerequisite eligibility is supplied as a boolean and may change while a learner is waitlisted.
- An ineligible learner is rejected at waitlist entry. If an already-waitlisted learner later becomes ineligible, promotion skips but retains that learner in the same relative queue position.
- Eligibility is revalidated immediately before promotion. Eligibility changes alone do not trigger promotion; a drop does.
- FIFO ordering is the order in which serialized requests are added to the list. Ordering between simultaneous requests is not deterministic.

## Limitations and Follow-up Risks

- In-memory state is lost when the process exits.
- The lock coordinates service calls only within this process and offering instance.
- The concurrency test focuses on simultaneous attempts to take the last seat; concurrent drop/promotion stress behavior has not been separately tested.
- The tests cover available and full capacity, prerequisite rejection, duplicate IDs and requests, invalid and repeated drops, FIFO promotion, skipped-but-retained ineligible learners, eligibility changes, remaining queue order, open seats when nobody is eligible, and concurrent attempts for the last seat. The last-seat concurrency test verifies one enrollment, four waitlist entries, uniqueness, mutual exclusivity, and the capacity bound; simultaneous waitlist order is intentionally not asserted.
- Release verification on 2026-12-29: 31 passed, 0 failed, 0 skipped.
- The CLI is a deterministic demonstration, not an interactive registration UI.
- Assessment deliverables also include a design specification and an AI-use record; see `docs/DESIGN.md` and `docs/AI-USAGE.md`. Manually captured supporting evidence is tracked in `docs/evidence/README.md`.
