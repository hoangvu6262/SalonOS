# SalonOS · Sơ đồ quan hệ dữ liệu

Bản chụp ngày **30/12/2026** của PostgreSQL 17.7 cục bộ, đối chiếu đủ 15 tệp [migration](../../../database/migrations) đến `202612291000_create_appointments.sql`. Có **47 bảng** trong `public`, **1 bảng** trong `salonos_migrations` và **78 khóa ngoại**. Chỉ mô tả cấu trúc, không chứa dữ liệu nghiệp vụ.

## Cách đọc

- Mỗi quan hệ xuất hiện một lần trong nhóm của bảng chứa khóa ngoại (FK). Bảng được tham chiếu có thể xuất hiện ở nhiều hình.
- Đọc từ bảng cha bên trái trong mã Mermaid sang bảng con bên phải. `||` là đúng một, `|o` hoặc `o|` là không hoặc một, `o{` là không hoặc nhiều.
- Nét liền khi toàn bộ FK nằm trong khóa chính của bảng con. Nét đứt cho các FK còn lại. Số lượng thể hiện giới hạn theo FK, tính bắt buộc của cột và các khóa duy nhất không có điều kiện.
- Đối chiếu cột theo thứ tự trong từng dòng. Một khóa ghép là một quan hệ. Chỉ vẽ FK được PostgreSQL khai báo.

| Nhóm | Bảng chính | Số FK |
|---|---|---:|
| [Tài khoản và tổ chức](#g1) | `login_sessions`, `account_credentials`, `accounts`, `organization_members`, `organizations`, `branches`, `branch_members` | 7 |
| [Tính năng và phân quyền](#g2) | `permissions`, `features`, `organization_features`, `roles`, `role_permissions` | 6 |
| [Gán vai trò và kiểm toán](#g3) | `role_assignments`, `permission_audit_events` | 7 |
| [Nhân viên và chi nhánh](#g4) | `organization_employee_counters`, `employees`, `employee_invitations`, `employee_branch_assignments` | 6 |
| [Lương và thanh toán](#g5) | `payment_methods`, `payroll_codes`, `payroll_code_revisions`, `employee_compensation_assignments` | 5 |
| [Khách hàng](#g6) | `customer_sources`, `customers`, `customer_employees` | 5 |
| [Dịch vụ và cấu hình lịch hẹn](#g7) | `organization_booking_settings`, `services`, `branch_booking_settings`, `branch_services`, `employee_services` | 7 |
| [Lịch làm việc và ngoại lệ](#g8) | `employee_working_hours`, `employee_schedule_exceptions`, `employee_schedule_exception_periods` | 5 |
| [Lịch hẹn](#g9) | `appointments`, `appointment_history`, `appointment_services` | 10 |
| [Kết nối và đồng bộ Gmail](#g10) | `gmail_connections`, `gmail_credentials`, `gmail_sync_runs`, `gmail_messages`, `gmail_booking_sources` | 7 |
| [Ánh xạ đặt lịch từ Gmail](#g11) | `gmail_staff_aliases`, `gmail_branch_mappings`, `gmail_service_mappings`, `gmail_service_mapping_items` | 8 |
| [Thông báo](#g12) | `notifications`, `notification_recipients` | 5 |
| [Lịch sử migration](#g13) | `salonos_migrations.schema_history` | 0 |

<a id="g1"></a>

## 1. Tài khoản và tổ chức

Tài khoản có thể tham gia nhiều tổ chức. branch_members liên kết thành viên của tổ chức với từng chi nhánh.

```mermaid
erDiagram
    direction LR
    account_credentials ||..o{ login_sessions : "FK1 credential_id"
    accounts ||..o| account_credentials : "FK2 account_id"
    accounts ||..o{ organization_members : "FK3 account_id"
    organizations ||--o{ organization_members : "FK4 organization_id"
    organizations ||--o{ branches : "FK5 organization_id"
    organization_members ||--o{ branch_members : "FK6 member_id"
    branches ||--o{ branch_members : "FK7 branch_id"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `login_sessions` | `token_hash` |
| `account_credentials` | `id` |
| `accounts` | `id` |
| `organization_members` | `organization_id, id` |
| `organizations` | `id` |
| `branches` | `organization_id, id` |
| `branch_members` | `organization_id, branch_id, member_id` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `login_sessions` (`credential_id`) | `account_credentials` (`id`) |
| 2 | `account_credentials` (`account_id`) | `accounts` (`id`) |
| 3 | `organization_members` (`account_id`) | `accounts` (`id`) |
| 4 | `organization_members` (`organization_id`) | `organizations` (`id`) |
| 5 | `branches` (`organization_id`) | `organizations` (`id`) |
| 6 | `branch_members` (`organization_id, member_id`) | `organization_members` (`organization_id, id`) |
| 7 | `branch_members` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |

</details>

<a id="g2"></a>

## 2. Tính năng và phân quyền

organization_features bật hoặc tắt tính năng theo tổ chức. role_permissions gắn quyền với vai trò.

```mermaid
erDiagram
    direction LR
    features ||..o{ permissions : "FK1 feature_code"
    features ||--o{ organization_features : "FK2 feature_code"
    organizations ||--o{ organization_features : "FK3 organization_id"
    organizations ||--o{ roles : "FK4 organization_id"
    roles ||--o{ role_permissions : "FK5 role_id"
    permissions ||--o{ role_permissions : "FK6 permission_code"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `permissions` | `code` |
| `features` | `code` |
| `organization_features` | `organization_id, feature_code` |
| `roles` | `organization_id, id` |
| `role_permissions` | `organization_id, role_id, permission_code` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `permissions` (`feature_code`) | `features` (`code`) |
| 2 | `organization_features` (`feature_code`) | `features` (`code`) |
| 3 | `organization_features` (`organization_id`) | `organizations` (`id`) |
| 4 | `roles` (`organization_id`) | `organizations` (`id`) |
| 5 | `role_permissions` (`organization_id, role_id`) | `roles` (`organization_id, id`) |
| 6 | `role_permissions` (`permission_code`) | `permissions` (`code`) |

</details>

<a id="g3"></a>

## 3. Gán vai trò và kiểm toán

Vai trò có thể gắn với một chi nhánh. Nhật ký phân quyền tham chiếu cả tài khoản và tư cách thành viên của người thao tác.

```mermaid
erDiagram
    direction LR
    roles ||..o{ role_assignments : "FK1 role_id"
    branch_members |o..o{ role_assignments : "FK2 member_id"
    branches |o..o{ role_assignments : "FK3 branch_id"
    organization_members ||..o{ role_assignments : "FK4 member_id"
    organization_members ||..o{ permission_audit_events : "FK5 actor_account_id"
    organizations ||..o{ permission_audit_events : "FK6 organization_id"
    accounts ||..o{ permission_audit_events : "FK7 actor_account_id"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `role_assignments` | `organization_id, id` |
| `permission_audit_events` | `id` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `role_assignments` (`organization_id, role_id`) | `roles` (`organization_id, id`) |
| 2 | `role_assignments` (`organization_id, branch_id, member_id`) | `branch_members` (`organization_id, branch_id, member_id`) |
| 3 | `role_assignments` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |
| 4 | `role_assignments` (`organization_id, member_id`) | `organization_members` (`organization_id, id`) |
| 5 | `permission_audit_events` (`organization_id, actor_member_id, actor_account_id`) | `organization_members` (`organization_id, id, account_id`) |
| 6 | `permission_audit_events` (`organization_id`) | `organizations` (`id`) |
| 7 | `permission_audit_events` (`actor_account_id`) | `accounts` (`id`) |

</details>

<a id="g4"></a>

## 4. Nhân viên và chi nhánh

employees lưu hồ sơ nhân viên. employee_branch_assignments lưu thời gian nhân viên làm việc tại từng chi nhánh.

```mermaid
erDiagram
    direction LR
    organizations ||--o| organization_employee_counters : "FK1 organization_id"
    organization_members ||..o| employees : "FK2 member_id"
    accounts ||..o{ employee_invitations : "FK3 account_id"
    employees ||..o{ employee_invitations : "FK4 employee_id"
    employees ||..o{ employee_branch_assignments : "FK5 employee_id"
    branches ||..o{ employee_branch_assignments : "FK6 branch_id"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `organization_employee_counters` | `organization_id` |
| `employees` | `organization_id, id` |
| `employee_invitations` | `organization_id, id` |
| `employee_branch_assignments` | `organization_id, id` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `organization_employee_counters` (`organization_id`) | `organizations` (`id`) |
| 2 | `employees` (`organization_id, member_id`) | `organization_members` (`organization_id, id`) |
| 3 | `employee_invitations` (`account_id`) | `accounts` (`id`) |
| 4 | `employee_invitations` (`organization_id, employee_id`) | `employees` (`organization_id, id`) |
| 5 | `employee_branch_assignments` (`organization_id, employee_id`) | `employees` (`organization_id, id`) |
| 6 | `employee_branch_assignments` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |

</details>

<a id="g5"></a>

## 5. Lương và thanh toán

Mỗi lần gán lương tham chiếu một phiên bản mức trả. payment_methods là danh mục riêng của tổ chức.

```mermaid
erDiagram
    direction LR
    organizations ||--o{ payment_methods : "FK1 organization_id"
    organizations ||--o{ payroll_codes : "FK2 organization_id"
    payroll_codes ||..o{ payroll_code_revisions : "FK3 employment_type"
    payroll_code_revisions ||..o{ employee_compensation_assignments : "FK4 payroll_rate_revision_id"
    employees ||..o{ employee_compensation_assignments : "FK5 employee_id"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `payment_methods` | `organization_id, id` |
| `payroll_codes` | `organization_id, id` |
| `payroll_code_revisions` | `organization_id, payroll_code_id, id` |
| `employee_compensation_assignments` | `organization_id, id` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `payment_methods` (`organization_id`) | `organizations` (`id`) |
| 2 | `payroll_codes` (`organization_id`) | `organizations` (`id`) |
| 3 | `payroll_code_revisions` (`organization_id, payroll_code_id, employment_type`) | `payroll_codes` (`organization_id, id, employment_type`) |
| 4 | `employee_compensation_assignments` (`organization_id, payroll_code_id, payroll_rate_revision_id`) | `payroll_code_revisions` (`organization_id, payroll_code_id, id`) |
| 5 | `employee_compensation_assignments` (`organization_id, employee_id`) | `employees` (`organization_id, id`) |

</details>

<a id="g6"></a>

## 6. Khách hàng

Khách hàng thuộc chi nhánh. customer_employees liên kết khách hàng và nhân viên. Nguồn khách có thể để trống.

```mermaid
erDiagram
    direction LR
    organizations ||--o{ customer_sources : "FK1 organization_id"
    customer_sources |o..o{ customers : "FK2 acquisition_source_id"
    branches ||--o{ customers : "FK3 branch_id"
    customers ||--o{ customer_employees : "FK4 customer_id"
    employees ||--o{ customer_employees : "FK5 employee_id"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `customer_sources` | `organization_id, id` |
| `customers` | `organization_id, branch_id, id` |
| `customer_employees` | `organization_id, branch_id, customer_id, employee_id` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `customer_sources` (`organization_id`) | `organizations` (`id`) |
| 2 | `customers` (`organization_id, acquisition_source_id`) | `customer_sources` (`organization_id, id`) |
| 3 | `customers` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |
| 4 | `customer_employees` (`organization_id, branch_id, customer_id`) | `customers` (`organization_id, branch_id, id`) |
| 5 | `customer_employees` (`organization_id, employee_id`) | `employees` (`organization_id, id`) |

</details>

<a id="g7"></a>

## 7. Dịch vụ và cấu hình lịch hẹn

branch_services xác định dịch vụ tại chi nhánh. employee_services liên kết nhân viên với đúng dịch vụ tại chi nhánh đó.

```mermaid
erDiagram
    direction LR
    organizations ||--o| organization_booking_settings : "FK1 organization_id"
    organizations ||--o{ services : "FK2 organization_id"
    branches ||--o| branch_booking_settings : "FK3 branch_id"
    branches ||--o{ branch_services : "FK4 branch_id"
    services ||--o{ branch_services : "FK5 service_id"
    branch_services ||--o{ employee_services : "FK6 service_id"
    employees ||--o{ employee_services : "FK7 employee_id"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `organization_booking_settings` | `organization_id` |
| `services` | `organization_id, id` |
| `branch_booking_settings` | `organization_id, branch_id` |
| `branch_services` | `organization_id, branch_id, service_id` |
| `employee_services` | `organization_id, branch_id, service_id, employee_id` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `organization_booking_settings` (`organization_id`) | `organizations` (`id`) |
| 2 | `services` (`organization_id`) | `organizations` (`id`) |
| 3 | `branch_booking_settings` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |
| 4 | `branch_services` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |
| 5 | `branch_services` (`organization_id, service_id`) | `services` (`organization_id, id`) |
| 6 | `employee_services` (`organization_id, branch_id, service_id`) | `branch_services` (`organization_id, branch_id, service_id`) |
| 7 | `employee_services` (`organization_id, employee_id`) | `employees` (`organization_id, id`) |

</details>

<a id="g8"></a>

## 8. Lịch làm việc và ngoại lệ

Lịch tuần lưu ca theo thứ. Ngoại lệ áp dụng cho ngày cụ thể, có thể nghỉ cả ngày hoặc có các khoảng giờ thay thế.

```mermaid
erDiagram
    direction LR
    branches ||--o{ employee_working_hours : "FK1 branch_id"
    employees ||--o{ employee_working_hours : "FK2 employee_id"
    branches ||--o{ employee_schedule_exceptions : "FK3 branch_id"
    employees ||--o{ employee_schedule_exceptions : "FK4 employee_id"
    employee_schedule_exceptions ||--o{ employee_schedule_exception_periods : "FK5 day"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `employee_working_hours` | `organization_id, branch_id, employee_id, weekday, start_minute` |
| `employee_schedule_exceptions` | `organization_id, branch_id, employee_id, day` |
| `employee_schedule_exception_periods` | `organization_id, branch_id, employee_id, day, start_minute` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `employee_working_hours` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |
| 2 | `employee_working_hours` (`organization_id, employee_id`) | `employees` (`organization_id, id`) |
| 3 | `employee_schedule_exceptions` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |
| 4 | `employee_schedule_exceptions` (`organization_id, employee_id`) | `employees` (`organization_id, id`) |
| 5 | `employee_schedule_exception_periods` (`organization_id, branch_id, employee_id, day`) | `employee_schedule_exceptions` (`organization_id, branch_id, employee_id, day`) |

</details>

<a id="g9"></a>

## 9. Lịch hẹn

Một lịch hẹn có thể chưa phân công nhân viên. Lịch sử có hai khóa ngoại riêng cho nhân viên trước và sau thay đổi.

```mermaid
erDiagram
    direction LR
    branches ||--o{ appointments : "FK1 branch_id"
    customers ||..o{ appointments : "FK2 customer_id"
    organization_members ||..o{ appointments : "FK3 created_by_member_id"
    employees |o..o{ appointments : "FK4 employee_id"
    organization_members ||..o{ appointment_history : "FK5 actor_member_id"
    employees |o..o{ appointment_history : "FK6 new_employee_id"
    employees |o..o{ appointment_history : "FK7 previous_employee_id"
    appointments ||..o{ appointment_history : "FK8 appointment_id"
    appointments ||--o{ appointment_services : "FK9 appointment_id"
    branch_services ||--o{ appointment_services : "FK10 service_id"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `appointments` | `organization_id, branch_id, id` |
| `appointment_history` | `organization_id, branch_id, id` |
| `appointment_services` | `organization_id, branch_id, appointment_id, service_id` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `appointments` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |
| 2 | `appointments` (`organization_id, branch_id, customer_id`) | `customers` (`organization_id, branch_id, id`) |
| 3 | `appointments` (`organization_id, created_by_member_id`) | `organization_members` (`organization_id, id`) |
| 4 | `appointments` (`organization_id, employee_id`) | `employees` (`organization_id, id`) |
| 5 | `appointment_history` (`organization_id, actor_member_id`) | `organization_members` (`organization_id, id`) |
| 6 | `appointment_history` (`organization_id, new_employee_id`) | `employees` (`organization_id, id`) |
| 7 | `appointment_history` (`organization_id, previous_employee_id`) | `employees` (`organization_id, id`) |
| 8 | `appointment_history` (`organization_id, branch_id, appointment_id`) | `appointments` (`organization_id, branch_id, id`) |
| 9 | `appointment_services` (`organization_id, branch_id, appointment_id`) | `appointments` (`organization_id, branch_id, id`) |
| 10 | `appointment_services` (`organization_id, branch_id, service_id`) | `branch_services` (`organization_id, branch_id, service_id`) |

</details>

<a id="g10"></a>

## 10. Kết nối và đồng bộ Gmail

Một kết nối có thể gắn với chi nhánh. Tin nhắn, thông tin xác thực và các lần đồng bộ đều tham chiếu kết nối.

```mermaid
erDiagram
    direction LR
    organizations ||--o{ gmail_connections : "FK1 organization_id"
    branches |o..o{ gmail_connections : "FK2 branch_id"
    gmail_connections ||--o| gmail_credentials : "FK3 connection_id"
    gmail_connections ||--o{ gmail_sync_runs : "FK4 connection_id"
    gmail_connections ||--o{ gmail_messages : "FK5 connection_id"
    gmail_connections ||--o{ gmail_booking_sources : "FK6 connection_id"
    customer_sources ||..o{ gmail_booking_sources : "FK7 customer_source_id"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `gmail_connections` | `organization_id, id` |
| `gmail_credentials` | `organization_id, connection_id` |
| `gmail_sync_runs` | `organization_id, connection_id, id` |
| `gmail_messages` | `organization_id, connection_id, message_id` |
| `gmail_booking_sources` | `organization_id, connection_id, provider` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `gmail_connections` (`organization_id`) | `organizations` (`id`) |
| 2 | `gmail_connections` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |
| 3 | `gmail_credentials` (`organization_id, connection_id`) | `gmail_connections` (`organization_id, id`) |
| 4 | `gmail_sync_runs` (`organization_id, connection_id`) | `gmail_connections` (`organization_id, id`) |
| 5 | `gmail_messages` (`organization_id, connection_id`) | `gmail_connections` (`organization_id, id`) |
| 6 | `gmail_booking_sources` (`organization_id, connection_id`) | `gmail_connections` (`organization_id, id`) |
| 7 | `gmail_booking_sources` (`organization_id, customer_source_id`) | `customer_sources` (`organization_id, id`) |

</details>

<a id="g11"></a>

## 11. Ánh xạ đặt lịch từ Gmail

Nguồn đặt lịch được phân biệt theo tổ chức, kết nối và nhà cung cấp. Mỗi mục ánh xạ tham chiếu dịch vụ của chi nhánh.

```mermaid
erDiagram
    direction LR
    employees ||--o{ gmail_staff_aliases : "FK1 employee_id"
    gmail_booking_sources ||--o{ gmail_staff_aliases : "FK2 provider"
    gmail_booking_sources ||--o{ gmail_branch_mappings : "FK3 provider"
    branches ||..o{ gmail_branch_mappings : "FK4 branch_id"
    gmail_booking_sources ||--o{ gmail_service_mappings : "FK5 provider"
    branches ||--o{ gmail_service_mappings : "FK6 branch_id"
    gmail_service_mappings ||--o{ gmail_service_mapping_items : "FK7 mapping_id"
    branch_services ||--o{ gmail_service_mapping_items : "FK8 service_id"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `gmail_staff_aliases` | `organization_id, connection_id, provider, employee_id, normalized_alias` |
| `gmail_branch_mappings` | `organization_id, connection_id, provider, id` |
| `gmail_service_mappings` | `organization_id, connection_id, provider, branch_id, id` |
| `gmail_service_mapping_items` | `organization_id, connection_id, provider, branch_id, mapping_id, service_id` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `gmail_staff_aliases` (`organization_id, employee_id`) | `employees` (`organization_id, id`) |
| 2 | `gmail_staff_aliases` (`organization_id, connection_id, provider`) | `gmail_booking_sources` (`organization_id, connection_id, provider`) |
| 3 | `gmail_branch_mappings` (`organization_id, connection_id, provider`) | `gmail_booking_sources` (`organization_id, connection_id, provider`) |
| 4 | `gmail_branch_mappings` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |
| 5 | `gmail_service_mappings` (`organization_id, connection_id, provider`) | `gmail_booking_sources` (`organization_id, connection_id, provider`) |
| 6 | `gmail_service_mappings` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |
| 7 | `gmail_service_mapping_items` (`organization_id, connection_id, provider, branch_id, mapping_id`) | `gmail_service_mappings` (`organization_id, connection_id, provider, branch_id, id`) |
| 8 | `gmail_service_mapping_items` (`organization_id, branch_id, service_id`) | `branch_services` (`organization_id, branch_id, service_id`) |

</details>

<a id="g12"></a>

## 12. Thông báo

Thông báo có thể tham chiếu thư Gmail. Người nhận được xác định qua cặp organization_id và account_id của organization_members.

```mermaid
erDiagram
    direction LR
    organizations ||--o{ notifications : "FK1 organization_id"
    branches |o..o{ notifications : "FK2 branch_id"
    gmail_messages |o..o{ notifications : "FK3 message_id"
    notifications ||--o{ notification_recipients : "FK4 notification_id"
    organization_members ||--o{ notification_recipients : "FK5 account_id"
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `notifications` | `organization_id, id` |
| `notification_recipients` | `organization_id, notification_id, account_id` |

| FK | Bảng con và cột khóa ngoại | Bảng cha và cột đích |
|---|---|---|
| 1 | `notifications` (`organization_id`) | `organizations` (`id`) |
| 2 | `notifications` (`organization_id, branch_id`) | `branches` (`organization_id, id`) |
| 3 | `notifications` (`organization_id, connection_id, message_id`) | `gmail_messages` (`organization_id, connection_id, message_id`) |
| 4 | `notification_recipients` (`organization_id, notification_id`) | `notifications` (`organization_id, id`) |
| 5 | `notification_recipients` (`organization_id, account_id`) | `organization_members` (`organization_id, account_id`) |

</details>

<a id="g13"></a>

## 13. Lịch sử migration

salonos_migrations.schema_history ghi nhận từng tệp SQL đã áp dụng. Bảng này không có khóa ngoại.

```mermaid
erDiagram
    direction LR
    schema_history
```

<details>
<summary>Khóa chính và các cột liên kết</summary>

| Bảng | Khóa chính |
|---|---|
| `salonos_migrations.schema_history` | `file_name` |

</details>
