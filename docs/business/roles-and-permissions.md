# Roles and permissions

## Confirmed principles

1. Features exist independently of roles.
2. CEO, Manager, and Staff are the default role templates.
3. Organizations can create custom roles, adjust permissions, or disable default roles.
4. Each role has a name, specific permissions, and a scope.
5. Users can grant permissions only within their own authority.
6. At least one person must always retain organization administration rights.

## Access checks

Allow an operation only when all of the following conditions hold.

- The user is a valid member of the current organization.
- The organization has enabled the relevant feature.
- The user has permission to perform the action.
- The data falls within the authorized branch, personal, or task scope.

The backend must enforce these checks even for direct API calls and direct URL access. View permission does not automatically grant edit, approval, deletion, or export rights.

## Initial scopes and permissions for role templates

| Role | Default scope | Initial main permissions |
| --- | --- | --- |
| Owner / CEO | Entire organization | Manage branches, employees, permissions, payroll, statistics, and shared catalogs |
| Manager | Assigned branches | Approve time records and manage appointments, customers, and expenses as authorized |
| Staff | Own records and assigned tasks | Record time, view schedules, update tasks, and view customer details needed to provide services |

These templates provide initial settings. Permissions can change independently of role names. CEO is the initial display name and default organization administrator, but authorization never checks that name. A custom organization role with `administration.manage_access` can replace it.

## Initial permission catalog

| Group | Separately controlled actions |
| --- | --- |
| Appointments / Tasks | View own schedule, view branch schedule, create, edit, cancel, confirm, assign |
| Timekeeping | Record own time, view timesheets, approve, adjust |
| Payroll | View own pay, view others’ pay, calculate payroll, approve, export reports |
| Customers | View, add, edit, export lists |
| Expenses | Submit requests, view, approve, view reports |
| Employees | View profiles, add, edit, assign roles |
| Catalogs | View and manage customer sources, payment methods, and payroll codes |
| Statistics | View reports within scope, export data |
| Administration | Manage roles, members, branches, and feature settings |

CEO starts with every V1 permission. Manager has branch appointment/task management, timekeeping approval, customer editing, expense approval, employee viewing, catalog viewing and notification reading, but no Payroll or Administration permissions. Staff can manage own time and assigned tasks, add and view customers, submit and view own expenses, and read catalogs and branch notifications. Later migrations can add stable permission codes.

## Custom roles

| Example role | Example permissions | Scope |
| --- | --- | --- |
| Receptionist | Create appointments and view customers, with no payroll access | Branch A |
| Accountant | View expenses, calculate payroll, export reports | Entire organization |
| Regional Manager | Manage appointments, approve time records | Branches A and B |

For example, Linh is a Manager at branch A1 and Staff at A2. Permissions at A1 do not automatically apply at A2. A member has at most one organization role and one role in each branch. The applicable organization and selected-branch roles add their permissions together; explicit denies and role precedence are not supported.

## Disabling roles

- Prevent new assignments of disabled roles.
- Reassign existing members to another role before disabling their current role.
- Never disable or change a role if doing so would remove the organization’s last administrator.
- Disabling a role preserves features and business data.

For example, create a Salon Owner role with full administrative rights, move the CEO account to Salon Owner, then disable the default CEO role. A Branch Lead role can replace Manager while retaining time approval and schedule management permissions.

## Disabling features

| Action | Effect |
| --- | --- |
| Disable the Manager role | Retire that set of permissions while keeping the features available |
| Remove time approval from a role | Members can no longer approve time records through that role |
| Disable Payroll Management for the organization | All roles lose access to the feature. Existing data is retained |

The interface should separate **Roles & Permissions** from **Feature Settings**. Permissions take effect only when the feature is enabled. Disabling a business feature blocks its reads and writes while preserving data. How disabling a feature affects automated tasks remains open.
