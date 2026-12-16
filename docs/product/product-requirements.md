# Product scope

## Confirmed requirements

- Let users switch the entire interface between English and Vietnamese across all features and roles.
- Support multiple independent salon businesses with multiple branches.
- Support nail, hair, lash, spa, and other salon types.
- Provide CEO, Manager, and Staff as default role templates that organizations can customize or disable under the permission rules.
- Remove the Dashboard page for all three roles. Retain Statistics.
- Combine appointment booking and tasks into **Appointments / Tasks**.
- Keep features independent of roles. Roles and scopes determine access.
- V1 imports booking emails from multiple platforms, reserves capacity for pending requests and supports advanced reports. Staff manually update external calendars. Automatic provider updates are deferred beyond V1. See the [booking workflow](../business/email-booking-workflow.md).

AWS deployment and a dedicated mobile app are deferred until after V1. See the [V1 plan](../planning/v1-plan.md).

## Initial feature priorities

| Role template | Requested priorities |
| --- | --- |
| CEO | Payroll management, Employees, Statistics |
| Manager | Confirm time records and Appointments / Tasks, manage Customers |
| Staff | Timekeeping, Appointments / Tasks, Customers |

These are initial priorities. The final permission matrix remains open, and roles have no fixed limits based on this table.

## Pages and requirements discussed

| Page or feature | Requirements |
| --- | --- |
| Appointments / Tasks | Manage bookings and tasks together and accept appointments from email |
| Customers | Remove customer groups and add Customer Source to the relevant dialog |
| Expenses | Provide a page for Staff and Managers. Retrieve the exact fields from the earlier image |
| Employees | Include phone numbers alongside the information in the earlier image |
| Payroll codes | Use the codes in the image, omit the first, and give the rest memorable, descriptive names. The image is unavailable, so the codes cannot yet be listed |
| Payment methods | Use the methods in the earlier image. The exact list is unavailable |
| Customer sources | Provide a management page and remove the Product Type field |
| Shared group notifications | SalonOS automatically posts new appointments to one shared group and tags the assigned employee when known. Members can read notifications. User messages, replies, and real-time delivery are outside V1. |
| Payroll management | Initial CEO priority. Formulas and detailed workflows remain open |
| Statistics | V1 includes advanced reports. Specific metrics and breakdowns remain open |

## Future expansion

The salon type determines which services and features are needed. Roles determine what users can do. Avoid creating separate technical roles such as “Nail Manager” and “Hair Manager” solely to distinguish salon types.

Receptionist, Accountant, and Regional Manager are examples of possible future roles. They are optional for the first release.
