# Organizations and branches

## Proposed model

| Level | Meaning | Example |
| --- | --- | --- |
| SalonOS platform | System serving multiple organizations | Manages registrations, service plans, and account status |
| Organization | Independent business that owns its data | Beauty A, Spa B |
| Branch | Business location within an organization | Nail A1 and Hair A2 belong to Beauty A |
| Member | User with permissions in an organization and a specific scope | Linh is a Manager at A1 and Staff at A2 |

An organization can operate multiple branches and salon types. One account can belong to multiple organizations. Recalculate permissions for the selected organization and branch.

## Data boundaries

- The CEO of organization A must have no access to organization B’s data through that role.
- Permissions from the previous context must never carry over when switching organizations or branches.
- Keep platform administration separate from organization administration. Platform administrators have no default access to every organization’s payroll, customer records, or chats.
- The backend must check permissions against the actual records. Hiding menu items or trusting an organization ID from the browser is insufficient.

## Shared and branch-specific data

| Data | Intended scope | Notes |
| --- | --- | --- |
| Customer sources | Configured by the organization and used by branches | Lower-level data must follow parent settings |
| Payment methods | Configured by the organization and used by branches | Only authorized users can edit the catalog |
| Payroll codes | Organization-level configuration proposed | Whether branches can add codes remains open |
| Appointments / Tasks | Branch and employees involved | CEOs can view multiple branches when authorized |
| Timekeeping and expenses | Branch and individuals involved | Grant separate scopes for viewing, editing, and approving |
| Shared notifications | One read-only group within the organization | Branch visibility and access to history remain open |
| Customers | Potentially shared across the organization | Cross-branch access to profiles and histories remains open |
| Gmail connections | Linked to an organization and branch routing rules | Identify the correct branch before creating an appointment |

For example, Beauty A adds Nailie as a customer source and Bank Transfer as a payment method. Managers and Staff at Nail A1 select those values when handling tasks. Spa B’s catalogs do not apply automatically.

## Proposed data model

- Define separate entities for organizations, branches, accounts, members, roles, permissions, and scoped role assignments.
- Include an organization ID on business records and a branch ID on branch-level records.
- Associate role assignments with a member and a scope. Avoid storing a single global role on an account.
- Keep organization feature settings separate from role permissions.

## Organization storage

SOS-102 uses PostgreSQL. See the [schema](../../database/migrations/202612160900_create_organizations_and_branches.sql) and [first administrator workflow](../../server/README.md#provision-an-organization).

| Table | Identity and scope |
| --- | --- |
| organizations | A stable UUID identifies each independent business |
| accounts | A global UUID identifies an account. The normalized email is unique |
| organization_members | A membership belongs to one organization and account. Each account has at most one membership per organization |
| branches | The organization and branch IDs form the primary key. Names are unique within an organization. Each branch stores its local time zone |
| branch_members | Both the branch and member references include the same organization ID. PostgreSQL rejects mixed-organization links |

Include the organization ID in every branch or membership lookup and future foreign key. These constraints protect references. Reads still require an authorized scope. Authentication and role assignments belong to SOS-103 and SOS-104.
