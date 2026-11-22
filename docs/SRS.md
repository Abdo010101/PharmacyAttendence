# Software Requirements Specification (SRS)
# Pharmacy Staff Attendance App — MVP

| Field | Value |
|---|---|
| Document ID | SRS-PATT-001 |
| Version | 1.0 (Draft for client sign-off) |
| Date | 2026-11-22 |
| Prepared by | Web Study |
| Standard | Structured after ISO/IEC/IEEE 29148:2018; quality attributes per ISO/IEC 25010 |
| Intended readers | Client (pharmacy owner), Web Study PM/QA, and the AI coding agent (OpenCode) that will implement the system |
| Product working name | **Pharmacy Attendance** (final brand name TBD by client) |

---

## 0. Document Control

### 0.1 Change Log

| Version | Date | Author | Change |
|---|---|---|---|
| 1.0 | 2026-11-22 | Web Study | First full draft of the MVP scope |

### 0.2 Sign-Off

The requirements in this document are binding only after both parties sign. Any change after sign-off goes through Section 20 (Change Control).

| Role | Name | Signature | Date |
|---|---|---|---|
| Client / Pharmacy owner | | | |
| Web Study — Project manager | | | |
| Web Study — Tech lead | | | |

### 0.3 How to read this document (for the AI implementer)

1. Read Sections 1–4 for context and vocabulary. Do not implement anything that is not in Sections 5–14.
2. Every requirement has a unique ID (`FR-ATT-003`, `NFR-PERF-002`, …), a priority, and acceptance criteria. Implement **Must** first, then **Should**. Do **not** implement **Could** or **Won't** items unless the human asks.
3. Every value marked **[CONFIG]** is a setting stored in the database with the default shown. Never hard-code it.
4. Every item marked **[OPEN]** is an unconfirmed client decision (listed in Section 19). Implement the stated default and keep it configurable.
5. The words **shall** = mandatory, **should** = recommended, **may** = optional.
6. Arabic text in this document is the exact UI copy. Use it verbatim in the `ar` localisation file. The English is the `en` file.
7. If something is ambiguous, stop and ask. Do not invent business rules.

---

## 1. Introduction

### 1.1 Purpose

This document specifies the requirements for an MVP mobile app that lets the owner of one or more pharmacies track their employees' **check-in, check-out and working hours**. Attendance is verified by the **phone's location** against each pharmacy's location (a geofence). When an employee leaves the pharmacy's area during a shift, the app warns the employee, notifies the owner and **pauses the employee's working-hours timer**. Employees can submit **permission requests** (for example, a temporary exit), and the owner approves or rejects them from the app.

### 1.2 Scope

**In scope (MVP):**
- One mobile app (Android + iOS) with role-based experiences: **Owner**, **Branch Manager**, and **Employee**.
- Multiple pharmacies (branches) per owner, each with a location and a geofence radius.
- Employee check-in and check-out, allowed only inside the branch geofence.
- A live working-hours timer, automatic pause when the employee is outside the geofence, and automatic resume on return.
- Permission requests: temporary exit, late arrival, early leave and day off, with an approve/reject workflow.
- A live "who's in" board per branch.
- Push notifications for geofence exits, requests and decisions.
- A monthly attendance report per employee and per branch, with CSV export.
- A backend API, a database and push delivery.

**Out of scope (MVP):** see Section 2.7.

### 1.3 Business Goals

| ID | Goal | Success measure |
|---|---|---|
| BG-1 | Replace manual or verbal attendance tracking with verified records | 100% of shifts recorded in the app within 1 month of rollout |
| BG-2 | Know when staff leave the pharmacy during a shift | The owner is notified of an unpermitted exit within 5 minutes (NFR-PERF-003) |
| BG-3 | Make permission requests traceable | Every exit permission has a request record with its decision and timestamps |
| BG-4 | One owner manages many branches from one phone | The owner sees all branches' live status on one screen |
| BG-5 | Accurate monthly hours per employee | The monthly report matches the event log with zero calculation discrepancy (TC-CALC-*) |

### 1.4 Definitions

| Term | Definition |
|---|---|
| Organization (Org) | The owner's business account. It contains branches, employees and settings. All data is tenant-isolated by `organization_id`. |
| Branch | One pharmacy location, with coordinates and a geofence radius. |
| Geofence | A circle around the branch: center (lat, lng) plus a radius in meters. |
| Owner | The user who created the Org. Has full permissions across all branches. |
| Branch Manager | An employee who is also allowed to approve requests and view the live board and reports for assigned branches. A manager may also record their own attendance. |
| Employee | Staff member who checks in and out and submits requests. |
| Session | One attendance record from check-in to check-out for one employee at one branch. |
| Active time / Worked time | Time inside a session while the employee is inside the geofence (plus permitted time, if the org setting makes it paid). |
| Outside time | Time inside a session while the employee is outside the geofence. |
| Permitted outside time | Outside time covered by an approved EXIT request. |
| Unpermitted outside time | Outside time not covered by any approved request. This is a **violation**. |
| Exit grace period | How long an employee must stay continuously outside before an exit is confirmed. It protects against GPS jitter. |
| Event | An immutable fact sent by the device or created by the server (for example `CHECK_IN` or `GEOFENCE_EXIT`). |
| Request | An employee's permission request (EXIT, LATE_ARRIVAL, EARLY_LEAVE, DAY_OFF). |
| Device binding | An employee account works on exactly one registered phone at a time. |
| MoSCoW | Priority scale: Must / Should / Could / Won't (this release). |

### 1.5 References

| Ref | Document |
|---|---|
| R1 | ISO/IEC/IEEE 29148:2018 — Requirements engineering |
| R2 | ISO/IEC 25010:2023 — Product quality model |
| R3 | Egyptian Personal Data Protection Law No. 151 of 2020, and its executive regulations |
| R4 | Google Play policy — "Location permissions" and "Background location" (prominent disclosure + declaration form) |
| R5 | Apple App Store Review Guidelines 5.1.1 (Data collection) and 5.1.5 (Location services) |
| R6 | Android developer docs — Geofencing API, foreground service type `location`, background location access |
| R7 | Apple developer docs — Core Location region monitoring |
| R8 | Web Study — SRS Quality Evaluation Framework V2 |

---

## 2. Overall Description

### 2.1 Product Perspective

This is a new, standalone product made of:

```
┌───────────────────────────┐        HTTPS/JSON         ┌─────────────────────────┐
│ Mobile app (Flutter)      │ ───────────────────────►  │ Backend API (NestJS)    │
│  • Employee experience    │ ◄───────────────────────  │  • Auth / RBAC          │
│  • Manager experience     │                           │  • Attendance engine    │
│  • Owner experience       │                           │  • Requests workflow    │
│  • Native geofence layer  │                           │  • Reports              │
│  • Offline event queue    │                           │  • Scheduled jobs       │
└────────────┬──────────────┘                           └──────┬─────────┬────────┘
             │ push                                            │         │
             ▼                                                 ▼         ▼
     Firebase Cloud Messaging ◄──────────────────────── PostgreSQL   Job scheduler
     (Android + APNs for iOS)                                         (BullMQ/Redis)
```

The data model is multi-tenant from day one (every row carries `organization_id`). The product can later be sold as SaaS and merged with the pharmacy finance system (separate project), but neither of those is in this scope.

### 2.2 Product Decision: One App with Roles

**Decision:** Ship **one** app. The role returned by login decides which navigation the user sees.

| Reason | Detail |
|---|---|
| One codebase | Less development and QA time, and one release pipeline |
| One store review for background location | The background-location review (Play declaration and video, Apple justification) is long. Doing it once is a major schedule saver. |
| Managers are also employees | A branch manager records their own attendance **and** approves other people's requests. One app covers both. |
| Permissions follow the role | Background location is requested **only** from users with an attendance role (Employee, Manager). The Owner is never asked for it. |

**When to split later (not MVP):** if owner features grow (finance, payroll, analytics), move the owner experience to a separate app or web dashboard and keep the employee app light.

### 2.3 User Classes

| User class | Count per org (expected) | Technical skill | Main tasks | Records own attendance |
|---|---|---|---|---|
| Owner | 1 (exactly one in MVP) | Low–medium | Set up branches and employees, monitor live status, approve requests, read reports | No |
| Branch Manager | 0–1 per branch | Low–medium | Own attendance; approve requests and view live board and reports for assigned branches | Yes |
| Employee | 2–15 per branch | Low (pharmacists, assistants, delivery staff) | Check in and out, view the timer, submit requests, view their own history | Yes |

### 2.4 Operating Environment

| Item | Requirement |
|---|---|
| Android | Android 8.0 (API 26) or newer. Target the latest stable API level that Google Play requires at submission time. |
| iOS | iOS 15.0 or newer |
| Devices | Phones only (tablet layout not required) |
| Network | 3G/4G/Wi-Fi. Must tolerate offline periods (Section 6.6). |
| Location | GPS/Fused location required. Device must allow "Precise" location. |
| Language | Arabic (default, RTL) and English (LTR) |
| Timezone | Each Org has a timezone **[CONFIG]**, default `Africa/Cairo`, DST-aware. All timestamps are stored in UTC. |
| Backend hosting | Any Linux host or container platform. PostgreSQL 15+ and Redis 7+. |

### 2.5 Design and Implementation Constraints

| ID | Constraint |
|---|---|
| CON-1 | Mobile: **Flutter (stable channel, Dart 3)**. State management: Riverpod. Routing: go_router. HTTP: dio. Local DB: drift (SQLite). |
| CON-2 | Geofencing and background location shall use **native platform code behind a Dart interface** (`LocationTracker`): Kotlin on Android (FusedLocationProviderClient + GeofencingClient + a foreground service), Swift on iOS (CLLocationManager region monitoring + significant-change). Do not use a paid SDK without written approval. (`flutter_background_geolocation` needs a paid Android licence and is a possible alternative only if the client approves the cost.) |
| CON-3 | Backend: **Node.js LTS + NestJS + PostgreSQL + Prisma ORM**, BullMQ (Redis) for scheduled jobs, OpenAPI (Swagger) docs generated from code |
| CON-4 | Push: Firebase Cloud Messaging for Android and iOS (via APNs) |
| CON-5 | Maps (branch location picker): `google_maps_flutter` with a restricted API key. The address search may use the Google Places API **[OPEN: OI-9]**. |
| CON-6 | The server is the **single source of truth** for worked hours. The device sends events and never sends calculated totals. |
| CON-7 | No continuous location history is stored. Coordinates are stored only on attendance events (Section 13.4). |
| CON-8 | All user-facing strings go through localisation files (ARB). No hard-coded UI text. |

### 2.6 Assumptions and Dependencies

| ID | Assumption / Dependency | Impact if false |
|---|---|---|
| AS-1 | Every employee has their own smartphone that meets Section 2.4 | Need a kiosk or shared-device mode (not in MVP) |
| AS-2 | Employees agree to location tracking **during shifts only** (consent screen) | Cannot use the product legally for that employee |
| AS-3 | The branch's real-world GPS position can be captured to within about 30 m | Larger radius needed, so exits are detected less precisely |
| AS-4 | Google Play and Apple approve background location for this use case | Release blocked. Mitigation: prepare the disclosure, video and justification (Section 14). |
| AS-5 | One Org has exactly one Owner in the MVP | Co-owners/partners are a later release |
| AS-6 | Shifts do not exceed 16 hours | Auto-close rule BR-11 would cut longer shifts |

### 2.7 Out of Scope (Won't in MVP)

Payroll and salary calculation · overtime pay rules · selfie/face verification · Wi-Fi BSSID verification · NFC/QR check-in · kiosk mode · web admin dashboard · multiple owners/partners · subscription billing · integration with the pharmacy finance system · chat · task management · leave balances/accruals · public holidays calendar · continuous route tracking. (Some are listed as future phases in Section 18.6.)

---

## 3. Business Rules

Business rules are referenced by functional requirements. Values marked [CONFIG] are stored in `organization_settings` (Org-level) or `branches` (branch-level), and the Owner can edit them in Settings.

| ID | Rule | Default |
|---|---|---|
| BR-1 | An employee may check in only when the phone's current location is **inside** the assigned branch geofence, with a fix accuracy ≤ `max_fix_accuracy_m` | `max_fix_accuracy_m` = **75 m** [CONFIG, Org] |
| BR-2 | Geofence radius per branch | **100 m** [CONFIG, Branch]; allowed range 50–500 m |
| BR-3 | A location counts as **outside** when `distance(fix, center) > radius + hysteresis_m` and fix accuracy ≤ `max_fix_accuracy_m`. It counts as **inside** when `distance ≤ radius`. Fixes with worse accuracy are ignored for state changes. | `hysteresis_m` = **20 m** [CONFIG, Org] |
| BR-4 | An exit is **confirmed** only when the employee stays outside continuously for `exit_grace_minutes`. If they return within that time, nothing is paused (the blip is logged only). | **3 min** [CONFIG, Org] |
| BR-5 | When an exit is confirmed, the timer pause is **backdated** to the first outside fix (`exit_detected_at`). Outside time starts there. | — |
| BR-6 | When the employee re-enters the geofence, the timer **resumes automatically** from the first inside fix | Auto-resume **ON** [OPEN: OI-2] |
| BR-7 | Outside time that overlaps an **APPROVED EXIT request** window is *permitted*. All other outside time is *unpermitted* and creates a **violation**. | — |
| BR-8 | Whether permitted outside time counts as paid/worked time | **No** (`permitted_exit_counts_as_worked` = false) [CONFIG, Org] [OPEN: OI-3] |
| BR-9 | Notify the Owner and the branch Manager on every confirmed **unpermitted** exit | ON [CONFIG, Org] |
| BR-10 | If the employee stays outside **without** an approved permission for `auto_checkout_after_outside_minutes`, the system auto-checks them out. The check-out time equals the exit start time. | **90 min** [CONFIG, Org] |
| BR-11 | Any session still open `max_session_hours` after check-in is auto-closed at the last known inside time and flagged `AUTO_CLOSED_MAX` | **16 h** [CONFIG, Org] |
| BR-12 | A session belongs to the **local date of its check-in** (Org timezone), even if it crosses midnight | — |
| BR-13 | An employee can have at most **one open session** at a time, across all branches | — |
| BR-14 | An employee can be assigned to 1..N branches. They can check in only at an assigned branch. | — |
| BR-15 | One account is bound to one device. Logging in on a new device requires the Owner (or the branch Manager) to **reset the device binding**. | — |
| BR-16 | An EXIT request window must be on a single day, start ≥ now − 15 min, and last at most `max_exit_permission_minutes` | **240 min** [CONFIG, Org] |
| BR-17 | Requests can be created retroactively for up to `retro_request_hours` after the event (for example, forgot to ask before leaving) | **24 h** [CONFIG, Org] |
| BR-18 | A PENDING request not decided before its window **ends** becomes EXPIRED automatically. Outside time stays unpermitted. | — |
| BR-19 | Approvers: the Owner (any branch); a Manager (only for employees of branches assigned to that Manager, and never for their own requests) | — |
| BR-20 | Late arrival is calculated only if the employee has a schedule for that weekday: `late_minutes = max(0, check_in − shift_start − late_tolerance_minutes)`. An approved LATE_ARRIVAL request for that day sets the late flag to "excused". | `late_tolerance_minutes` = **10** [CONFIG, Org] |
| BR-21 | Early leave is calculated only with a schedule: `early_minutes = max(0, shift_end − check_out)`. An approved EARLY_LEAVE request sets the flag to "excused". | — |
| BR-22 | Location is collected **only while a session is open** (plus the single fix at check-in). Tracking stops immediately at check-out. | — |
| BR-23 | Deleting data is soft-delete only for sessions, events, requests and audit logs. Employees are *deactivated*, never hard-deleted. | — |
| BR-24 | The Owner may manually correct a session (check-in/out time). A reason is mandatory, and the change is written to the audit log with before/after values. Corrections never delete events. | — |
| BR-25 | Device time is not trusted for online events. The server receipt time is used when the event arrives within 2 minutes; otherwise see Section 6.6 for offline time reconstruction. | — |

---

## 4. Domain Model and State Machines

### 4.1 Entities (summary — full schema in Section 11)

`Organization` 1—N `Branch` · `Organization` 1—N `User` · `User(Employee)` N—N `Branch` (via `EmployeeBranch`) · `User` 1—1 active `Device` · `User` 1—N `AttendanceSession` · `AttendanceSession` 1—N `AttendanceEvent` · `AttendanceSession` 1—N `AttendanceInterval` (derived) · `User` 1—N `Request` · `User` 0..1 `WeeklySchedule` (7 day rows) · `AuditLog` · `Notification`.

### 4.2 Session State Machine (server-authoritative)

```
                    CHECK_IN (inside, valid fix)
   [NO_SESSION] ───────────────────────────────► [ACTIVE_INSIDE]
                                                   │        ▲
                        first outside fix (BR-3)   │        │ inside fix within grace
                                                   ▼        │ (blip, nothing paused)
                                              [EXIT_PENDING]
                                                   │
                      outside ≥ grace (BR-4)       │
                                                   ▼
                                              [OUTSIDE] ──── approved EXIT covers now ──► (sub-flag: permitted)
                                                   │
               inside fix (BR-6) ◄─────────────────┤
               → back to ACTIVE_INSIDE             │ outside unpermitted ≥ auto_checkout (BR-10)
                                                   ▼
   CHECK_OUT (manual, from ACTIVE_INSIDE)      [CLOSED]  (close_reason = AUTO_OUTSIDE)
   CHECK_OUT (manual, from OUTSIDE — allowed,    ▲
     check_out_at = exit start, flagged)         │  max_session_hours (BR-11) → AUTO_CLOSED_MAX
   ──────────────────────────────────────────────┘
```

States: `ACTIVE_INSIDE`, `EXIT_PENDING`, `OUTSIDE`, `CLOSED`. Additionally, any open session can carry a `tracking_status` flag: `OK | PERMISSION_REVOKED | NO_SIGNAL | MOCK_DETECTED` (Section 6.7).

### 4.3 Request State Machine

```
 [PENDING] ──approve──► [APPROVED] ──employee cancels before start──► [CANCELLED]
     │  ──reject───► [REJECTED]
     │  ──employee cancels──► [CANCELLED]
     └──window ended, no decision──► [EXPIRED]
```

Once a request is decided (APPROVED or REJECTED), the approver can change the decision only by **revoking** it (APPROVED → CANCELLED, logged), and only before the window starts. After the window starts, the decision is final.

---

## 5. Functional Requirements

Format: **ID — Priority — Requirement**, followed by acceptance criteria (AC). Every AC must be covered by at least one automated test.

### 5.1 Authentication and Accounts (AUTH)

**FR-AUTH-001 — Must — Owner registration.** The app shall let a new Owner register with: full name, mobile number (Egyptian format, E.164 stored), password, organization name and timezone (default Africa/Cairo). Registration creates the Org, default settings (Section 3) and the Owner user.
- AC1: Mobile number is unique across the system. A duplicate shows `رقم الموبايل ده متسجل قبل كده`.
- AC2: Password must be ≥ 8 characters and contain at least one letter and one digit.
- AC3: After registration the Owner is logged in and lands on the "Add your first branch" screen.

**FR-AUTH-002 — Must — Login.** Users log in with mobile number + password.
- AC1: Wrong credentials show `رقم الموبايل أو كلمة السر غلط` without revealing which one is wrong.
- AC2: After 5 failed attempts in 15 minutes, the account is locked for 15 minutes (NFR-SEC-006).
- AC3: The response includes the user's role(s), and the app routes to the matching home (Owner home or Employee home).

**FR-AUTH-003 — Must — Employee invitation and activation.** When the Owner adds an employee (FR-EMP-001), the system generates a 6-character alphanumeric **invite code**, valid for 7 days. The employee installs the app, chooses "عندي كود دعوة", enters their mobile number and the code, and sets a password.
- AC1: The code is single-use and becomes invalid after activation or expiry.
- AC2: The Owner can share the code via the native share sheet (WhatsApp/SMS) with the prefilled text: `أهلاً {name}، حمّل تطبيق الحضور وادخل بكود الدعوة: {code}`.
- AC3: Activation binds the current device (FR-AUTH-005).
- AC4: The Owner can regenerate a code, which invalidates the previous one.

**FR-AUTH-004 — Must — Token session.** The backend shall issue a JWT access token (15 min) and a rotating refresh token (30 days).
- AC1: A refresh token is single-use. Reusing a rotated refresh token revokes all tokens of that user (token-theft detection).
- AC2: Logout revokes the refresh token on the server.

**FR-AUTH-005 — Must — Device binding (attendance roles only).** Employees and Managers are bound to one device: a server-issued `device_id` plus a platform identifier, stored in secure storage.
- AC1: Login from an unbound device returns error `DEVICE_NOT_BOUND`, and the app shows `الحساب ده مربوط بموبايل تاني. اطلب من المدير يفك الربط.`
- AC2: The Owner (any employee) and a Manager (employees of their branches) can reset the binding. The action is audited.
- AC3: The Owner account is **not** device-bound.

**FR-AUTH-006 — Must — Password reset.** Employees' passwords are reset by the Owner or Manager, who generates a new invite code (FR-AUTH-003 AC4). The Owner resets their own password with an SMS OTP **[OPEN: OI-8 — SMS provider]**. Until OI-8 is decided, Owner reset is handled by support (manual).

**FR-AUTH-007 — Should — Biometric quick unlock.** After the first login, the user may enable fingerprint/Face ID to open the app (local unlock of the stored refresh token).

### 5.2 Organization and Branches (BR — module "BRN")

**FR-BRN-001 — Must — Create branch.** The Owner creates a branch with: name (required, ≤ 60 chars), address text (optional), location (required) and geofence radius (default 100 m, slider 50–500 m, step 10).
- AC1: The location is picked on a map with a draggable pin. A "استخدم موقعي الحالي" button centers the map on the device's location.
- AC2: The geofence circle is drawn on the map and updates live as the radius changes.
- AC3: The map shows the current fix accuracy. If it is > 30 m, the app shows the hint `الدقة ضعيفة دلوقتي. قف قريب من باب الصيدلية أو حرّك الدبوس بإيدك.`

**FR-BRN-002 — Must — Edit / deactivate branch.** The Owner can edit every field and can deactivate a branch. A deactivated branch cannot receive new check-ins, while open sessions continue until closed. History is kept.
- AC1: A change to location or radius takes effect for **new** location evaluations within 1 minute of the device syncing (devices receive a `config_changed` silent push and re-register geofences).
- AC2: All edits are written to the audit log with before/after values.

**FR-BRN-003 — Must — Branch list.** The Owner sees all branches, each with: name, number of assigned employees, and number currently inside.

**FR-BRN-004 — Must — Org settings.** The Owner edits all [CONFIG] values from Section 3 in a Settings screen. Every field shows a one-line explanation in plain Arabic.

### 5.3 Employees (EMP)

**FR-EMP-001 — Must — Add employee.** The Owner (or a Manager, limited to their branches) adds an employee with: full name (required), mobile (required, unique within the Org), job title (free text, optional), role (`EMPLOYEE` or `MANAGER`), assigned branches (≥ 1) and, for managers, managed branches (subset of assigned).
- AC1: Saving shows the invite code and a Share button (FR-AUTH-003).
- AC2: A Manager cannot create another Manager.

**FR-EMP-002 — Must — Edit / deactivate employee.** The Owner can edit every field and can deactivate an employee. Deactivating force-closes any open session (close reason `DEACTIVATED`), revokes the employee's tokens and unbinds the device.

**FR-EMP-003 — Must — Employee list.** The list can be filtered by branch, status (active/inactive) and current state (inside/outside/absent), and searched by name.

**FR-EMP-004 — Should — Weekly schedule.** For each employee, the Owner may set a weekly schedule: for each weekday, either "day off" or a shift start and end time, plus the branch. One shift per day in MVP. A shift may end after midnight (end < start means the next day).
- AC1: Without a schedule, late and early calculations (BR-20, BR-21) are skipped and the report shows "—".

### 5.4 Attendance (ATT)

**FR-ATT-001 — Must — Pre-check-in readiness check.** Before showing the check-in button, the app verifies:
(a) location permission = "Always"/"Allow all the time" (iOS/Android);
(b) precise location is enabled;
(c) location services are on;
(d) notifications are allowed;
(e) Android only: the app is exempt from battery optimisation (or the user dismissed the guide);
(f) the privacy consent (FR-PRIV-001) has been accepted.
- AC1: Each failed item shows a card with a plain-Arabic explanation and a button that opens the exact system setting (Section 8.3 lists the copy).
- AC2: Items (a)–(c) and (f) block check-in. Items (d) and (e) show a warning but allow check-in.

**FR-ATT-002 — Must — Check-in.** The employee taps `تسجيل حضور`. The app gets a fresh high-accuracy fix (timeout 20 s), picks the nearest assigned active branch, and sends `POST /attendance/check-in`.
- AC1: The server validates BR-1, BR-13, BR-14 and the mock-location flag (FR-ATT-011), and creates a session in `ACTIVE_INSIDE`.
- AC2: If the employee is outside every assigned branch, show `إنت برة حدود الصيدلية ({distance} متر من {branch}). لازم تكون جوه علشان تسجل حضور.`
- AC3: If accuracy > `max_fix_accuracy_m` after the timeout, show `مش قادرين نحدد مكانك بدقة. اطلع قريب من الباب أو شغّل الواي فاي وجرب تاني.` with a Retry button.
- AC4: If the employee is inside two assigned branches' geofences, the nearest center wins, and the employee can switch branch before confirming.
- AC5: On success, start tracking (FR-ATT-004), show the timer, and send the manager/owner notification N-01 (configurable, default OFF).
- AC6: Check-in is idempotent. A retried request with the same `client_event_id` returns the same session.

**FR-ATT-003 — Must — Live timer.** The employee home shows:
- worked time today, as `HH:MM:SS`, counting up only while the state is `ACTIVE_INSIDE` (or `EXIT_PENDING`, since that may still be undone);
- the current state chip: `جوه الصيدلية` (green) / `برة الحدود — التايمر واقف` (red) / `برة بإذن` (amber);
- the branch name and the check-in time.
- AC1: The timer value comes from the server's interval data plus local elapsed time since the last confirmed state. After any server sync it shall re-align with the server (no drift > 2 s).
- AC2: On Android, while a session is open, a persistent foreground-service notification shows `الشيفت شغال · {HH:MM}` and the state.

**FR-ATT-004 — Must — Geofence monitoring during a session.**
- Android: start a foreground service of type `location` for the entire open session. Request fused location updates every **60 s** [CONFIG `android_fix_interval_s`] at balanced accuracy, switching to high accuracy when within 2 × radius of the boundary. Also register an OS geofence (enter/exit) as a backup trigger.
- iOS: register a `CLCircularRegion` for the session branch (minimum radius 100 m, even if the branch radius is lower, while evaluation still uses the real radius), start significant-location-change monitoring, and when a region event arrives, request a one-shot precise fix to confirm.
- Both: each fix is evaluated locally with BR-3. A state change produces an event (`GEOFENCE_EXIT_DETECTED`, `GEOFENCE_ENTER`) sent immediately (or queued offline, Section 6.6).
- AC1: Tracking starts within 5 s of a successful check-in and stops within 5 s of check-out (BR-22).
- AC2: Tracking survives app swipe-away (Android foreground service; iOS region monitoring relaunch) and device reboot (Android: BOOT_COMPLETED restores an open session; iOS: region monitoring persists).

**FR-ATT-005 — Must — Exit detection and grace.** When the device detects the first outside fix:
1. It sends `GEOFENCE_EXIT_DETECTED` with the fix.
2. It shows a local notification **N-10** to the employee: `إنت خرجت برة حدود {branch}. لو مرجعتش خلال {grace} دقايق التايمر هيقف.` with actions `اطلب إذن خروج` and `أنا جوه`.
3. The server sets the state to `EXIT_PENDING` and schedules a job at `exit_detected_at + grace`.
4. When the job fires and there is no newer inside event, the server sets `OUTSIDE`, creates an outside interval starting at `exit_detected_at` (BR-5), and closes the active interval at the same time.
- AC1: If a `GEOFENCE_ENTER` arrives before the grace ends, the state returns to `ACTIVE_INSIDE` with **no** pause. A `BLIP` event is logged.
- AC2: On a confirmed exit, the employee gets N-11 `التايمر وقف لأنك برة الصيدلية من {time}.`
- AC3: On a confirmed **unpermitted** exit, the Owner and branch Manager get N-20 `{employee} خرج برة {branch} من {time} من غير إذن.` (BR-9).
- AC4: On a confirmed exit covered by an approved EXIT request, no owner notification is sent, and the state chip shows `برة بإذن`.
- AC5: The "أنا جوه" action triggers an immediate precise fix. If it is inside, a `GEOFENCE_ENTER` is sent. If not, show `لسه الموبايل شايفك برة الحدود.`

**FR-ATT-006 — Must — Re-entry.** On the first inside fix after `OUTSIDE`, the device sends `GEOFENCE_ENTER`. The server closes the outside interval and opens an active interval at the fix time (BR-6).
- AC1: The employee gets N-12 `رجعت جوه {branch}. التايمر اشتغل تاني.`
- AC2: If the outside interval was unpermitted and lasted ≥ 1 min, it is recorded as a violation (FR-REP-003).

**FR-ATT-007 — Must — Check-out.** The employee taps `تسجيل انصراف`. The app asks for confirmation (`متأكد إنك عايز تسجل انصراف؟ التايمر هيقف.`), gets a fix (best effort, 10 s timeout) and sends `POST /attendance/check-out`.
- AC1: From `ACTIVE_INSIDE`, check-out time = now, and the session is CLOSED (`close_reason = MANUAL`).
- AC2: From `OUTSIDE`, check-out is allowed: `check_out_at = exit start time`, flagged `CHECKOUT_FROM_OUTSIDE`. The outside time after the exit is **not** counted.
- AC3: Tracking stops (FR-ATT-004 AC1), and the foreground notification is removed.
- AC4: The employee sees a day summary: worked time, outside time (permitted/unpermitted) and the number of exits.

**FR-ATT-008 — Must — Auto check-out.** The server runs a job every minute that applies BR-10 and BR-11.
- AC1: The employee gets N-13 `اتسجل انصرافك أوتوماتيك لأنك فضلت برة الصيدلية من غير إذن من {time}.`
- AC2: The Owner and Manager get N-21.

**FR-ATT-009 — Must — Own attendance history.** The employee sees a month view: a calendar with a colour per day (present / absent / day off / has violation) and, per day, check-in, check-out, worked time, outside time and requests.

**FR-ATT-010 — Should — Forgot to check in/out.** If a schedule exists and the employee is inside the geofence 15 min after shift start without a session, send N-14 `انت في الصيدلية ولسه ما سجلتش حضور.` If the employee leaves the geofence after shift end without checking out, BR-10 applies as normal.
- Note: on iOS this detection requires region monitoring outside sessions, which conflicts with BR-22. It is therefore **Android only and only within ±60 min of a scheduled shift**, and it must be described in the consent text **[OPEN: OI-6]**.

**FR-ATT-011 — Must — Mock location detection.** Every fix carries `is_mock`: Android `Location.isMock()` (API 31+) or `isFromMockProvider()` (older); iOS 15+ `CLLocation.sourceInformation.isSimulatedBySoftware`.
- AC1: Check-in with a mock fix is rejected with `فيه برنامج بيغيّر موقع الموبايل. اقفله وجرب تاني.`
- AC2: During a session, a mock fix sets `tracking_status = MOCK_DETECTED`, is ignored for state changes, and sends N-22 to the Owner `فيه برنامج تغيير موقع على موبايل {employee}.`

**FR-ATT-012 — Must — Tracking health.** The device sends a `HEARTBEAT` event every 15 min during a session (Android, from the foreground service). iOS sends heartbeats when woken up (region or significant-change events) and on every app open. The device also reports permission downgrades (`PERMISSION_CHANGED`) when it detects them.
- AC1: Android with no events for 30 min during an open session sets `tracking_status = NO_SIGNAL`, shown on the live board as `التتبع متوقف` with the last-seen time. The Owner gets N-23 once per session.
- AC2: A permission downgrade sets `PERMISSION_REVOKED`, and the employee immediately gets a local notification with a deep link to settings.
- AC3: NO_SIGNAL does **not** pause the timer by itself. It is a warning flag. The report shows the "no-signal" duration separately.

**FR-ATT-013 — Should — Manual correction by the Owner.** The Owner can edit a session's check-in/out time or close an open session, with a mandatory reason (BR-24). The intervals are recalculated.

### 5.5 Requests and Permissions (REQ)

**FR-REQ-001 — Must — Create request.** The employee creates a request of one of these types:

| Type | Arabic label | Fields | Validation |
|---|---|---|---|
| EXIT | إذن خروج | branch (prefilled), start time, end time, reason (required, ≤ 300 chars) | BR-16, BR-17 |
| LATE_ARRIVAL | إذن تأخير | date, expected arrival time, reason | date ≥ today − 1 |
| EARLY_LEAVE | إذن انصراف بدري | date, leave time, reason | date ≥ today − 1 |
| DAY_OFF | إجازة | from date, to date (≤ 14 days), reason | from ≥ today − 1 |

- AC1: Quick durations for EXIT: `15 د` / `30 د` / `ساعة` / `ساعتين`, starting now.
- AC2: An EXIT request created from the N-10 notification action is prefilled with `start = exit_detected_at` and `end = start + 30 min`.
- AC3: Overlapping EXIT requests from the same employee are rejected with `عندك طلب في نفس الوقت ده.`
- AC4: On submit, approvers get N-30 `{employee} طالب {type} من {start} لـ {end}: {reason}` with actions `موافقة` / `رفض`.

**FR-REQ-002 — Must — Approve / reject.** The approver (BR-19) sees pending requests sorted by start time, approves with an optional note, or rejects with a **required** note.
- AC1: Approving or rejecting from the notification action works without opening the app (a reject action opens a quick-reply text field; if the platform does not support that, it opens the app on the request).
- AC2: The employee gets N-31 `اتوافق على {type}` or N-32 `اترفض {type}: {note}`.
- AC3: Approving an EXIT whose window covers an existing outside interval reclassifies that overlapping part as permitted (retroactively) and removes the corresponding violation.
- AC4: Concurrency: if two approvers act at once, the first decision wins, and the second gets `الطلب ده اتاخد فيه قرار قبل كده.`

**FR-REQ-003 — Must — Cancel.** The employee can cancel a PENDING request, or an APPROVED one before its start.

**FR-REQ-004 — Must — Expire.** A job marks PENDING requests EXPIRED when their window has ended (BR-18) and notifies the employee (N-33).

**FR-REQ-005 — Must — Request lists.** The employee sees "طلباتي" with status chips. The approver sees an "الطلبات" inbox with tabs: معلّق / متوافق / مرفوض / الكل, plus a filter by branch.

**FR-REQ-006 — Should — Active permission indicator.** While an approved EXIT window is active, the employee home shows `إذن خروج لحد {end}` with a countdown. At `end − 5 min`, the employee gets N-15 `إذن الخروج بيخلص بعد 5 دقايق.` If the employee is still outside after `end`, the remaining outside time becomes unpermitted (BR-7), and N-20 fires when that part is confirmed.

### 5.6 Live Board (LIVE)

**FR-LIVE-001 — Must — Who's in now.** The Owner (all branches) and Managers (their branches) see a live board grouped by branch. Each employee row shows a status chip and a time:

| Status | Arabic | Colour | Time shown |
|---|---|---|---|
| Not checked in | لسه ما حضرش | grey | scheduled start (if any) |
| Inside | موجود | green | worked today |
| Outside, unpermitted | برة من غير إذن | red | outside since |
| Outside, permitted | برة بإذن | amber | permission ends at |
| Exit pending | خارج دلوقتي | orange | since |
| Checked out | انصرف | blue | check-out time |
| Tracking problem | التتبع متوقف | dark red | last seen |
| Day off approved | إجازة | purple | — |

- AC1: The board refreshes on push events and polls every 30 s while it is in the foreground.
- AC2: Tapping a row opens that employee's day timeline (FR-REP-002).
- AC3: A header shows counters per branch, for example `3 موجودين · 1 برة · 2 لسه`.

### 5.7 Notifications (NOT)

**FR-NOT-001 — Must.** The system sends the notifications listed in Section 9 through FCM. The device registers its push token on login and on token refresh.

**FR-NOT-002 — Must — In-app notification center.** A list of the last 90 days' notifications, with read/unread state and deep links.

**FR-NOT-003 — Should — Owner notification preferences.** Per type: on/off and quiet hours (default 00:00–07:00, during which only N-20/N-21/N-22 are delivered).

### 5.8 Reports (REP)

**FR-REP-001 — Must — Monthly summary.** The Owner/Manager selects a month and a branch (or all branches) and sees one row per employee with: days present, total worked hours, average per day, total outside time (permitted / unpermitted), number of violations, late days (excused/unexcused), early-leave days and day-off days.

**FR-REP-002 — Must — Day timeline.** For an employee and a date, a horizontal timeline shows active (green), outside permitted (amber), outside unpermitted (red), no-signal (hatched) and the request markers, plus the raw event list.

**FR-REP-003 — Must — Violations list.** All unpermitted outside intervals ≥ 1 min, auto check-outs and mock detections, filterable by month, branch and employee.

**FR-REP-004 — Should — CSV export.** Export the monthly summary and the session list as UTF-8 CSV with BOM (so Excel opens Arabic correctly), shared via the native share sheet. Columns are defined in Section 10.4.

**FR-REP-005 — Must — Employee self-report.** The employee sees their own monthly totals (same columns as FR-REP-001, own row only).

### 5.9 Privacy and Consent (PRIV)

**FR-PRIV-001 — Must — Consent screen.** Before the first location permission request, Employees/Managers see a full-screen disclosure (the Google "prominent disclosure" requirement) with the text in Section 13.2 and the buttons `موافق` / `مش موافق`.
- AC1: The consent is stored with version, timestamp and device.
- AC2: "Not agree" logs the user out and shows `مش هينفع تستخدم الحضور من غير الموافقة. كلّم مديرك.`
- AC3: If the consent text version changes, the screen is shown again.

**FR-PRIV-002 — Must — Data visibility for the employee.** The employee can see what is collected ("بياناتي") — their sessions, events with times, and coordinates stored on events — in plain language.

**FR-PRIV-003 — Should — Data retention job.** Coordinates on events are nulled after `location_retention_days` [CONFIG, default 90], while the event types and times are kept for reports.

### 5.10 Audit Log (AUD)

**FR-AUD-001 — Must.** The system logs: branch create/edit/deactivate; employee create/edit/deactivate; device reset; invite regenerate; settings changes; session corrections; request decisions and revocations. Each entry records actor, timestamp, entity, entity id, action, `before` JSON, `after` JSON, reason and IP.

**FR-AUD-002 — Should.** The Owner can view the audit log, filtered by entity type and date. Entries are read-only and cannot be deleted through the API.

### 5.11 App Settings and General (GEN)

**FR-GEN-001 — Must.** Language switch (العربية / English), applied instantly with RTL/LTR layout.
**FR-GEN-002 — Must.** Profile screen: name, mobile, role, assigned branches (read-only for employees), app version, logout.
**FR-GEN-003 — Must.** Force-update check: on launch, compare the app version with the server's `min_supported_version`. If the app is older, block the app with an update screen linking to the store.
**FR-GEN-004 — Must.** No-internet banner `مفيش إنترنت — بنسجل وهنبعت أول ما النت يرجع` whenever offline. Attendance actions still work offline (Section 6.6), except check-in (FR-ATT-014).
**FR-ATT-014 — Must — Offline check-in.** Check-in requires the server, so its time is server-trusted. Offline check-in is **not** allowed in the MVP. Show `لازم إنترنت علشان تسجل حضور.` **[OPEN: OI-7]**.

---

## 6. Attendance Engine — Exact Algorithms

This section is normative. The backend shall implement it as a pure, unit-tested module (`attendance-engine`) with no I/O.

### 6.1 Distance

Use the haversine formula with Earth radius 6,371,008.8 m. Return meters as a float.

### 6.2 Fix classification (device and server use the same function)

```
classify(fix, branch, settings):
  if fix.is_mock:                       return IGNORED_MOCK
  if fix.accuracy_m > settings.max_fix_accuracy_m: return IGNORED_LOW_ACCURACY
  d = haversine(fix, branch.center)
  if d <= branch.radius_m:              return INSIDE
  if d >  branch.radius_m + settings.hysteresis_m: return OUTSIDE
  return BUFFER   // between radius and radius+hysteresis: keep previous state
```

### 6.3 Event types

| Type | Source | Payload |
|---|---|---|
| CHECK_IN | device→server | fix, branch_id |
| CHECK_OUT | device→server | fix (optional) |
| GEOFENCE_EXIT_DETECTED | device | fix |
| GEOFENCE_ENTER | device | fix |
| HEARTBEAT | device | fix (optional), battery %, permission_state |
| PERMISSION_CHANGED | device | old, new |
| MOCK_DETECTED | device | fix |
| EXIT_CONFIRMED | server job | — |
| BLIP | server | exit_detected_at, enter_at |
| AUTO_CHECKOUT_OUTSIDE | server job | — |
| AUTO_CLOSED_MAX | server job | — |
| MANUAL_CORRECTION | server (owner) | before, after, reason |
| REQUEST_APPLIED | server | request_id (when an approval reclassifies intervals) |

Every device event carries `client_event_id` (UUIDv4), `session_id` (null for CHECK_IN), `device_time` (ISO-8601 UTC), `elapsed_realtime_ms` (monotonic clock since boot), `boot_id`, `queued` (bool), `app_version`, `os`, `os_version`.

### 6.4 Interval derivation

Intervals are derived from the ordered event list of a session and fully re-computable at any time (`recompute(session_id)`):

```
intervals = []
state = ACTIVE_INSIDE; cursor = check_in_at
for e in events ordered by effective_time:
  switch e.type:
    GEOFENCE_EXIT_DETECTED (when state == ACTIVE_INSIDE):
        pending_exit_at = e.effective_time; state = EXIT_PENDING
    GEOFENCE_ENTER (when state == EXIT_PENDING):
        log BLIP; state = ACTIVE_INSIDE; pending_exit_at = null      // no pause
    EXIT_CONFIRMED (when state == EXIT_PENDING):
        intervals.push(ACTIVE, cursor → pending_exit_at)
        cursor = pending_exit_at; state = OUTSIDE
    GEOFENCE_ENTER (when state == OUTSIDE):
        intervals.push(OUTSIDE, cursor → e.effective_time)
        cursor = e.effective_time; state = ACTIVE_INSIDE
    CHECK_OUT / AUTO_* :
        end = (state == OUTSIDE or EXIT_PENDING confirmed) ? cursor : e.effective_time
        if state == ACTIVE_INSIDE: intervals.push(ACTIVE, cursor → end)
        // when OUTSIDE: the outside tail after the exit is dropped (FR-ATT-7 AC2)
        close
```

Then **split every OUTSIDE interval** against the employee's APPROVED EXIT request windows:
- the overlap becomes `OUTSIDE_PERMITTED`;
- the remainder becomes `OUTSIDE_UNPERMITTED`.

NO_SIGNAL periods are stored as a separate overlay (`flags`) and do not change the interval type.

### 6.5 Totals

```
worked_seconds   = Σ ACTIVE + (settings.permitted_exit_counts_as_worked ? Σ OUTSIDE_PERMITTED : 0)
outside_permitted_seconds   = Σ OUTSIDE_PERMITTED
outside_unpermitted_seconds = Σ OUTSIDE_UNPERMITTED
violations = count(OUTSIDE_UNPERMITTED intervals with duration ≥ 60 s)
           + count(AUTO_CHECKOUT_OUTSIDE) + count(MOCK_DETECTED events)
```

Totals are stored on the session (`worked_seconds`, …) and recomputed after any event, approval or correction. Monthly reports aggregate the session totals by `local_date` (BR-12).

### 6.6 Offline handling and time reconstruction

- The device stores every event in a local `pending_events` table (drift) **before** trying to send it. It sends in order, in batches of up to 50 (`POST /attendance/events`), retries with exponential backoff (5 s → 5 min max), and keeps events for up to 72 h.
- Server effective time:
  - if `received_at − device_time` is between −2 min and +2 min and `queued = false` → `effective_time = received_at`;
  - otherwise, reconstruct from the last trusted anchor: the device keeps `(server_time_at_sync, elapsed_realtime_at_sync, boot_id)` from the last successful API call. For a queued event with the same `boot_id`: `effective_time = server_time_at_sync + (event.elapsed_realtime_ms − elapsed_realtime_at_sync)`;
  - if the `boot_id` differs (the phone rebooted while offline), use `device_time` and flag the event `TIME_UNVERIFIED`. The report shows a ⚠ marker on that day.
- Events are idempotent by `client_event_id` (unique index).
- An event that arrives late (out of order) triggers `recompute(session_id)`.
- While offline, the device evaluates the grace period locally: it shows the timer paused after the grace even without a server confirmation. The server's version wins after sync.

### 6.7 Tracking status

`tracking_status` is set per Section 5.4 (FR-ATT-011, FR-ATT-012) and cleared when a valid fix arrives again. Each status change is an event, which gives the report the NO_SIGNAL overlay.

### 6.8 Worked examples (these become unit tests TC-CALC-01..06)

| # | Timeline (local) | Expected |
|---|---|---|
| 1 | In 09:00, out 17:00, no exits | worked 8:00, outside 0 |
| 2 | In 09:00; exit detected 11:00:00; enter 11:02:00 (grace 3 m) | BLIP logged; worked 8:00 if out 17:00 |
| 3 | In 09:00; exit detected 11:00; confirmed 11:03; enter 11:40; out 17:00 | worked 7:20; unpermitted 0:40; violations 1 |
| 4 | Same as #3 + APPROVED EXIT 11:00–11:30 | worked 7:20 (setting false); permitted 0:30; unpermitted 0:10; violations 1 |
| 5 | Same as #4 but EXIT 10:45–12:00 | permitted 0:40; unpermitted 0; violations 0 |
| 6 | In 09:00; exit 13:00 confirmed; never returns; auto-checkout 90 min | session closed at 13:00, close_reason AUTO_OUTSIDE; worked 4:00; violations 2 (outside + auto-checkout) |
| 7 | In 22:00 (Mon), out 06:00 (Tue) | session date Mon; worked 8:00 |

---

## 7. User Interface Requirements

### 7.1 General UI Rules

- **UI-1:** Arabic-first and RTL. All layouts must mirror correctly in English (LTR).
- **UI-2:** Font: "IBM Plex Sans Arabic" (bundled, OFL licence), with the system font as fallback. Numbers use Western digits (0–9) with tabular figures.
- **UI-3:** Touch targets ≥ 48 dp. Text contrast ≥ 4.5:1 (WCAG AA). Support system font scaling up to 130% without clipped text.
- **UI-4:** Light and dark themes follow the system setting.
- **UI-5:** Times are shown in 12-hour format with ص/م in Arabic, and `h:mm a` in English. Durations are shown as `7س 20د`.
- **UI-6:** Every list has empty, loading (skeleton) and error (with Retry) states.
- **UI-7:** Destructive actions need an in-app confirmation sheet.

### 7.2 Navigation

**Employee / Manager (bottom navigation):** `الرئيسية` (home/timer) · `طلباتي` · `سجلي` · `حسابي`. A Manager additionally gets `الفريق` (live board + requests inbox + reports for their branches).

**Owner (bottom navigation):** `المتابعة` (live board) · `الطلبات` (inbox, with a badge count) · `التقارير` · `الإدارة` (branches, employees, settings, audit log).

### 7.3 Screen Catalogue

| ID | Screen | Role | Key elements | Requirements |
|---|---|---|---|---|
| S-01 | Splash / version check | All | Logo, force-update gate | FR-GEN-003 |
| S-02 | Welcome | All | `دخول` / `عندي كود دعوة` / `تسجيل صاحب صيدلية` | AUTH |
| S-03 | Login | All | Mobile, password, show/hide, error area | FR-AUTH-002 |
| S-04 | Activate with invite | Emp | Mobile, code (6 boxes), new password ×2 | FR-AUTH-003 |
| S-05 | Owner register | Owner | Name, mobile, password, org name, timezone | FR-AUTH-001 |
| S-06 | Consent | Emp/Mgr | Full disclosure text, agree / disagree | FR-PRIV-001 |
| S-07 | Permission setup wizard | Emp/Mgr | Step cards (a)–(e), each with a status tick and a settings button; OEM battery guide (Xiaomi/Oppo/Realme/Samsung/Huawei illustrations) | FR-ATT-001 |
| S-08 | Employee home — not checked in | Emp | Greeting, today's shift (if any), branch, a big `تسجيل حضور` button, readiness warnings | FR-ATT-001/002 |
| S-09 | Employee home — in session | Emp | Large timer, state chip, branch, check-in time, active permission banner, `اطلب إذن` button, `تسجيل انصراف` button | FR-ATT-003/005/007, FR-REQ-006 |
| S-10 | Day summary sheet | Emp | Worked, outside (permitted/unpermitted), exits count | FR-ATT-007 AC4 |
| S-11 | New request | Emp | Type selector (4 chips), dynamic fields, quick durations, reason, submit | FR-REQ-001 |
| S-12 | My requests | Emp | List with status chips; detail with timeline; cancel | FR-REQ-003/005 |
| S-13 | My history | Emp | Month calendar + day detail | FR-ATT-009, FR-REP-005 |
| S-14 | Profile / My data | All | FR-GEN-002, FR-PRIV-002, language, logout | GEN, PRIV |
| S-20 | Live board | Owner/Mgr | Branch sections, counters, employee rows with chips | FR-LIVE-001 |
| S-21 | Requests inbox | Owner/Mgr | Tabs, request cards with approve/reject buttons, note sheet | FR-REQ-002/005 |
| S-22 | Reports — monthly | Owner/Mgr | Month picker, branch filter, table/cards, export | FR-REP-001/004 |
| S-23 | Employee day timeline | Owner/Mgr | Timeline bar, event list, correction button (Owner) | FR-REP-002, FR-ATT-013 |
| S-24 | Violations | Owner/Mgr | Filterable list | FR-REP-003 |
| S-30 | Branches list | Owner | Cards, add button | FR-BRN-003 |
| S-31 | Branch editor | Owner | Name, address, map + pin + radius slider + circle, accuracy hint | FR-BRN-001/002 |
| S-32 | Employees list | Owner/Mgr | Search, filters, add | FR-EMP-003 |
| S-33 | Employee editor | Owner/Mgr | Fields, role, branches, schedule tab, invite code + share, reset device, deactivate | FR-EMP-001/002/004, FR-AUTH-005 |
| S-34 | Org settings | Owner | All [CONFIG] values grouped: "الحدود والدقة", "الخروج والانصراف التلقائي", "التأخير", "الإشعارات", "الخصوصية" | FR-BRN-004 |
| S-35 | Audit log | Owner | Filterable list, entry detail with before/after | FR-AUD-002 |
| S-40 | Notification center | All | List, unread dot, deep links | FR-NOT-002 |

### 7.4 Key Screen Copy (Arabic → English)

| Key | ar | en |
|---|---|---|
| btn_check_in | تسجيل حضور | Check in |
| btn_check_out | تسجيل انصراف | Check out |
| state_inside | جوه الصيدلية | Inside the pharmacy |
| state_outside | برة الحدود — التايمر واقف | Outside — timer paused |
| state_outside_permitted | برة بإذن | Out with permission |
| state_exit_pending | خارج دلوقتي… | Leaving… |
| btn_request | اطلب إذن | Request permission |
| worked_today | ساعات النهارده | Worked today |
| req_exit | إذن خروج | Exit permission |
| req_late | إذن تأخير | Late arrival |
| req_early | إذن انصراف بدري | Early leave |
| req_dayoff | إجازة | Day off |
| status_pending | مستني الرد | Pending |
| status_approved | متوافق عليه | Approved |
| status_rejected | مرفوض | Rejected |
| status_cancelled | اتلغى | Cancelled |
| status_expired | انتهى من غير رد | Expired |

---

## 8. Permissions Flow (Mobile)

### 8.1 Android Order (must follow exactly)

1. Consent screen (S-06) — the prominent disclosure.
2. `POST_NOTIFICATIONS` (Android 13+).
3. `ACCESS_FINE_LOCATION` + `ACCESS_COARSE_LOCATION` (the user must pick "Precise").
4. A rationale screen, then `ACCESS_BACKGROUND_LOCATION`. On Android 11+ this opens the system settings, where the user must choose `Allow all the time`. The app shows an illustrated hint first: `في الشاشة الجاية اختار "السماح طوال الوقت"`.
5. Battery optimisation exemption (`REQUEST_IGNORE_BATTERY_OPTIMIZATIONS` intent), followed by the OEM-specific auto-start guide (dontkillmyapp-style instructions bundled as images and text).
6. Manifest: `FOREGROUND_SERVICE`, `FOREGROUND_SERVICE_LOCATION` (Android 14+), `RECEIVE_BOOT_COMPLETED`, `WAKE_LOCK`, `INTERNET`, `ACCESS_NETWORK_STATE`.

### 8.2 iOS Order

1. Consent screen.
2. Notifications authorization.
3. `requestWhenInUseAuthorization`, then `requestAlwaysAuthorization` (explain first). Request `temporaryFullAccuracy` with purpose key `AttendanceCheck` if the user chose reduced accuracy.
4. Info.plist: `NSLocationWhenInUseUsageDescription`, `NSLocationAlwaysAndWhenInUseUsageDescription`, `NSLocationTemporaryUsageDescriptionDictionary`. Add `UIBackgroundModes: location` **only if** testing shows region monitoring plus significant-change is insufficient (it triggers a stricter App Store review).

### 8.3 Permission Copy (used in the S-07 cards and the plist)

- **Location (always):** `التطبيق بيستخدم موقعك وقت الشيفت بس علشان يتأكد إنك جوه الصيدلية ويحسب ساعاتك. أول ما تسجل انصراف التتبع بيقف.`
- **Notifications:** `علشان نبلغك لو خرجت برة الحدود، ولما المدير يرد على طلباتك.`
- **Battery:** `بعض الموبايلات بتقفل التطبيق علشان توفر البطارية، وده بيوقف حساب ساعاتك. استثني التطبيق من توفير البطارية.`

---

## 9. Notification Catalogue

| ID | Trigger | Recipient | Channel | Arabic text | Deep link |
|---|---|---|---|---|---|
| N-01 | Check-in | Owner, Manager | push (default OFF) | `{employee} سجل حضور في {branch} الساعة {time}` | S-23 |
| N-10 | First outside fix | Employee | **local** + push | `إنت خرجت برة حدود {branch}. لو مرجعتش خلال {grace} دقايق التايمر هيقف.` [اطلب إذن خروج] [أنا جوه] | S-09 |
| N-11 | Exit confirmed | Employee | push | `التايمر وقف لأنك برة الصيدلية من {time}.` | S-09 |
| N-12 | Re-entry after OUTSIDE | Employee | local | `رجعت جوه {branch}. التايمر اشتغل تاني.` | S-09 |
| N-13 | Auto check-out | Employee | push | `اتسجل انصرافك أوتوماتيك لأنك فضلت برة الصيدلية من غير إذن من {time}.` | S-13 |
| N-14 | Forgot check-in (Android, schedule) | Employee | local | `إنت في الصيدلية ولسه ما سجلتش حضور.` | S-08 |
| N-15 | Permission ending in 5 min | Employee | local | `إذن الخروج بيخلص بعد 5 دقايق.` | S-09 |
| N-20 | Unpermitted exit confirmed | Owner, Manager | push (high priority) | `{employee} خرج برة {branch} من {time} من غير إذن.` | S-23 |
| N-21 | Auto check-out | Owner, Manager | push | `{employee} اتسجل انصرافه أوتوماتيك — برة من غير إذن من {time}.` | S-23 |
| N-22 | Mock location | Owner | push (high) | `فيه برنامج تغيير موقع على موبايل {employee}.` | S-23 |
| N-23 | No signal 30 min | Owner, Manager | push | `مش واصلنا أي إشارة من موبايل {employee} من {time}.` | S-23 |
| N-30 | New request | Approvers | push + actions | `{employee} طالب {type} من {start} لـ {end}: {reason}` [موافقة] [رفض] | S-21 |
| N-31 | Approved | Employee | push | `اتوافق على {type} ({start}–{end}).` | S-12 |
| N-32 | Rejected | Employee | push | `اترفض {type}: {note}` | S-12 |
| N-33 | Expired | Employee | push | `طلب {type} انتهى من غير رد.` | S-12 |
| N-40 | Config changed | Employee devices | silent data push | — (re-sync branches, re-register geofences) | — |

Rules: push payloads carry IDs only, never coordinates (NFR-SEC-009). Every notification is also written to the in-app center, except silent ones.

---

## 10. External Interface Requirements

### 10.1 API Conventions

- Base URL `/api/v1`, JSON, UTF-8, HTTPS only.
- Auth: `Authorization: Bearer <access_token>`, plus header `X-Device-Id` for attendance roles.
- Errors: `{ "error": { "code": "DEVICE_NOT_BOUND", "message": "...", "details": {} } }` with the proper HTTP status. The app maps `code` to a localised message (Appendix A).
- Pagination: cursor based, `?cursor=&limit=` (max 100).
- Timestamps: ISO-8601 UTC. Every response includes header `X-Server-Time`.
- Idempotency: mutation endpoints that devices call accept `Idempotency-Key` (attendance uses `client_event_id`).
- Every endpoint enforces RBAC and tenant scope on the server (NFR-SEC-003).

### 10.2 Endpoints

| Method & Path | Role | Purpose | Req |
|---|---|---|---|
| POST /auth/owner/register | public | Create org + owner | FR-AUTH-001 |
| POST /auth/login | public | Login (+ device id for attendance roles) | FR-AUTH-002/005 |
| POST /auth/activate | public | Invite code activation | FR-AUTH-003 |
| POST /auth/refresh | public | Rotate tokens | FR-AUTH-004 |
| POST /auth/logout | any | Revoke refresh token | FR-AUTH-004 |
| GET /me | any | Profile, roles, branches, settings snapshot | FR-GEN-002 |
| POST /me/consent | emp/mgr | Store consent {version} | FR-PRIV-001 |
| POST /devices/push-token | any | Register FCM token | FR-NOT-001 |
| GET /time | any | Server time anchor | §6.6 |
| GET /app/config | public | min_supported_version, consent_version | FR-GEN-003 |
| GET/PATCH /org/settings | owner | Org settings | FR-BRN-004 |
| GET/POST /branches | owner (GET: mgr scoped) | List / create | FR-BRN-001/003 |
| GET/PATCH /branches/{id} | owner | Detail / edit | FR-BRN-002 |
| POST /branches/{id}/deactivate | owner | Deactivate | FR-BRN-002 |
| GET/POST /employees | owner, mgr scoped | List / create (returns invite code) | FR-EMP-001/003 |
| GET/PATCH /employees/{id} | owner, mgr scoped | Detail / edit | FR-EMP-002 |
| POST /employees/{id}/deactivate | owner | Deactivate | FR-EMP-002 |
| POST /employees/{id}/reset-device | owner, mgr scoped | Unbind device | FR-AUTH-005 |
| POST /employees/{id}/invite | owner, mgr scoped | Regenerate invite code | FR-AUTH-003 |
| PUT /employees/{id}/schedule | owner | Weekly schedule | FR-EMP-004 |
| POST /attendance/check-in | emp/mgr | Start session | FR-ATT-002 |
| POST /attendance/check-out | emp/mgr | End session | FR-ATT-007 |
| POST /attendance/events | emp/mgr | Batch events (≤ 50) | FR-ATT-004..012 |
| GET /attendance/me/current | emp/mgr | Open session + intervals + totals | FR-ATT-003 |
| GET /attendance/me/sessions?month= | emp/mgr | Own history | FR-ATT-009 |
| GET /attendance/sessions?branchId&employeeId&from&to | owner, mgr scoped | Sessions | FR-REP-002 |
| GET /attendance/sessions/{id} | owner, mgr scoped, own | Session + events + intervals | FR-REP-002 |
| PATCH /attendance/sessions/{id} | owner | Manual correction {check_in_at?, check_out_at?, reason} | FR-ATT-013 |
| GET /live?branchId= | owner, mgr scoped | Live board | FR-LIVE-001 |
| POST /requests | emp/mgr | Create | FR-REQ-001 |
| GET /requests?scope=mine\|inbox&status&branchId | any | Lists | FR-REQ-005 |
| POST /requests/{id}/approve | approver | {note?} | FR-REQ-002 |
| POST /requests/{id}/reject | approver | {note} | FR-REQ-002 |
| POST /requests/{id}/cancel | owner of request / approver (revoke) | | FR-REQ-003 |
| GET /reports/monthly?month&branchId | owner, mgr scoped | Summary rows | FR-REP-001 |
| GET /reports/monthly.csv?month&branchId | owner, mgr scoped | CSV | FR-REP-004 |
| GET /reports/violations?month&branchId&employeeId | owner, mgr scoped | Violations | FR-REP-003 |
| GET /notifications, POST /notifications/read | any | Center | FR-NOT-002 |
| GET /audit?entity&from&to | owner | Audit log | FR-AUD-002 |

### 10.3 Key Payloads

**POST /attendance/check-in — request**
```json
{
  "client_event_id": "6f1c…-uuid",
  "branch_id": "br_123",
  "fix": { "lat": 30.0444, "lng": 31.2357, "accuracy_m": 18.5, "is_mock": false, "fix_time": "2026-11-22T07:01:12Z" },
  "device_time": "2026-11-22T07:01:13Z",
  "elapsed_realtime_ms": 98234123,
  "boot_id": "a1b2…",
  "app_version": "1.0.0", "os": "android", "os_version": "14"
}
```
**Response 201**
```json
{ "session": { "id": "ses_9", "branch_id": "br_123", "state": "ACTIVE_INSIDE", "check_in_at": "2026-11-22T07:01:12Z",
  "worked_seconds": 0, "tracking_status": "OK" },
  "branch_geofence": { "lat": 30.0444, "lng": 31.2357, "radius_m": 100 },
  "settings": { "exit_grace_minutes": 3, "hysteresis_m": 20, "max_fix_accuracy_m": 75, "android_fix_interval_s": 60 } }
```
Errors: `OUTSIDE_GEOFENCE` (422, details {nearest_branch, distance_m}), `LOW_ACCURACY` (422), `MOCK_LOCATION` (422), `SESSION_ALREADY_OPEN` (409), `BRANCH_NOT_ASSIGNED` (403), `BRANCH_INACTIVE` (409), `DEVICE_NOT_BOUND` (403), `CONSENT_REQUIRED` (403).

**POST /attendance/events — request**
```json
{ "events": [ { "client_event_id": "…", "session_id": "ses_9", "type": "GEOFENCE_EXIT_DETECTED",
  "fix": { "lat": 30.0461, "lng": 31.2372, "accuracy_m": 22, "is_mock": false, "fix_time": "…" },
  "device_time": "…", "elapsed_realtime_ms": 0, "boot_id": "…", "queued": false } ] }
```
**Response 200:** `{ "accepted": ["…ids"], "duplicates": ["…"], "rejected": [{ "id": "…", "code": "SESSION_CLOSED" }], "session": { …current state & totals } }`

### 10.4 CSV Columns (FR-REP-004)

Monthly summary: `employee_name, mobile, branch, days_present, worked_hours (decimal, 2dp), avg_hours_per_day, outside_permitted_hours, outside_unpermitted_hours, violations, late_days, late_excused_days, early_leave_days, day_off_days`. The header row is localised (Arabic when the app language is Arabic).

### 10.5 Hardware and Software Interfaces

GPS/Fused location provider; Core Location; FCM/APNs; Google Maps SDK (Android/iOS); the device secure storage (Android Keystore / iOS Keychain via `flutter_secure_storage`).

---

## 11. Data Requirements

### 11.1 Schema (PostgreSQL — Prisma models; all tables have `id` (cuid/uuid), `created_at`, `updated_at`, and `organization_id` unless noted)

**organizations** — `name`, `timezone` (IANA), `status`.

**organization_settings** (1:1 with org) — `max_fix_accuracy_m int=75`, `hysteresis_m int=20`, `exit_grace_minutes int=3`, `auto_checkout_after_outside_minutes int=90`, `max_session_hours int=16`, `permitted_exit_counts_as_worked bool=false`, `notify_unpermitted_exit bool=true`, `notify_check_in bool=false`, `max_exit_permission_minutes int=240`, `retro_request_hours int=24`, `late_tolerance_minutes int=10`, `location_retention_days int=90`, `android_fix_interval_s int=60`, `quiet_hours_start time`, `quiet_hours_end time`.

**users** — `full_name`, `mobile_e164` (unique per org; globally unique for owners), `password_hash` (argon2id), `role enum(OWNER, MANAGER, EMPLOYEE)`, `job_title`, `status enum(INVITED, ACTIVE, INACTIVE)`, `invite_code_hash`, `invite_expires_at`, `failed_login_count`, `locked_until`, `language enum(ar,en)`, `consent_version`, `consent_at`.

**branches** — `name`, `address`, `lat numeric(9,6)`, `lng numeric(9,6)`, `radius_m int check 50..500`, `status enum(ACTIVE, INACTIVE)`.

**employee_branches** — `user_id`, `branch_id`, `is_manager bool`. Unique (user_id, branch_id).

**devices** — `user_id`, `platform enum(android, ios)`, `device_fingerprint`, `push_token`, `app_version`, `os_version`, `bound_at`, `unbound_at`. At most one active device per user (partial unique index where `unbound_at is null`).

**refresh_tokens** — `user_id`, `device_id`, `token_hash`, `family_id`, `expires_at`, `revoked_at`, `replaced_by`.

**weekly_schedules** — `user_id`, `weekday 0..6`, `branch_id`, `is_off bool`, `start_time time`, `end_time time`. Unique (user_id, weekday).

**attendance_sessions** — `user_id`, `branch_id`, `local_date date`, `check_in_at timestamptz`, `check_out_at timestamptz null`, `state enum`, `close_reason enum(MANUAL, AUTO_OUTSIDE, AUTO_CLOSED_MAX, DEACTIVATED, CORRECTED) null`, `tracking_status enum`, `pending_exit_at timestamptz null`, `worked_seconds int`, `outside_permitted_seconds int`, `outside_unpermitted_seconds int`, `no_signal_seconds int`, `violations int`, `late_minutes int null`, `late_excused bool`, `early_minutes int null`, `early_excused bool`, `flags text[]` (e.g. CHECKOUT_FROM_OUTSIDE, TIME_UNVERIFIED), `deleted_at`. Partial unique index: one open session per user (`check_out_at is null and deleted_at is null`).

**attendance_events** — `session_id null`, `user_id`, `type enum`, `client_event_id uuid unique`, `device_time`, `received_at`, `effective_time`, `elapsed_realtime_ms bigint`, `boot_id`, `queued bool`, `lat`, `lng`, `accuracy_m`, `is_mock`, `payload jsonb`, `source enum(DEVICE, SERVER)`. Immutable (no UPDATE except the retention job nulling lat/lng).

**attendance_intervals** — `session_id`, `type enum(ACTIVE, OUTSIDE_PERMITTED, OUTSIDE_UNPERMITTED)`, `start_at`, `end_at`, `request_id null`. Fully regenerated by `recompute()`.

**requests** — `user_id`, `branch_id`, `type enum`, `start_at`, `end_at`, `date_from`, `date_to`, `reason`, `status enum`, `decided_by`, `decided_at`, `decision_note`, `cancelled_at`, `created_from enum(APP, EXIT_NOTIFICATION)`.

**notifications** — `user_id`, `type`, `title`, `body`, `data jsonb`, `read_at`, `sent_at`, `delivery_status`.

**audit_logs** — `actor_user_id`, `entity_type`, `entity_id`, `action`, `before jsonb`, `after jsonb`, `reason`, `ip`, `user_agent`. Append-only: the DB role used by the app has no UPDATE/DELETE on this table.

**consents** — `user_id`, `version`, `accepted bool`, `at`, `device_id`.

### 11.2 Local Device Storage (drift)

`pending_events` (the full event JSON, attempts, last_error), `session_cache` (current session + intervals), `branch_cache` (assigned branches + geofences + settings), `time_anchor` (server_time, elapsed_realtime, boot_id). Tokens go in secure storage only.

### 11.3 Data Integrity Rules

- DI-1: `attendance_intervals` must exactly tile `[check_in_at, check_out_at or now]` minus any dropped outside tail. Assert this in `recompute()` tests.
- DI-2: All monetary/hour totals are computed on the server only.
- DI-3: Every query filters by `organization_id` (enforced with a Prisma middleware/extension plus a test that every repository method takes the tenant id).

---

## 12. Non-Functional Requirements

### 12.1 Performance (PERF)

| ID | Priority | Requirement | Verification |
|---|---|---|---|
| NFR-PERF-001 | Must | API p95 latency ≤ 400 ms, p99 ≤ 1 s, at 50 req/s | Load test (k6) |
| NFR-PERF-002 | Must | Check-in end-to-end (tap → confirmed) ≤ 8 s with good GPS, ≤ 25 s worst case including the fix timeout | Field test |
| NFR-PERF-003 | Must | Owner receives N-20 ≤ 2 min after `exit_detected_at + grace` (Android, app in background, online) | Field test, 20 trials, ≥ 90% pass |
| NFR-PERF-004 | Should | iOS exit detection latency ≤ 5 min after physically crossing the radius + 100 m | Field test |
| NFR-PERF-005 | Must | App cold start ≤ 3 s on a mid-range Android (e.g. Samsung A14) | Profiling |
| NFR-PERF-006 | Must | Recompute of a session with 500 events ≤ 50 ms | Unit benchmark |

### 12.2 Battery (BAT)

| ID | Priority | Requirement |
|---|---|---|
| NFR-BAT-001 | Must | Battery use attributable to the app ≤ 6% over an 8-hour shift on a mid-range Android, and ≤ 5% on iPhone 12 or newer |
| NFR-BAT-002 | Must | No location requests at all when no session is open (except FR-ATT-010, if enabled) |

### 12.3 Reliability and Availability (REL)

| ID | Priority | Requirement |
|---|---|---|
| NFR-REL-001 | Must | Backend availability ≥ 99.5% monthly |
| NFR-REL-002 | Must | Zero event loss: every event persisted locally is delivered or visibly failed after 72 h. Verified with airplane-mode tests. |
| NFR-REL-003 | Must | Scheduled jobs (exit confirmation, auto check-out, expiry) fire within 30 s of their due time. Jobs are idempotent and recover after a restart (persisted in Redis/BullMQ). |
| NFR-REL-004 | Must | Daily PostgreSQL backup, kept 30 days. Point-in-time recovery ≤ 24 h RPO, 4 h RTO. |
| NFR-REL-005 | Must | Tracking survives: app swipe-away, phone lock 8 h, network loss, reboot (Android) |

### 12.4 Usability (USE)

| ID | Priority | Requirement |
|---|---|---|
| NFR-USE-001 | Must | A new employee completes activation + consent + permissions + first check-in in ≤ 5 min without help (usability test with 5 users, ≥ 4 succeed) |
| NFR-USE-002 | Must | The owner adds a branch and an employee in ≤ 3 min |
| NFR-USE-003 | Must | All copy is in Egyptian colloquial Arabic, using the plain words from Section 7.4 |

### 12.5 Compatibility, Maintainability and Observability

| ID | Priority | Requirement |
|---|---|---|
| NFR-COMP-001 | Must | Tested on: Android 9, 11, 13, 14/15 (Samsung, Xiaomi, Oppo/Realme, one Pixel) and iOS 15, 17, 18 |
| NFR-MNT-001 | Must | Backend unit coverage ≥ 80% overall and **100% of `attendance-engine`**. Mobile: unit tests for the classifier, queue and timer, plus widget tests for S-08, S-09, S-11 and S-21. |
| NFR-MNT-002 | Must | Lint clean (`flutter analyze`, ESLint), formatted, CI on every PR |
| NFR-MNT-003 | Must | OpenAPI spec generated and committed. Mobile API client generated from it or kept in sync by a contract test. |
| NFR-OBS-001 | Must | Structured JSON logs with request id, org id and user id (never coordinates or tokens); Sentry (or similar) crash reporting on mobile and backend |
| NFR-OBS-002 | Should | Metrics: events/min, queue lag, job delay, push failures, NO_SIGNAL count |

---

## 13. Security and Privacy Requirements

### 13.1 Security (SEC)

| ID | Priority | Requirement |
|---|---|---|
| NFR-SEC-001 | Must | TLS 1.2+ only. HSTS. Certificate pinning on mobile is **Should**. |
| NFR-SEC-002 | Must | Passwords hashed with argon2id (memory ≥ 19 MiB, iterations ≥ 2). Invite codes stored hashed. |
| NFR-SEC-003 | Must | RBAC + tenant isolation enforced on every endpoint in the server (guards). Automated tests: user from org A gets 404 on every resource of org B. Manager gets 403 outside their branches. |
| NFR-SEC-004 | Must | JWT signed with RS256 or EdDSA. Access 15 min. Refresh rotation with reuse detection (FR-AUTH-004). |
| NFR-SEC-005 | Must | Tokens stored only in Keystore/Keychain via `flutter_secure_storage` |
| NFR-SEC-006 | Must | Rate limits: login 5/15 min per mobile + 20/15 min per IP; activate 5/15 min; events 120/min per device |
| NFR-SEC-007 | Must | Input validation on every DTO (class-validator), lat ∈ [−90, 90], lng ∈ [−180, 180], accuracy ≥ 0, strings length-limited |
| NFR-SEC-008 | Should | Root/jailbreak detection: warn the user and flag the device (do not block in MVP) |
| NFR-SEC-009 | Must | Push payloads contain no PII beyond the display text, and never coordinates |
| NFR-SEC-010 | Must | Secrets in environment variables or a secret manager, never committed. Google Maps key restricted to app package / bundle id. |
| NFR-SEC-011 | Must | OWASP ASVS L1 and OWASP MASVS-L1 checklist passed before release |
| NFR-SEC-012 | Must | Audit log append-only (DB permission level) |

### 13.2 Privacy — Consent Text (FR-PRIV-001, version `2026-11-v1`)

> **ليه التطبيق محتاج موقعك؟**
> التطبيق ده بيسجل حضورك وانصرافك في الصيدلية ويحسب ساعات شغلك.
> • **إمتى بنستخدم الموقع؟** من ساعة ما تسجل حضور لحد ما تسجل انصراف بس، **حتى لو التطبيق مقفول أو مش شغال قدامك**. بعد الانصراف التتبع بيقف خالص.
> • **بنعمل بيه إيه؟** بنتأكد إنك جوه حدود الصيدلية. لو خرجت برة الحدود من غير إذن، التايمر بيقف وصاحب الصيدلية بيوصله إشعار.
> • **بنحفظ إيه؟** بنحفظ مكانك بس في لحظات معينة (الحضور، الخروج، الرجوع، الانصراف)، ومش بنحفظ خط سيرك. الإحداثيات بتتمسح بعد {90} يوم.
> • **مين يشوف البيانات؟** صاحب الصيدلية ومدير فرعك بس.
> • تقدر تشوف بياناتك في أي وقت من "حسابي ← بياناتي".
>
> [موافق]  [مش موافق]

### 13.3 Regulatory (REG)

| ID | Priority | Requirement |
|---|---|---|
| REG-001 | Must | Egyptian PDPL 151/2020: explicit and informed consent (FR-PRIV-001), purpose limitation (attendance only), minimisation (CON-7, BR-22), retention (FR-PRIV-003), data-subject access (FR-PRIV-002). The client is the data controller. Web Study / the host is the processor. **[OPEN: OI-10 — whether the client must register/obtain a licence with the Personal Data Protection Center]** |
| REG-002 | Must | Google Play: in-app prominent disclosure before the runtime prompt; Play Console location permissions declaration with a demo video; data-safety form listing precise location (collected, not shared, purpose: app functionality) |
| REG-003 | Must | Apple: purpose strings (§8.3); App Privacy "Precise Location — linked to user — App Functionality"; review notes with a demo account and an explanation that tracking happens only during shifts |
| REG-004 | Must | Privacy policy and terms URLs (Arabic + English) hosted and linked in the app and both stores **[OPEN: OI-11 — client provides legal text or approves ours]** |
| REG-005 | Should | An employee can request deletion of their account. The Owner deactivates it, and personal data is anonymised after the legal retention period for employment records **[OPEN: OI-10]**. |

### 13.4 Location Data Minimisation (summary)

Coordinates are stored only on these events: CHECK_IN, CHECK_OUT, GEOFENCE_EXIT_DETECTED, GEOFENCE_ENTER, MOCK_DETECTED, and optionally HEARTBEAT (Android: rounded to 3 decimals ≈ 110 m). Coordinates are never shown on a map to the Owner in MVP (the live board shows status only) **[OPEN: OI-5]**.

---

## 14. Store and Release Requirements

| ID | Priority | Requirement |
|---|---|---|
| REL-STORE-001 | Must | Prepare a 30–60 s screen-recorded video: consent → permission prompts → check-in → leaving the geofence → timer paused → owner notification |
| REL-STORE-002 | Must | Demo accounts for reviewers (owner + employee) with a demo branch whose geofence is large (500 m) and an org setting that makes testing possible |
| REL-STORE-003 | Must | Internal testing track (Play) / TestFlight with ≥ 5 real pharmacy staff for 1 week before production |
| REL-STORE-004 | Must | Versioning: semantic version; build number auto-increments in CI |
| REL-STORE-005 | Must | Separate environments: dev, staging, production (separate Firebase projects and API URLs via `--dart-define`) |

---

## 15. Edge Cases Catalogue (each needs a test or a documented manual check)

| # | Case | Expected behaviour |
|---|---|---|
| EC-01 | GPS jumps outside for 1 fix and back | BLIP, no pause (BR-4) |
| EC-02 | Employee goes to the rooftop or basement of the pharmacy, with a poor fix | Fixes with accuracy > 75 m are ignored. State is kept. |
| EC-03 | Pharmacy on a busy street; the employee stands at the door | Covered by the hysteresis buffer (BR-3). The owner can enlarge the radius. |
| EC-04 | Two branches 150 m apart, employee assigned to both | The nearest center is chosen at check-in, and the employee can switch before confirming (FR-ATT-002 AC4). Monitoring uses the session branch only. |
| EC-05 | Phone dies (battery 0) mid-shift | Android: NO_SIGNAL after 30 min. On reboot with the session still open, tracking resumes. If the device is outside, the normal exit flow runs with `exit_detected_at` = first outside fix after boot (flag TIME_UNVERIFIED when needed). |
| EC-06 | Employee force-stops the app (Android settings) | The foreground service dies, so NO_SIGNAL fires. Next open: re-sync and warning. |
| EC-07 | Location permission revoked mid-shift | PERMISSION_CHANGED sent on the next app wake. tracking_status = PERMISSION_REVOKED. The owner is notified once. |
| EC-08 | Offline for 3 hours with exits | Events queued and replayed. The server reconstructs time (§6.6). Notifications to the owner arrive late, marked `(متأخر)`. |
| EC-09 | Device clock manually changed | Server time / monotonic reconstruction is used. TIME_UNVERIFIED only after a reboot while offline. |
| EC-10 | Shift crosses midnight | BR-12 |
| EC-11 | DST change during a shift | Durations are computed in UTC and are unaffected. Local display is converted with the IANA timezone. |
| EC-12 | Approver approves an EXIT after the employee already returned | Retroactive reclassification (FR-REQ-002 AC3) |
| EC-13 | Request window partially covers the outside interval | Split (§6.4) |
| EC-14 | Owner changes the radius while employees are checked in | N-40 silent push → re-register. Evaluation uses the new radius from receipt. Past intervals are not recomputed. |
| EC-15 | Employee deactivated mid-shift | Session force-closed (DEACTIVATED). Tokens revoked. The device stops tracking on its next sync, or immediately via the N-40 push. |
| EC-16 | Two approvers decide at the same time | First write wins (optimistic lock on status). FR-REQ-002 AC4. |
| EC-17 | Duplicate event submission | `client_event_id` unique → returned under `duplicates` |
| EC-18 | iOS user selected "Approximate location" | Block check-in. Request temporary full accuracy. Explain. |
| EC-19 | Employee tries to check in at a branch that is not assigned to them, while standing inside it | `BRANCH_NOT_ASSIGNED`: `الفرع ده مش من فروعك.` |
| EC-20 | Exit detected, then the app is offline for the whole grace period | The device shows the paused state locally after the grace. The server confirms on sync using effective times. |

---

## 16. Acceptance Test Scenarios (Gherkin — must be automated where possible; field tests for GPS)

```gherkin
Feature: Check-in inside geofence
  Scenario: TC-ATT-01 successful check-in
    Given employee "Mona" is assigned to branch "Main" with radius 100 m
    And Mona has accepted consent and granted "Always" precise location
    And Mona's current fix is 40 m from the branch center with accuracy 15 m
    When Mona taps "تسجيل حضور"
    Then a session in state ACTIVE_INSIDE is created for "Main"
    And the timer starts at 00:00:00
    And the Android foreground notification shows "الشيفت شغال"

  Scenario: TC-ATT-02 reject outside geofence
    Given Mona's fix is 260 m from the center with accuracy 12 m
    When Mona taps "تسجيل حضور"
    Then no session is created
    And the message contains "إنت برة حدود الصيدلية (260 متر من Main)"

  Scenario: TC-ATT-03 reject mock location
    Given Mona's fix has is_mock = true
    When Mona taps "تسجيل حضور"
    Then the API returns MOCK_LOCATION
    And no session is created

Feature: Exit and grace
  Scenario: TC-ATT-10 blip within grace
    Given Mona is ACTIVE_INSIDE since 09:00
    When an outside fix arrives at 11:00:00 and an inside fix at 11:02:00
    Then a BLIP event is logged
    And no OUTSIDE interval exists
    And the owner receives no notification

  Scenario: TC-ATT-11 confirmed unpermitted exit
    Given Mona is ACTIVE_INSIDE since 09:00 and grace is 3 minutes
    When an outside fix arrives at 11:00:00 and no inside fix arrives before 11:03:00
    Then the session state becomes OUTSIDE
    And the ACTIVE interval ends at 11:00:00
    And the owner receives N-20 within 2 minutes of 11:03:00

  Scenario: TC-ATT-12 re-entry resumes timer
    Given Mona has been OUTSIDE since 11:00:00
    When an inside fix arrives at 11:40:00
    Then a new ACTIVE interval starts at 11:40:00
    And an OUTSIDE_UNPERMITTED interval 11:00–11:40 exists
    And violations = 1

Feature: Permission requests
  Scenario: TC-REQ-01 approved exit makes outside time permitted
    Given Mona has an APPROVED EXIT request 11:00–11:30
    And Mona is outside from 11:00 to 11:40
    Then OUTSIDE_PERMITTED = 30 min and OUTSIDE_UNPERMITTED = 10 min

  Scenario: TC-REQ-02 retroactive approval
    Given Mona was OUTSIDE_UNPERMITTED 11:00–11:20 and has returned
    When the owner approves Mona's EXIT request 11:00–11:30 created at 11:05
    Then the interval becomes OUTSIDE_PERMITTED
    And violations decrease by 1

  Scenario: TC-REQ-03 manager cannot approve own request
    Given "Ahmed" is manager of "Main" and submits an EXIT request
    Then Ahmed does not see his own request in the inbox
    And POST /requests/{id}/approve by Ahmed returns 403

  Scenario: TC-REQ-04 expiry
    Given a PENDING EXIT request 13:00–13:30
    When the time reaches 13:30 with no decision
    Then status = EXPIRED and Mona receives N-33

Feature: Auto check-out
  Scenario: TC-ATT-20 outside too long
    Given auto_checkout_after_outside_minutes = 90
    And Mona has been OUTSIDE_UNPERMITTED since 13:00
    When the time reaches 14:30
    Then the session is CLOSED with close_reason AUTO_OUTSIDE and check_out_at = 13:00
    And Mona receives N-13 and the owner receives N-21

Feature: Tenant isolation
  Scenario: TC-SEC-01
    Given owner A of org A and branch B1 of org B
    When owner A calls GET /branches/{B1}
    Then the response is 404
```

Plus the calculation unit tests TC-CALC-01..07 from §6.8, and the offline tests:
- TC-OFF-01: airplane mode for 2 h with an exit and a return → after reconnect, the intervals match the monotonic times within ±5 s.
- TC-OFF-02: reboot while offline → events flagged TIME_UNVERIFIED.

---

## 17. Traceability Matrix

| Business goal | Requirements | Screens | Tests |
|---|---|---|---|
| BG-1 Verified attendance | FR-ATT-001/002/003/007/009/011/014, BR-1, BR-13/14 | S-07, S-08, S-09, S-10, S-13 | TC-ATT-01/02/03, TC-CALC-01 |
| BG-2 Know about exits | FR-ATT-004/005/006/008/012, BR-3/4/5/6/9/10, N-10/11/20/21/23 | S-09, S-20, S-23 | TC-ATT-10/11/12/20, NFR-PERF-003, EC-01..09 |
| BG-3 Traceable permissions | FR-REQ-001..006, BR-7/16/17/18/19, N-30..33 | S-11, S-12, S-21 | TC-REQ-01..04 |
| BG-4 Multi-branch owner view | FR-BRN-001..004, FR-EMP-001..004, FR-LIVE-001 | S-20, S-30..33 | TC-SEC-01, NFR-USE-002 |
| BG-5 Accurate monthly hours | §6, FR-REP-001..005, FR-ATT-013, BR-12/24 | S-22, S-23, S-24 | TC-CALC-01..07, TC-OFF-01/02 |
| Compliance | FR-PRIV-001..003, REG-001..005, NFR-SEC-* | S-06, S-14 | Store review checklist, ASVS/MASVS checklist |

---

## 18. Implementation Guide for the AI Agent (OpenCode)

### 18.1 Repository Layout (monorepo)

```
pharmacy-attendance/
├── SRS.md                      ← this file
├── apps/
│   └── mobile/                 Flutter app
│       ├── lib/
│       │   ├── core/           (env, dio client, error mapping, l10n, theme, router)
│       │   ├── data/           (api clients, drift db, repositories)
│       │   ├── features/
│       │   │   ├── auth/  consent/  permissions/  attendance/  requests/
│       │   │   ├── live_board/  reports/  branches/  employees/  settings/  notifications/
│       │   └── platform/location_tracker.dart   (abstract interface + method/event channels)
│       ├── android/app/src/main/kotlin/.../tracking/  (ForegroundService, GeofenceReceiver, BootReceiver)
│       ├── ios/Runner/Tracking/                       (LocationTracker.swift)
│       └── l10n/app_ar.arb, app_en.arb
├── backend/                    NestJS
│   ├── src/modules/ auth/ org/ branches/ employees/ attendance/ requests/ live/ reports/ notifications/ audit/
│   ├── src/attendance-engine/  (pure functions: classify, recompute, totals — §6)
│   ├── src/jobs/               (exit-confirm, auto-checkout, request-expiry, retention, no-signal)
│   └── prisma/schema.prisma
└── packages/geo-rules/         (shared JSON test vectors for classify() used by both Dart and TS tests)
```

### 18.2 Milestones (implement in order; each ends with green CI and a demo)

| # | Milestone | Contents | Done when |
|---|---|---|---|
| M1 | Backend foundation | Prisma schema, auth (register/login/activate/refresh), RBAC guards, tenant extension, OpenAPI, CI | TC-SEC-01 passes; Swagger lists all M1 endpoints |
| M2 | Attendance engine | `attendance-engine` + unit tests §6.8, events endpoint, check-in/out, jobs (exit-confirm, auto-checkout, max-session) | TC-CALC-01..07, TC-ATT-10/11/12/20 pass (API level) |
| M3 | Mobile shell | Flutter app: auth flows, role routing, l10n ar/en, theme, S-01..S-06, S-14 | Login as owner/employee routes correctly in both languages |
| M4 | Native tracking | `LocationTracker` Android (FGS + fused + geofence + boot) and iOS (region + significant-change), permissions wizard S-07, offline queue | Field test checklist §18.4 passes on 1 Android + 1 iPhone |
| M5 | Employee experience | S-08..S-13, timer sync, local notifications N-10/12/14/15 with actions | TC-ATT-01..03 on device |
| M6 | Owner/Manager experience | Branches (map), employees, schedules, live board, requests inbox with notification actions, settings | NFR-USE-002; TC-REQ-01..04 |
| M7 | Reports and audit | S-22..S-24, CSV, audit log | CSV opens correctly in Excel (Arabic) |
| M8 | Hardening and release | Security checklist, Sentry, rate limits, store assets, privacy policy, internal track | All Must requirements verified; store submission ready |

### 18.3 Definition of Done (every task)

- Code compiles; `flutter analyze` and ESLint produce no warnings; formatted.
- Unit and widget tests added for the requirement IDs touched. The test name contains the ID (e.g. `FR-ATT-005 AC1 blip does not pause`).
- No hard-coded strings or config values.
- The API change is reflected in OpenAPI, and the mobile client is updated.
- The PR description lists the requirement IDs implemented.

### 18.4 Field Test Checklist (manual, real devices)

1. Check in at the door, the counter and the back room. All succeed.
2. Walk 50 m outside for 1 min, then return: blip, no pause.
3. Walk outside for 5 min: the owner receives N-20 and the timer pauses from the exit time.
4. Return: the timer resumes, N-12 is shown.
5. Lock the phone for 2 h in a pocket inside the pharmacy: no false exits.
6. Swipe the app away, then walk out: the exit is still detected.
7. Airplane mode, then walk out and back, then reconnect: the intervals are correct.
8. Reboot the phone mid-shift (Android): the session continues.
9. Install a mock-location app: check-in is rejected.
10. Battery measurement over an 8-hour shift: within NFR-BAT-001.

### 18.5 Guardrails — Do NOT

- Do not compute hours on the device for persistence or reporting.
- Do not store continuous location tracks or send coordinates in push.
- Do not request background location from the Owner role.
- Do not skip the consent screen or change its order in the permission flow.
- Do not hard-delete sessions, events, requests or audit logs.
- Do not add features outside this document (no payroll, no maps of employee positions, no chat).
- Do not use a paid SDK or service without approval (CON-2).

### 18.6 Future Phases (for context only — do not build)

Phase 2: shift templates, overtime, payroll export, selfie at check-in, Wi-Fi BSSID verification, web dashboard, multiple owners/partners. Phase 3: SaaS subscriptions, integration with the pharmacy finance system, leave balances.

---

## 19. Open Issues (client decisions needed before sign-off)

Defaults are already implemented as stated. A changed answer may change these requirements.

| ID | Question | Default in this SRS | Affects |
|---|---|---|---|
| OI-1 | Are shifts fixed per employee, or does each day differ? | Optional weekly schedule (FR-EMP-004) | FR-EMP-004, BR-20/21 |
| OI-2 | On return, should the timer resume automatically, or should the employee confirm? | Auto-resume | BR-6 |
| OI-3 | Is permitted exit time paid (counted as worked)? | No | BR-8 |
| OI-4 | Exit grace period and auto check-out time acceptable (3 min / 90 min)? | 3 / 90 | BR-4, BR-10 |
| OI-5 | Should the owner see employees' location on a map? (privacy risk) | No | §13.4 |
| OI-6 | Enable "forgot to check in" detection (Android, near shift times)? | Off until approved | FR-ATT-010 |
| OI-7 | Allow offline check-in (time verified later)? | No | FR-ATT-014 |
| OI-8 | SMS provider for owner password reset / OTP (cost per SMS) | Manual reset via support | FR-AUTH-006 |
| OI-9 | Use Google Places search for the branch address (paid API)? | Map pin only | FR-BRN-001 |
| OI-10 | Legal: PDPL licence/registration and HR data retention period | Client's legal advisor to confirm | REG-001/005 |
| OI-11 | Privacy policy and terms text | Web Study drafts, client approves | REG-004 |
| OI-12 | Should Managers be able to add employees? | Yes, limited to their branches | FR-EMP-001 |
| OI-13 | Is the first release Android-only (faster), or Android + iOS together? | Both | Plan M4/M8 |
| OI-14 | Expected number of branches and employees (for hosting sizing) | ≤ 10 branches, ≤ 100 employees per org | NFR-PERF |

---

## 20. Change Control

After sign-off, changes are requested in writing, assessed for impact (scope, schedule, cost), approved by both sign-off parties, then recorded in §0.1 with a new version number. Requirement IDs are never reused. Removed requirements are marked "Deleted in vX.Y" instead of being erased.

---

## Appendix A — Error Codes and Messages

| Code | HTTP | ar | en |
|---|---|---|---|
| INVALID_CREDENTIALS | 401 | رقم الموبايل أو كلمة السر غلط | Wrong mobile number or password |
| ACCOUNT_LOCKED | 423 | محاولات كتير غلط. جرب تاني بعد {minutes} دقيقة. | Too many attempts. Try again in {minutes} min. |
| MOBILE_TAKEN | 409 | رقم الموبايل ده متسجل قبل كده | This mobile number is already registered |
| INVITE_INVALID | 400 | كود الدعوة غلط أو انتهى. اطلب كود جديد من المدير. | Invite code invalid or expired. Ask your manager for a new one. |
| DEVICE_NOT_BOUND | 403 | الحساب ده مربوط بموبايل تاني. اطلب من المدير يفك الربط. | This account is linked to another phone. Ask your manager to reset it. |
| CONSENT_REQUIRED | 403 | لازم توافق على استخدام الموقع الأول. | You need to accept location use first. |
| OUTSIDE_GEOFENCE | 422 | إنت برة حدود الصيدلية ({distance} متر من {branch}). | You're outside the pharmacy area ({distance} m from {branch}). |
| LOW_ACCURACY | 422 | مش قادرين نحدد مكانك بدقة. اطلع قريب من الباب أو شغّل الواي فاي وجرب تاني. | We can't get an accurate location. Move near the door or turn on Wi-Fi and retry. |
| MOCK_LOCATION | 422 | فيه برنامج بيغيّر موقع الموبايل. اقفله وجرب تاني. | A location-changing app is active. Turn it off and retry. |
| SESSION_ALREADY_OPEN | 409 | إنت مسجل حضور بالفعل. | You're already checked in. |
| BRANCH_NOT_ASSIGNED | 403 | الفرع ده مش من فروعك. | This branch isn't assigned to you. |
| BRANCH_INACTIVE | 409 | الفرع ده متوقف. | This branch is inactive. |
| NO_INTERNET_CHECKIN | — (client) | لازم إنترنت علشان تسجل حضور. | Internet is required to check in. |
| REQUEST_OVERLAP | 409 | عندك طلب في نفس الوقت ده. | You already have a request at this time. |
| REQUEST_ALREADY_DECIDED | 409 | الطلب ده اتاخد فيه قرار قبل كده. | This request has already been decided. |
| REQUEST_INVALID_WINDOW | 422 | وقت الطلب مش مظبوط. | The request time is invalid. |
| FORBIDDEN | 403 | مش مسموحلك تعمل ده. | You're not allowed to do this. |
| NOT_FOUND | 404 | مش لاقيين البيانات دي. | Not found. |
| UPDATE_REQUIRED | 426 | فيه نسخة جديدة لازم تحدّث التطبيق. | Please update the app. |
| SERVER_ERROR | 500 | حصلت مشكلة عندنا. جرب تاني كمان شوية. | Something went wrong. Please try again shortly. |

## Appendix B — SRS Quality Self-Check (Web Study Framework V2, sections 1–14)

| # | Criterion | How this SRS addresses it |
|---|---|---|
| 1 | Completeness | Scope, users, FRs per module, NFRs, data, interfaces, edge cases, out-of-scope list |
| 2 | Clarity | Defined terms (§1.4), exact UI copy, algorithms in pseudocode (§6) |
| 3 | Correctness | Rules derived from the client brief. Open points isolated in §19. |
| 4 | Verifiability | Every FR has acceptance criteria; NFRs have numeric targets and methods |
| 5 | Atomicity | One behaviour per FR/AC, with unique IDs |
| 6 | Traceability | §17 matrix: goals → requirements → screens → tests |
| 7 | Prioritisation | MoSCoW on every requirement |
| 8 | Sign-off | §0.2 table + §20 change control |
| 9 | Modifiability | [CONFIG] parameters, numbered sections, change log |
| 10 | NFRs | §12 performance, battery, reliability, usability, compatibility, maintainability |
| 11 | Security | §13.1 SEC-001..012 |
| 12 | Regulatory | §13.3 PDPL, Play, App Store |
| 13 | Interfaces and data | §10 API, §11 schema |
| 14 | Constraints | §2.5, §2.6 |
