# Booking email samples

[Provider evidence](booking-providers.md) · [Missing samples](../../planning/pending-business-questions.md)

The following observations come from two forwarded PDF printouts. They are examples for parser design. Original message headers, MIME layouts and sender authentication remain unverified. Keep original mail, customer names, usernames and booking references out of the repository.

| Field | Nailie confirmation | Hot Pepper Beauty booking via SALON BOARD |
| --- | --- | --- |
| Observed original sender domain | salon.nailie.jp | salonboard.com |
| Reference | 予約番号 | 予約番号 |
| Appointment start | 来店日時, 10:30 | 来店日時, 13:00 |
| Duration | 所要時間目安, 150分 | 所要時間目安, 1時間30分 |
| Derived end before buffer | 13:00 | 14:30 |
| Employee | 担当ビューティスト, named | 指名スタッフ, 指名なし means no request |
| Service | Multiple menu lines | Generic menu with details in coupon text |
| Quoted total | ¥7,000 | ¥13,980 |
| Points used | 0 | 400 |
| Expected payment | No separate field observed | ¥13,580 |

## Parsing checks

- Use the appointment start rather than the receipt, forwarding or printing timestamp. Test minutes and mixed hour/minute formats. Apply the branch time zone.
- Prefer an explicit duration, then an approved service duration. If the interval remains uncertain, request review. Never assume 90 minutes for every service.
- Both samples lack customer phone and email. Preserve missing fields and avoid merging by name alone. A staff alias that fails to match differs from an explicit no-preference selection.
- Separate quoted fees, vouchers, points and expected payment from actual payment. The Hot Pepper example reconciles ¥13,980 less ¥400 in points to ¥13,580 for that booking only. It establishes no general accounting rule.
- Validate parsers against redacted original messages for creation, change and cancellation. A PDF printout cannot establish safe production sender rules.
