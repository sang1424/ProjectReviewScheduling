# SYSTEM DESCRIPTION — Project Review Scheduling System (PRS)

**Document type:** Narrative system description  
**Project:** PRN232 — Project Review Scheduling System  
**Version:** 1.0  
**Updated:** July 27, 2026

> This document describes PRS operation logic, actors, external systems, and use cases **in prose**, for reading and presentation.  
> Companion file with detailed diagrams: [`PRS_System_Analysis.md`](./PRS_System_Analysis.md)

---

## 1. System Overview

**Project Review Scheduling System (PRS)** is a web platform that helps universities manage and schedule project review / defense sessions each semester. Instead of manual spreadsheet scheduling, PRS centralizes the entire workflow: creating review rounds, collecting availability, automatic scheduling, room assignment, schedule publication, feedback collection, and report generation.

The system serves **three user groups** (Moderator, Lecturer, Student/Group Leader) through a Next.js web interface. The backend consists of a REST API for business logic, a reporting microservice (gRPC), and a notification microservice — connected via Redis and two independent SQL Server databases.

**Design goals:**
- Reduce scheduling conflicts (lecturer time overlap, group overlap, supervisor reviewing own group).
- Improve fairness (scheduling based on registered availability).
- Decouple services for scalability (email and reporting do not slow down the main API).

---

## 2. Context Diagram Logic

The Context Diagram shows **PRS at the center** — the system boundary — and its interactions with the outside world, without diving into internal module code.

### 2.1. What is PRS in the diagram?

PRS (the central box) represents **all software developed by the team**, including:

| Component | Role |
|---|---|
| **Frontend (Next.js, port 3000)** | User interface — forms, tables, dashboard |
| **REST API (ASP.NET Core, port 8080)** | Business logic, JWT authentication, Main DB read/write |
| **gRPC Client** | Calls Report Service when statistics are needed |
| **Redis Publisher** | Publishes events for Notification Service |

Users **only interact directly with PRS** via the browser. They do not call Redis, SMTP, or gRPC directly.

### 2.2. Flow 1 — Actor ↔ PRS (synchronous, core business)

**Participants:** Moderator, Lecturer, Student/Group Leader.

**How it works:**
1. User opens the browser and accesses the Frontend.
2. Login → Frontend calls `POST /api/auth/login` → API returns JWT.
3. All subsequent actions (create round, register availability, publish schedule…) send REST requests with the token.
4. API processes, reads/writes the database, returns JSON.
5. Frontend updates the UI.

**Characteristic:** **Direct request–response** flow. Users see results immediately (success / error).

**Example:** Moderator creates a Review Round → API saves to Main DB → returns updated round list → Frontend displays the table.

### 2.3. Flow 2 — PRS ↔ SQL Server :1433 (Main Database)

**Purpose:** Store **all core business data**.

**Database:** `ProjectReviewSchedulingDb`  
**Protocol:** TDS/TCP via EF Core 8  
**Port:** 1433

**Stored data:** users, lecturers, students, project groups, review rounds, review slots, availability, schedules, rooms, feedback, lecturer preferences…

Main DB is the **single source of truth** — all business decisions (who reviews whom, when, and where) come from here.

### 2.4. Flow 3 — PRS → Redis → Notification Service (asynchronous)

**Purpose:** Handle **email and notifications** without **blocking** API responses.

**Mechanism:**
1. When an important event occurs, the REST API **publishes a message** to Redis (port 6379).
2. Notification Service (port 5300) **subscribes** to the corresponding channels.
3. On event receipt → send email via SMTP → write log to Notification DB (:1434).

**Redis channels:**

| Channel | When triggered |
|---|---|
| `schedule:generated` | Moderator finishes auto-generating a schedule |
| `schedule:published` | Moderator publishes the review schedule |
| `schedule:reminder` | Background job sends reminder (24h before review) |
| `schedule:completed` | Lecturer marks review session as completed |

**End-to-end example — Publish schedule:**
1. Moderator clicks Publish on the web.
2. API updates `IsPublished = true` on Main DB.
3. API publishes `schedule:published` event with lecturer + group leader list to Redis.
4. API returns **200 OK immediately** — Moderator sees success.
5. Notification Service (background) receives the event, sends "[Published] Review schedule for…" email, logs Sent/Failed to DB :1434.

**Architectural benefit:** Fast API response; email can retry independently; Notification Service can restart without affecting core PRS.

### 2.5. Flow 4 — PRS → gRPC Report Service → Main DB (reporting)

**Purpose:** Offload **heavy statistical queries** from the REST API.

**Protocol:** HTTP/2 gRPC (port 5200)

**Flow:**
1. Moderator opens the Reports page on the Frontend.
2. Frontend calls REST API → API calls gRPC client.
3. gRPC Report Service reads **read-only** from Main DB (:1433).
4. Returns: utilization, success rate, lecturer workload, scheduling status.

**Benefit:** Lighter REST API; Report Service scales independently as data grows.

### 2.6. Context Diagram summary in words

> Three user roles interact with PRS via the web. PRS stores core data on SQL `:1433`. For reporting, PRS calls gRPC Service `:5200` reading the same DB. For email, PRS publishes events to Redis `:6379`; Notification Service `:5300` receives events, sends via SMTP `:587`, and logs to SQL `:1434`. PRS does **not** talk directly to SMTP or the Notification DB.

---

## 3. Actor List

An actor is an **external user** interacting with the system. PRS has exactly **3 actors**, mapped 1:1 to three roles in ASP.NET Core Identity.

### 3.1. Moderator

**Role:** Administrator / staff responsible for review rounds.

**Main responsibilities:**
- Create and manage Review Rounds (Draft → Registration Open → Scheduling → Published → Completed).
- Create Review Slots (date, time, max groups, required lecturers).
- Invite lecturers to participate in a review round.
- Configure compatibility scores between lecturer pairs.
- Auto-generate schedules and manually adjust when needed.
- Assign rooms, publish schedules, view statistical reports.

**Interaction:** Web UI (Next.js) → REST API port 8080, JWT authentication, role `Moderator`.

**Related FE pages:** Review Rounds, Schedules, Lecturers, Rooms, Reports, gRPC Reports.

---

### 3.2. Lecturer

**Role:** Faculty member on the project review panel.

**Main responsibilities:**
- Respond to participation invitations (Accept / Decline).
- Register available review slots.
- View assigned schedule after publication.
- Submit feedback: comments, recommendations, evaluation notes.
- Mark review session as completed.

**Interaction:** Web UI → REST API port 8080, JWT, role `Lecturer`.

**Business constraints:** Only lecturers **invited and accepted** can register availability. Cannot review groups they supervise (SC-01).

**Related FE pages:** Lecturers (respond invitation), Availability, Feedback.

---

### 3.3. Student / Group Leader

**Role:** Student group representative (group leader) — each group has exactly one leader.

**Main responsibilities:**
- Register **group** availability for review slots.
- View review schedule after publication.
- View results / comments after the defense.

**Interaction:** Web UI → REST API port 8080, JWT, role `Student`.

**Related FE pages:** Availability (group), Groups, Schedules (view).

---

### 3.4. Actor summary table

| Actor | Summary | Interaction | JWT Role |
|---|---|---|---|
| Moderator | Manages full review round lifecycle and scheduling | HTTPS → Frontend → REST API :8080 | `Moderator` |
| Lecturer | Panel participation, feedback, mark completion | HTTPS → Frontend → REST API :8080 | `Lecturer` |
| Student / Group Leader | Register group availability, view schedule & results | HTTPS → Frontend → REST API :8080 | `Student` |

---

## 4. External Systems List

An External System is **outside the PRS boundary** — PRS depends on it but does not own its source code (except team-built services like gRPC / Notification).

### 4.1. SQL Server :1433 — Main Database

| Attribute | Value |
|---|---|
| **Purpose** | Core business data storage |
| **Database** | `ProjectReviewSchedulingDb` |
| **Protocol** | TDS/TCP, port 1433 |
| **Technology** | EF Core 8, ASP.NET Core Identity |
| **Used by** | REST API (read/write), gRPC Report Service (read-only) |

**Representative data:** ApplicationUser, Lecturer, Student, ProjectGroup, ReviewRound, ReviewSlot, LecturerAvailability, GroupAvailability, ReviewSchedule, Room, ReviewFeedback, LecturerPreference.

---

### 4.2. SQL Server :1434 — Notification Database

| Attribute | Value |
|---|---|
| **Purpose** | Email / notification audit log |
| **Database** | `NotificationDb` |
| **Protocol** | TDS/TCP, host port 1434 |
| **Technology** | EF Core 8 |
| **Used by** | Notification Service (read/write) |

**Representative data:** NotificationLog (channel, recipient, subject, status Sent/Failed/Skipped, payload, timestamp).

**Why separate DB:** **Database-per-service** pattern — Notification Service owns its data, no shared schema with Main DB.

---

### 4.3. Redis :6379 — Message Broker

| Attribute | Value |
|---|---|
| **Purpose** | Pub/Sub events between API and Notification Service |
| **Protocol** | Redis Protocol (RESP), port 6379 |
| **Technology** | StackExchange.Redis |
| **Publisher** | REST API (SchedulingService, ScheduleCommandHandlers, Background Job) |
| **Subscriber** | Notification Service |

**Channels:** `schedule:generated`, `schedule:published`, `schedule:reminder`, `schedule:completed`.

---

### 4.4. SMTP Server — Email

| Attribute | Value |
|---|---|
| **Purpose** | Send emails on schedule publish and review reminders |
| **Protocol** | SMTP/TLS, port 587 (SSL) |
| **Technology** | `System.Net.Mail.SmtpClient` in Notification Service |
| **Dev mode** | If `SmtpSettings:Host` is not configured → log to console only |

**Used by:** Notification Service only — REST API does **not** send email directly.

---

### 4.5. gRPC Report Service :5200

| Attribute | Value |
|---|---|
| **Purpose** | Statistical reports: utilization, workload, scheduling status |
| **Protocol** | HTTP/2 gRPC, port 5200 |
| **Technology** | ASP.NET Core gRPC, Protocol Buffers |
| **Called by** | REST API (gRPC client) — Frontend calls indirectly via REST proxy |

**Main RPCs:** `GetRoundReport`, `GetLecturerWorkload`, `GetSchedulingStatus`.

---

### 4.6. External Systems summary table

| System | Port | Purpose | Protocol | Used by |
|---|---|---|---|---|
| SQL Server (Main) | 1433 | Business data | TDS/TCP | REST API, gRPC Service |
| SQL Server (Notification) | 1434 | Notification log | TDS/TCP | Notification Service |
| Redis | 6379 | Message broker | Redis Pub/Sub | REST API, Notification Service |
| SMTP Server | 587 | Send email | SMTP/TLS | Notification Service |
| gRPC Report Service | 5200 | Statistical reports | HTTP/2 gRPC | REST API (client) |

---

## 5. Use Case Diagram — Description by Role

Use cases describe **functions users perform** on PRS. Total **14 use cases** — Moderator 7, Lecturer 5, Student 2.

### 5.1. Moderator — 7 Use Cases

#### UC-M1: Manage Review Round (FR-01)

Moderator creates a new review round with name, semester, registration open/close dates. Updates status through the lifecycle: Draft → Registration Open → Scheduling → Published → Completed. This initiates the entire scheduling workflow.

#### UC-M2: Manage Review Slot (FR-02)

Within each round, Moderator defines review slots: start/end date and time. Configures `MaxGroupsPerSlot` and `RequiredLecturersPerSlot` per round (e.g., Round 1: max 3 groups, 2 lecturers; Round 3: max 3 groups, 3 lecturers).

#### UC-M3: Invite Lecturer (FR-03)

Moderator sends invitations to lecturers for a review round. Only invited lecturers can register availability and be scheduled. Lecturers respond Accept or Decline.

#### UC-M4: Configure Compatibility Score (SO-01)

Moderator sets compatibility scores (0–10) between lecturer pairs. The scheduling algorithm prioritizes panel combinations with higher total compatibility.

#### UC-M5: Auto-generate Schedule (FR-06)

Moderator triggers schedule generation. The system runs a greedy algorithm enforcing SC-01 → SC-07, optimizing workload (SO-02) and compatibility (SO-01). Result: groups and lecturer panels assigned to each slot.

#### UC-M6: Adjust Schedule & Assign Room (FR-07, FR-08, FR-09)

After generation, Moderator can manually adjust: reassign groups to another slot, swap lecturers in the panel, assign rooms to schedules. Create and manage room list (name, capacity).

#### UC-M7: Publish Schedule & View Reports (FR-10, FR-13)

Moderator publishes the schedule → round status becomes Published, everyone can view the official schedule. System publishes Redis event → email notification. Moderator views reports: total groups, utilization, success rate, lecturer workload — via REST or gRPC.

---

### 5.2. Lecturer — 5 Use Cases

#### UC-L1: Respond to Invitation (FR-03)

Lecturer receives an invitation for a review round, chooses Accept or Decline. Only Accepted status allows availability registration.

#### UC-L2: Register Availability (FR-04)

Lecturer selects review slots they can participate in as panel members. System only assigns lecturers to registered slots (SC-04).

#### UC-L3: View Assigned Schedule (FR-10)

After Moderator publishes, Lecturer views assigned review schedule: date, time, room, groups to review. May receive email notification via Notification Service.

#### UC-L4: Submit Review Feedback (FR-11)

After the review session, Lecturer records comments, recommendations, and evaluation notes for each group.

#### UC-L5: Mark as Completed (FR-12)

Lecturer marks the review session as completed. System publishes `schedule:completed` event to Redis.

---

### 5.3. Student / Group Leader — 2 Use Cases

#### UC-S1: Register Group Availability (FR-05)

Group Leader registers **all slots** the group can attend for review. System only assigns the group to registered slots (SC-05).

#### UC-S2: View Schedule & Review Results (FR-10, FR-11)

After publication, Group Leader views the group's review schedule: date, time, room, lecturer panel. After the review, views feedback from lecturers.

---

### 5.4. Use Case summary table

| ID | Actor | Use Case | SRS |
|---|---|---|---|
| UC-M1 | Moderator | Manage Review Round | FR-01 |
| UC-M2 | Moderator | Manage Review Slot | FR-02 |
| UC-M3 | Moderator | Invite Lecturer | FR-03 |
| UC-M4 | Moderator | Configure Compatibility Score | SO-01 |
| UC-M5 | Moderator | Auto-generate Schedule | FR-06 |
| UC-M6 | Moderator | Adjust Schedule & Assign Room | FR-07, FR-08, FR-09 |
| UC-M7 | Moderator | Publish Schedule & View Reports | FR-10, FR-13 |
| UC-L1 | Lecturer | Respond to Invitation | FR-03 |
| UC-L2 | Lecturer | Register Availability | FR-04 |
| UC-L3 | Lecturer | View Assigned Schedule | FR-10 |
| UC-L4 | Lecturer | Submit Review Feedback | FR-11 |
| UC-L5 | Lecturer | Mark as Completed | FR-12 |
| UC-S1 | Student | Register Group Availability | FR-05 |
| UC-S2 | Student | View Schedule & Review Results | FR-10, FR-11 |

---

### 5.5. Use Case order in the business workflow

Use case sequence for **a typical review round**:

```
1. UC-M1, UC-M2     → Create round + slots
2. UC-M3, UC-L1     → Invite lecturers + accept
3. UC-L2, UC-S1     → Register availability (lecturers + groups)
4. UC-M4            → (Optional) Configure compatibility
5. UC-M5, UC-M6     → Generate + adjust + assign rooms
6. UC-M7            → Publish + reports
7. UC-L3, UC-S2     → View schedule
8. UC-L4, UC-L5     → Feedback + completion
```

---

## 6. Overall Business Process (connecting all parts)

PRS operates in **8 phases** (per SRS §2.1):

| Phase | Primary Actor | Use Case / Technical Flow |
|---|---|---|
| 1. Create Review Round | Moderator | UC-M1, UC-M2 → Main DB |
| 2. Invite Lecturer | Moderator, Lecturer | UC-M3, UC-L1 → Main DB |
| 3. Register Availability | Lecturer, Student | UC-L2, UC-S1 → Main DB |
| 4. Scheduling | Moderator | UC-M4, UC-M5 → SchedulingService → Main DB |
| 5. Room Assignment | Moderator | UC-M6 → Main DB |
| 6. Publish | Moderator | UC-M7 → Main DB + Redis → Notification → SMTP |
| 7. Execute Review | Lecturer | UC-L3, UC-L4, UC-L5 |
| 8. Reporting | Moderator | UC-M7 → gRPC Service → Main DB |

---

## 7. Demo Accounts (seed data)

The system seeds **10 accounts per role** on API startup:

| Role | Email pattern | Password |
|---|---|---|
| Moderator | `moderator@university.edu`, `moderator02@` … `moderator10@university.edu` | `Moderator@123` |
| Lecturer | `lecturer1@` … `lecturer10@university.edu` | `Lecturer@123` |
| Student | `student01@` … `student10@university.edu` | `Student@123` |

---

## 8. Related Documents

| File | Content |
|---|---|
| [`PRS_System_Analysis.md`](./PRS_System_Analysis.md) | Analysis with Mermaid diagrams, tasks 1.1–1.5, screenshot guide |
| `ProjectReviewScheduling/README.md` | Setup guide, backend structure |
| SRS v1.0 | Functional requirements FR-01 → FR-13, constraints SC, optimization SO |

---

*PRS system description document — narrative version for reading and presentation.*
