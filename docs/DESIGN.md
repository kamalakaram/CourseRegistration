# Design Specification

## Scope and Requirements

This service slice implements enrollment, dropping, and waitlist promotion for one `CourseOffering`. The assessment requires capacity enforcement, duplicate prevention, prerequisite checks, FIFO promotion, clear invalid-operation results, focused tests, and documented AI use. This design makes the stated policy explicit: learners who become ineligible while waiting are skipped during promotion but remain in their original queue position. Eligibility is checked on enrollment and rechecked immediately before promotion.

## Architecture

The existing solution has three projects:

- `CourseRegistration.Core` contains domain models and the enrollment service. It has no database or repository layer.
- `CourseRegistration.Cli` is a runnable console demonstration that calls the public service APIs.
- `CourseRegistration.Tests` contains xUnit tests referencing Core.

This split keeps business behavior independent from the console and allows tests to exercise the service directly. One `EnrollmentService` owns the enrollment workflows. Separate application layers or repositories are unnecessary for one offering and in-memory state.

## Domain Model

- `CourseOffering` owns a positive `Capacity`, enrolled learners, and the waitlist. Its collection properties return read-only defensive snapshots. Internal methods perform state changes and check capacity and ID-based state conflicts.
- `Learner` has an immutable, non-whitespace ID and current prerequisite eligibility. The eligibility update method is internal; the service updates waitlisted eligibility.
- `WaitlistEntry` references its `Learner`. Queue position is represented by insertion order in `List<WaitlistEntry>`, not by a timestamp or stored position.
- `OperationResult` carries a typed `OperationStatus`, a non-empty message, and an optional promoted learner ID.

## Enrollment

`EnrollmentService.Enroll` holds the offering's shared lock for the complete operation and applies this order:

1. Reject a null learner or invalid ID.
2. Reject an ID already enrolled.
3. Reject an ID already waitlisted.
4. Reject unmet prerequisites.
5. Enroll if capacity remains; otherwise append a `WaitlistEntry`.

IDs, not object identity, define duplicates. `CourseOffering` also guards duplicate registration states in its internal mutation methods. An ineligible learner cannot join the waitlist.

Learner IDs are compared using exact, case-sensitive string equality. Null, empty, and whitespace-only IDs are rejected.

## Drop and FIFO Promotion

`Drop` returns `InvalidRequest` for a null, empty, or whitespace ID and `LearnerNotEnrolled` for a valid ID not currently enrolled. For a valid enrolled learner, it holds the offering lock while removing that learner and invoking the private `PromoteWaitlist` helper.

The helper scans a FIFO snapshot. Ineligible entries are skipped without removal or reordering. For an eligible entry, `CourseOffering.TryPromoteWaitlistedLearner` checks eligibility and capacity again under the same lock, adds the learner to enrollment, and removes only that waitlist entry. If no learner qualifies, the opened seat remains available. The operation result reports `Dropped` and, when promotion occurs, includes `PromotedLearnerId`.

Eligibility can change through `UpdateWaitlistedLearnerEligibility`. That operation takes the same lock, finds the learner by ID, and uses the internal learner mutator. It does not trigger promotion; promotion occurs on a later drop.

## Invariants

- `0 <= Enrolled.Count <= Capacity`.
- A learner ID occurs at most once in enrollment and at most once in the waitlist.
- A learner ID cannot be in both states.
- Only eligible learners can enter enrollment or the waitlist through the service.
- A waitlisted learner is checked again before promotion.
- Promotion removes only the promoted entry; all remaining entries keep their relative FIFO order.
- Invalid and duplicate operations do not mutate state.

## Synchronization and State Reads

`CourseOffering` owns one private synchronization object, exposed internally to Core so `EnrollmentService` can use it as the shared boundary. Enroll, drop-plus-promotion, and waitlisted eligibility updates all lock that object. The offering's internal mutation methods also lock it; C# monitor locks are reentrant, so service workflows can call those methods while already holding the same lock. Snapshot getters lock while copying the lists and return read-only wrappers over the copies.

This provides process-local synchronization for the single in-memory offering. It is not a cross-process or distributed lock. Separate reads of `Enrolled` and `Waitlist` are individually synchronized snapshots, not one combined snapshot at a single instant if another service operation runs between reads.

The defensive snapshots isolate collection membership and ordering from subsequent modifications to the offering. They are shallow snapshots: learner objects referenced by the collections retain their current eligibility state. Business decisions involving eligibility are performed under the offering's synchronization lock.


Atomicity is provided within the running process for operations sharing the same CourseOffering instance and synchronization lock. This does not provide database transaction guarantees, rollback semantics, or cross-process coordination.


## Technical Decisions and Trade-offs

- **.NET 10 and C#:** The existing projects target `net10.0`; nullable reference types and implicit usings are enabled. This uses the supplied environment and avoids introducing another runtime or language.
- **`List<WaitlistEntry>`:** Appending preserves FIFO order and scanning allows promotion to skip an ineligible entry while retaining it. For this bounded in-memory assessment, a linear scan is simpler than maintaining additional indexes or position metadata.
- **In-memory storage:** This is within the assessment's stated fallback and scope; process restart loses all state. No database is required.
- **One shared `CourseOffering` lock:** Capacity checks and changes, and drop-plus-promotion, are multi-step operations. One lock protects the relevant state as a unit. Thread-safe collection operations alone would not make those business workflows atomic.
- **One `EnrollmentService`:** All public business operations have one clear owner. A policy framework or separate validation service would add indirection without a current second use case.
- **xUnit:** The existing test project uses xUnit 2.9.3 and Microsoft.NET.Test.Sdk 17.14.1. Tests use independent offering/service instances and assert both statuses and resulting state.

## Limitations

- State is in memory and scoped to one offering; it is not persisted across process restarts.
- Eligibility is a boolean supplied by the caller, not derived from a course catalog or an external academic record.
- The lock protects only callers sharing this `CourseOffering` instance within this process.
- Concurrent lock acquisition order is unspecified; FIFO represents the order in which serialized enrollment operations append to the list.
- The test suite verifies concurrent enrollment for the last seat. It does not include a separate concurrent drop/promotion stress test.
- This project does not provide identity management, a network API, or a configurable waitlist policy.

## Testing Strategy and Current Coverage

The xUnit project has four test files and 31 discovered cases, counting each `[Theory]` data row: 11 enrollment cases, 9 drop cases, 10 waitlist-promotion cases, and 1 concurrency case. Coverage checks returned statuses and resulting enrollment/waitlist state for capacity boundaries, prerequisites, duplicates, invalid and repeated drops, FIFO promotion, ineligible learners retained in place, eligibility changes, open seats when no waitlisted learner is eligible, and concurrent attempts to occupy the final seat. The concurrency test does not assert queue order for simultaneous requests. The current Release verification reported 31 passed, 0 failed, and 0 skipped.
