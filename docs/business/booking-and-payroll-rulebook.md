# Booking and payroll rulebook

[Ticket SOS-106](../sprints/sprint-01/SOS-106.md) · [Salon follow-up register](../planning/pending-business-questions.md) · [Scoped authorization](../superpowers/specs/2026-12-16-sos-104-design.md)

## How to use this rulebook

- **Confirmed** means the cited source records a decision for the stated scope.
- **Proposed** means the behavior or example is ready for discussion or use as a candidate test. The cited ticket or design provides the rationale.
- **Open** means a business decision or evidence is still required. The [register](../planning/pending-business-questions.md) names the responsible role and the first affected implementation ticket.

All worked cases use fictional data. Each case identifies the parts already supported by a confirmed rule and the parts that still require approval.

## Scheduling and capacity

**Confirmed.** A named pending appointment reserves the employee's time. An unassigned pending appointment reserves one eligible place at its branch until the manager selects an employee. Check the full service interval, shifts, skills, existing holds and cleanup buffer. The service setting overrides the branch setting, which overrides the organization default. The initial buffer is zero. Assignment replaces the provisional hold, and a failed move preserves the original reservation. [Appointment capacity and conflicts](appointment-conflict-rules.md)

**Proposed.** Calendar visibility follows the appointment confirmation policy. A valid pending appointment still holds capacity if that policy hides it. On a competing request, keep the existing reservation and preserve the incoming reference for manager review. An overdue review triggers a reminder and leaves the hold in place. [Appointment assignment and confirmation](appointment-management.md) · [Conflict handling](appointment-conflict-rules.md#proposed-conflict-handling)

**Confirmed for V1.** One qualified employee performs all services in a visit. Prefer the explicit email duration, otherwise add the configured durations. Apply the longest effective cleanup once. Service must fit within continuous working time. Cleanup may extend into a break or beyond the shift. Q03 requires review without a hold if the duration remains unknown. Q08 defers shared resource limits. [SOS-301 design](../superpowers/specs/2026-12-23-sos-301-design.md)

**Open.** Q02 covers whether overbooking is ever allowed, along with approval authority and limits. [Register](../planning/pending-business-questions.md) · [SOS-301](../sprints/sprint-03/SOS-301.md) · [SOS-302](../sprints/sprint-03/SOS-302.md)

## Attendance and corrections

**Proposed ticket criteria.** Use server time and the branch time zone. Clock-out and corrected time go to review. Repeated clock requests produce no extra shift, and employees submit their own time. When a reviewer rejects time, preserve the original values and show the reason. Q09 covers cross-midnight work dates, multiple shifts in one day, and who may request or approve a correction. Q12 covers correction or reversal of an approved record. [SOS-401](../sprints/sprint-04/SOS-401.md) · [SOS-403](../sprints/sprint-04/SOS-403.md) · [Register](../planning/pending-business-questions.md)

## Customer visibility

**Confirmed.** Check active organization membership, the selected branch where applicable, feature availability and effective permissions on the server. Default action grants in SOS-104 let Staff view and add customers within their assigned branch scope and grant Managers edit access there. Grants determine available actions. A customer operation still needs a rule for which record or history the current member may access. [Scoped authorization](../superpowers/specs/2026-12-16-sos-104-design.md) · [Roles and permissions](roles-and-permissions.md)

**Proposed and open.** SOS-204 requires authorized search, review for conflicting phone and email matches, and no automatic merge by name alone. Q10 asks the salon to confirm when a profile or history may be shared across branches, what former and new responsible employees can see after reassignment, and how conflicting cross-branch contact matches are handled. [SOS-204](../sprints/sprint-02/SOS-204.md) · [Organizations and branches](organizations-and-branches.md) · [Register](../planning/pending-business-questions.md)

## Review transitions

**Proposed ticket criteria.** Each review applies to its own record and authorization scope.

| Review | Expected workflow |
| --- | --- |
| Appointment confirmation | Resolve any employee selection and capacity conflict before confirmation. Maintain the appointment decision separately from payment and approval of completed work. [Appointment assignment and confirmation](appointment-management.md) |
| Completed work | Submit for review, then approve or reject with a reason. Correct and resubmit with the previous reviewer, decision and timestamp preserved. Refuse unauthorized or stale decisions without changing the stored state. [SOS-305](../sprints/sprint-03/SOS-305.md) |
| Attendance | Review a completed or corrected shift. Retain the original values and reason when a reviewer rejects it. [SOS-401](../sprints/sprint-04/SOS-401.md) |
| Expense | Review a submitted claim and keep receipts within authorized access. Correct and resubmit a rejected claim with its earlier decision intact. A rejected amount stays out of approved totals. A second reviewer cannot approve the same revision twice. [SOS-402](../sprints/sprint-04/SOS-402.md) · [SOS-403](../sprints/sprint-04/SOS-403.md) |

**Open.** Q11 covers reopening approved work. Q12 covers authority and audit evidence for corrections or reversals of approved attendance or expenses. [Register](../planning/pending-business-questions.md)

## Notifications

**Proposed delivery design.** Apply organization defaults, authorized branch overrides and individual delivery preferences. The shared group is read-only, with history limited by scope. Delivery uses the configured sender independently of the receiving mailbox. Resolve an authorized recipient before sending email, avoid unnecessary customer data, and recheck access when the recipient opens a link. Record delivery work with the booking change so retries avoid duplicates. A delivery failure leaves the booking and any capacity hold intact. [Notification settings](notification-settings.md) · [SOS-404](../sprints/sprint-04/SOS-404.md)

**Open.** Q13 covers default events and channels, recipients for each event including reassignment, authorized visibility of history and allowed customer fields. Q14 covers overdue reminders and escalation intervals. [Register](../planning/pending-business-questions.md) · [SOS-406](../sprints/sprint-04/SOS-406.md)

## Payroll

**Proposed ticket criteria.** Payroll codes identify employment type and applicable monthly, hourly, overtime and commission terms. Preserve historical terms for existing assignments when rates change. Employee assignments carry effective dates and applicable pay codes and travel allowances. A calculation needs a named period, effective rates, approved source records and a breakdown of the resulting amounts. Confirm which pending or rejected inputs are excluded and report missing rates explicitly. [SOS-201](../sprints/sprint-02/SOS-201.md) · [SOS-202](../sprints/sprint-02/SOS-202.md) · [SOS-501](../sprints/sprint-05/SOS-501.md)

**Open.** Q06 covers the actual pay codes and terms, full-time and part-time formulas, qualifying time, overtime, commission basis, allowances, period boundaries, currency and rounding. SOS-201 needs approved code and effective-rate requirements. SOS-501 needs redacted worked examples with signed-off totals. [Register](../planning/pending-business-questions.md)

## Worked examples

### 1. Overlapping booking

A fictional branch has one employee eligible for the requested service. That employee already has a named hold from **10:00 to 11:30** local branch time. A new request comes in for **11:15 to 12:00**. The two intervals overlap for 15 minutes.

- **Proposed outcome.** Keep the original hold. Put the incoming request in conflict review with its external reference and conflicting interval. If a move would cause this same conflict, preserve the booking's original slot. [Proposed conflict handling](appointment-conflict-rules.md#proposed-conflict-handling) · [SOS-302](../sprints/sprint-03/SOS-302.md)
- **Confirmed boundary.** With a zero cleanup buffer, a request beginning at **11:30** may use the employee if all other availability checks pass. With a 15-minute buffer, the first eligible start is **11:45**. [Confirmed capacity rules](appointment-conflict-rules.md#confirmed-rules)
- **Open exception.** Q02 records whether an authorized person can override capacity and under what conditions. [Register](../planning/pending-business-questions.md)

### 2. Rejected expense claim

An employee submits a fictional **1,200-unit** claim with insufficient explanation. A reviewer rejects it and records the reason. The employee adds supporting evidence, corrects the amount to **1,000 units** and resubmits.

**Proposed outcome.** Keep the original amount, reviewer, reason and decision in history. The corrected submission is pending. The approved totals receive **0 units** while the corrected claim is pending. Only a later authorized approval of that revision adds **1,000 units**. If two reviewers respond at the same time, only one may approve that revision. The salon has yet to confirm this worked case. [SOS-402](../sprints/sprint-04/SOS-402.md) · [SOS-403](../sprints/sprint-04/SOS-403.md)

### 3. Full-time pay for one illustrative month

**Proposed illustration, pending salon approval under Q06.** Use fictional units with no real currency. This example assumes a fixed monthly base, payment for approved overtime, a fixed allowance and no rounding adjustment. The two pending overtime hours remain outside the calculation under these illustrative assumptions.

| Input | Illustrative calculation | Units |
| --- | --- | ---: |
| Monthly base | Fixed at 240,000 | 240,000 |
| Approved overtime | 4 hours × 1,500 | 6,000 |
| Allowance | Fixed at 4,000 | 4,000 |
| Pending overtime | 2 hours excluded | 0 |
| **Illustrative total** | **240,000 + 6,000 + 4,000** | **250,000** |

Ask the payroll lead to confirm the monthly basis, overtime eligibility, allowance treatment, pending input, currency and rounding. [Register](../planning/pending-business-questions.md) · [SOS-501](../sprints/sprint-05/SOS-501.md)

### 4. Part-time pay with a mid-period rate change

**Proposed illustration, pending salon approval under Q06.** Use a fictional April pay period in local branch time. The example puts April 16 in the new rate segment. Only approved hours contribute in this example. There are no commission or allowance components, and no rounding adjustment is applied.

| Input | Illustrative calculation | Units |
| --- | --- | ---: |
| April 1–15 | 10 approved hours × 1,000 | 10,000 |
| April 16–30 | 8 approved hours × 1,200 | 9,600 |
| Rejected attendance | 2 hours excluded | 0 |
| **Illustrative total** | **10,000 + 9,600** | **19,600** |

If the April 16 rate is missing, the example reports the missing effective rate and leaves the period total unresolved until the input is corrected. Ask the payroll lead to confirm the effective-date boundary, treatment of rejected and pending attendance, currency, rounding and missing-rate handling. [Register](../planning/pending-business-questions.md) · [SOS-501](../sprints/sprint-05/SOS-501.md)
