# Booking provider evidence

Reviewed on December 16, 2026 for [SOS-101](../../sprints/sprint-01/SOS-101.md). The salon confirmed email delivery from all four providers. The only samples available for review were forwarded PDFs for new bookings. No live mailbox, API credentials, provider test accounts or write operations were verified.

| Provider | Evidence for new / changed / cancelled email | External integration evidence |
| --- | --- | --- |
| Hot Pepper Beauty | PDF / missing / missing | [SALON BOARD](https://salonboard.com/function/) supports staff scheduling in its own interface |
| Nailie | PDF / missing / missing | [Saloriza partnership](https://prtimes.jp/main/html/rd/p/000000008.000085254.html) documents two-way booking and availability integration |
| MINIMO | Missing / missing / missing | [Salon Tool](https://minimodel.jp/info/salon) lists supported systems. [Kanzashi setup](https://faq-kirei.kanzashi.me/wp-content/themes/kanzashi.manual2/img/kirei_salon_setting.pdf#page=5) describes instant-booking availability and separate editing rules |
| Nailbook | Missing / missing / missing | [Salon Work announcement](https://prtimes.jp/main/html/rd/p/000000031.000012517.html) mentions Google booking integration. Employee-level write access remains unverified |

## SalonOS access across all four providers

| Operation | Requested by SalonOS | Grant verified | Next step |
| --- | --- | --- | --- |
| Read booking emails via Gmail | No | No | Connect authorized Gmail inboxes in Sprint 2 |
| Read provider schedules or staff by API | No | No | Review partner eligibility after V1 |
| Block or reopen an employee’s availability by API | No | No | Continue manual updates in V1 |
| Create, reschedule or cancel a provider booking by API | No | No | Confirm each operation separately after V1 |

No public self-service booking write API was verified for an independent developer. Existing partner integrations do not establish SalonOS access. Revisit direct provider and intermediary options when planning post-V1 work. Record the responsible account holder, test environment, written grant and review date before scheduling any external write test.
