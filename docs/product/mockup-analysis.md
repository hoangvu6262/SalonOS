# Nail Studio V1 mockup analysis

Source reviewed on December 16, 2026 — `Nail_Management_V1_2397.html`. This is a static review of the supplied HTML and JavaScript. The file stores eight collections in browser localStorage. The React components and relational tables below are proposals. For the implemented tenant tables, see [organization storage](../business/organizations-and-branches.md#organization-storage).

## Screens and responsibilities

| Screen | Behavior in the mockup | Keep inside the feature |
| --- | --- | --- |
| Attendance | Staff clock in and out. Managers review branch records. | Today’s time card, clock actions, shift validation |
| Appointments / Tasks | Staff and managers schedule, edit, and submit work. Managers review it. | Time conflicts, customer matching, payment summary, calendar view |
| Expenses | Staff submit receipts and revise rejected claims. Managers review them. CEOs see totals across branches. | Receipt preview, submission form, approved and pending totals |
| Customers | Staff see assigned customers, managers see their branch, CEOs can filter by branch. | Contact matching, responsible employees, appointment history |
| Employees | CEOs maintain profiles. Managers see their branch directory. | Employment, branch assignments and pay settings |
| Payroll codes | CEOs configure monthly, overtime, hourly and commission values. | Pay formula fields and validation |
| Payment methods | CEOs configure a name, percentage and notes. | Payment rate rules |
| Customer sources | CEOs configure a name, fixed fee, percentage and notes. | Source fee rules |

These are example accounts. Follow [scoped permissions](../business/roles-and-permissions.md) for production. Filter menus and actions by capability, and check membership, feature availability and resource scope on the server. The demo role switcher, fixed date and reset button belong only to the prototype.

## Reusable frontend components

Reuse the existing MUI theme, SCSS tokens and shared Axios `apiClient`. The current `ServiceStatus` calls the readiness API and belongs to startup. A business status chip needs no network request. Follow the [frontend conventions](../tech/frontend/README.md) for English and Vietnamese resources, React Hook Form, Zod and zodResolver.

| Mockup functions | Proposed React building blocks | Reuse boundary |
| --- | --- | --- |
| render, navigate | AppShell, navigation and header under app/ | All screens share branch context, identity, language switch and pending count |
| toolbar, rowTable, action | ListToolbar, DataTable | All eight lists supply columns, row IDs and permitted actions. Share pagination, loading, empty and error states |
| filters, filterSelect, search | FilterBar, BranchSelect, EmployeeSelect | Compose only relevant controls. Reset employee and selection when branch changes |
| tag, names | StatusChip | Time records, appointments and expenses supply their own allowed states and translated labels |
| selectionBar, review, resolveReview | BulkReviewBar, ReviewDialog | Select eligible pending rows only. Require a reason on rejection. Each feature calls its own review endpoint |
| modalOpen, formModal, details, deleteRecord | FormDialog, DetailList, ConfirmDialog | Share layout and submission feedback. Keep validation and deletion decisions in each feature and backend |
| money, bump | MoneyField, PercentField | Expenses, work, allowances and catalogs share numeric entry. Pass currency, bounds and precision explicitly |
| customerForm, workForm | CustomerContactFields | Reuse name, phone and email fields in both forms. Keep matching in the customer use case |
| catalogPage, catalogForm | CatalogList, FeeFields | Share the list layout and payment/source fields. Keep payroll calculations separate |

Place cross-feature components in client/web/src/components and locale-aware date, currency and percentage formatters in client/web/src/utils. Use MUI controls directly when no additional behavior is shared. Keep receipt upload in Expenses until another feature needs it. FullCalendar can use the same appointment records as the list. The HTML currently shows a table only.

## Proposed relational model

Use SQL First and explicit EF mappings. Each business row belongs to an organization. Branch records also carry a branch ID. Use tenant-scoped foreign keys to prevent cross-organization references. The field lists below omit common identifiers, timestamps and concurrency columns.

### Ten business tables derived from the eight collections

| Collection | Proposed table | Main fields and relationships |
| --- | --- | --- |
| employees | employees | member_id, employee_code, name, email, phone, start_date, active |
| employees.branch | employee_branches | employee_id, branch_id, effective_from, effective_to. Supports employees working across branches |
| salary | payroll_codes | code, description, employment_type, monthly_pay, overtime_rate, hourly_rate, fixed_commission, commission_percent |
| payments | payment_methods | name, fee_percent, note, active. These are payment options, not individual transactions |
| sources | customer_sources | name, fixed_fee, fee_percent, note, active |
| customers | customers | branch_id, customer_code, name, phone, normalized_phone, email, normalized_email |
| customers.owners | customer_employees | customer_id, employee_id, branch_id. Enforce unique assignments. A customer can have several responsible employees |
| work | appointments | branch_id, employee_id, customer_id, starts_at, ends_at, source_id, payment_method_id, paid_amount, app_points, discount, note, status, rejection_reason, source_snapshot, payment_snapshot |
| attendance | attendance_records | branch_id, employee_id, work_date, clock_in_at, clock_out_at, status, rejection_reason |
| expense | expenses | branch_id, employee_id, expense_code, spent_at, description, amount, note, receipt_storage_key, receipt_filename, status, rejection_reason |

For a minimal V1, store payroll_code_id and travel_allowance on employees. If pay changes must be reproducible, use an additional employee_compensation table with employee_id, payroll_code_id, travel_allowance, effective dates and versioned rates. Payroll codes alone do not represent actual payslips.

### Platform tables required by the SalonOS model

| Responsibility | Proposed tables | Relationship |
| --- | --- | --- |
| Tenant boundaries | organizations, branches | One organization owns many branches and shared catalogs |
| Identity | accounts, organization_members | One account can join multiple organizations, with a distinct membership in each |
| Authorization | roles, permissions, role_permissions, role_assignments | Assign roles to memberships with an explicit scope and optional branch. An employee can manage one branch and work as staff in another |
| Feature availability | organization_features | Enable features independently of role assignments |

The baseline has 10 business tables and 9 platform tables. For auditability, add review history before production. One option is a review_events table with reviewer membership, decision, reason, timestamp and exactly one tenant-scoped foreign key to an appointment, attendance record or expense. Preserve prior decisions when a rejected record is resubmitted.

## Data flows and decisions

- **Appointments** move from scheduled to pending on submission, then to approved or rejected. The mockup also allows immediate submission. Saving updates the customer and employee assignment. Run matching, overlap checks and writes in one transaction with database concurrency protection. Decide whether rejected work should free a calendar slot. The prototype excludes it from conflicts.
- **Customer matching** uses normalized phone or case-insensitive email within a branch. Conflicting or ambiguous matches block saving. A new entry with no contact details can create duplicates. Decide whether branches share customer profiles. The product requirements request a customer source in the customer dialog, while this HTML stores it only on work. If acquisition source matters, add a separate acquisition_source_id on customers.
- **Revenue** in the demo equals paid amount plus app points. Discount is recorded separately. Preserve historical source and payment terms when catalogs change. Confirm the accounting treatment of points, discounts and fees before using this value for payroll. Split payments would require appointment_payments.
- **Attendance** moves from working to pending at clock-out. Confirm whether multiple shifts per day are allowed before adding a daily uniqueness constraint. The demo has no correction flow for rejected time records.
- **Expenses** start pending and can be corrected after rejection. Store receipt files in private storage. The UI lists JPG, PNG and WebP up to 5 MB, while the JavaScript also accepts GIF. Align the accepted formats before implementation.
- **Derived values** include pending notifications, totals, appointment counts and latest appointment dates. Query them within the authorized scope. The demo needs no notification table unless read state or delivery history is required.
- **Outside this mockup** are service line items, email ingestion, chat, payroll runs and statistics screens. Design those against their own requirements. Catalog examples and yen amounts are sample data, not global defaults.
