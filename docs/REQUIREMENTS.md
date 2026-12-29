# AI Engineering Assessment – Course Waitlist

## 1. Objective

Complete one bounded course-registration feature using AI as an engineering assistant.

The assessment is intended to demonstrate:

- Clear task decomposition.
- Thoughtful review of AI-generated output.
- Independent verification.

The objective is to deliver a reliable service slice, not a complete registration platform.

## 2. Problem Statement

Implement enrollment, dropping, and FIFO waitlist promotion for one course offering.

A learner may enroll only once. When the course is full, eligible learners may join the waitlist. If a seat opens, promote the earliest eligible learner.

Use the starter project's data model. If no starter project is provided, a small service or command-line prototype with an in-memory store is sufficient.

State the prerequisite and waitlist assumptions. In particular, define whether an ineligible learner is skipped or remains waiting, and apply that policy consistently.

## 3. Acceptance Criteria

1. **Enrollment with available capacity:** Enrollment succeeds when capacity remains and the learner satisfies the stated prerequisite rule.
2. **Waitlisting when full:** When the course is full, an eligible learner joins the waitlist once. Duplicate enrollment requests do not create duplicate records.
3. **Drop and promotion:** Dropping an enrolled learner opens a seat and promotes the earliest eligible waitlisted learner according to the documented eligibility policy.
4. **Prerequisite enforcement:** An ineligible learner is not enrolled or promoted. The documented policy for skipping or retaining that learner is applied consistently.
5. **Invalid and duplicate operations:** Invalid requests and duplicate drops return clear results without corrupting enrollment, capacity, or waitlist state.
6. **Automated test coverage:** Tests cover:
   - Available capacity.
   - Full capacity.
   - Duplicate requests.
   - FIFO promotion.
   - Prerequisite failure.
   - Invalid or repeated drops.
   - If the starter uses concurrent requests, preserve its transaction or locking pattern and add a focused concurrency test where practical.
7. **AI-assisted engineering evidence:** Use AI for at least one engineering activity. Record the prompts used, relevant AI response or summary, whether each suggestion was accepted, edited, or rejected, and how the resulting work was verified.

## 4. Scope Boundaries

Implement only one offering's enrollment, drop, and waitlist-promotion slice.

Do not add the following unless the starter project requires them:

- A frontend.
- A course catalog.
- Payments.
- Identity integrations.
- Multi-term registration.
- Deployment.
- A new database.

Do not implement separate greenfield, brownfield, and ambiguous scenarios. Work in the supplied starter project; otherwise use the minimal service or CLI fallback described in the problem statement.

State the prerequisite and waitlist assumptions. Do not build a configurable policy engine.

## 5. Required Deliverables

### 5.1 Runnable implementation

Runnable code for the scoped feature.

### 5.2 Focused automated tests

Automated tests covering the relevant acceptance criteria.

### 5.3 Design specification

Describe:

- The service boundary.
- Relevant data/API design.
- Enrollment and capacity invariants.
- The waitlist-promotion rule.
- The concurrency or persistence approach.
- Key assumptions and trade-offs.

Keep the design proportionate to this bounded feature.

### 5.4 AI prompt and usage record

Include:

- The prompts used.
- Relevant AI response excerpts or summaries.
- How suggestions were accepted, edited, or rejected.
- The files or decisions informed by the suggestions.
- Verification evidence for AI-assisted changes.

### 5.5 Setup and run instructions

Provide brief setup and run instructions, including the commands used to execute the tests.

### 5.6 Limitations and follow-up risks

Provide a concise summary of limitations or follow-up risks discovered within scope.

## 6. Candidate Expectations

- Start by understanding the supplied project's existing interfaces, persistence, and test conventions.
- State the prerequisite and waitlist assumptions, including what happens when an ineligible learner reaches the front of the queue.
- Use AI for at least one engineering activity, but independently review and verify any AI-generated suggestion before relying on it.
- Do not include credentials, secrets, or unnecessary sensitive data in prompts or submitted prompt records.
- Prioritize correct capacity and queue behavior, focused tests, understandable changes, and evidence of independent review over feature count or extra infrastructure.
- Submit the implementation and all listed deliverables together so the work can be run and reviewed.

## 7. Suggested Timebox

Suggested effort: **7–8 hours**. Focus the time on the scoped workflow, its tests, the design specification, and a clear record of AI use and verification.

The assessment also refers to an **AI-Assisted scorecard** named `Course-Registration-Rubric-Score.md`, rating evidence relevant to this task's scope. That scorecard was not included in the materials received.

## 8. Implementation Context

- No starter project or repository link was included with the assessment PDF received.
- The assessment's stated fallback is therefore applicable: use a minimal service or CLI prototype with an in-memory store.
- The assessment does not mandate a particular programming language or technology stack in the provided PDF.

---

**Source:** `Course-Registration-AI-Assisted-Assessment.pdf` supplied for the hiring assessment. This file is a working transcription of the assessment requirements for use during analysis and development; it does not replace the original assessment document.
