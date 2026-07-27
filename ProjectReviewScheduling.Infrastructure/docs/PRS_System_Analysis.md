# SYSTEM ANALYSIS — Project Review Scheduling System (PRS)

**Project:** PRN232 — Project Review Scheduling System  
**Version:** 1.0  
**Date:** July 25, 2026

> 📄 **Narrative system description** (Context Diagram logic, Actors, External Systems, Use Cases — text only):  
> [`PRS_System_Description.md`](./PRS_System_Description.md)

---

## 1.1 System Overview

### Introduction

**Project Review Scheduling System (PRS)** is a web-based system that supports the management and scheduling of project review / defense sessions in a university environment. It centralizes the entire workflow—from creating review rounds, collecting lecturer and student group availability, automatic constraint-based scheduling, room assignment, schedule publication, feedback collection, to statistical reporting—aiming to reduce scheduling conflicts and improve fairness and transparency.

The system is built using a **microservices** architecture: REST API (ASP.NET Core 8), gRPC Report Service, Notification Service, Next.js 14 frontend, connected via a Redis message broker and two independent SQL Server databases.

### Who does the system serve?

| Stakeholder | Description |
|---|---|
| **Moderator** | Staff / faculty responsible for managing review rounds: creating rounds and slots, inviting lecturers, configuring parameters, generating schedules, assigning rooms, publishing, and viewing reports. |
| **Lecturer** | Faculty member on the review panel: responding to invitations, registering availability, viewing assigned schedules, submitting comments, and marking review sessions as completed. |
| **Student / Group Leader** | Student group representative (group leader): registering group availability, viewing assigned review schedules, and viewing results/comments after the defense. |

### System Scope

The system covers core functions defined in the SRS:

1. **Review Round Management** — create and update status (Draft → Registration Open → Scheduling → Published → Completed).
2. **Review Slot Management** — define date, time, maximum groups per slot, and required lecturers per slot.
3. **Lecturer Invitation** — only invited lecturers can register availability and be scheduled.
4. **Availability Registration** — lecturers and student groups declare slots they can attend.
5. **Automatic Scheduling** — greedy algorithm enforcing 7 constraints (SC-01 → SC-07) and optimizing compatibility and workload balance.
6. **Manual Schedule Adjustment** — reassign groups/lecturers, move to another slot.
7. **Room Management & Assignment** — create rooms and assign them to review schedules.
8. **Schedule Publication** — publish schedules and send email notifications via Notification Service.
9. **Review Feedback & Completion** — lecturers submit comments and mark sessions as completed.
10. **Reporting & Statistics** — utilization, success rate, workload via REST API and gRPC.

**Out of current scope:** calendar sync, PDF/Excel export, AI optimization, multi-campus support (SRS Future Enhancements).

---

## 1.2 Context Diagram

PRS sits at the center of the diagram, interacting with 3 user actors via the web interface and with external systems through their respective protocols.

```mermaid
flowchart TB
    subgraph Actors["Actors (Users)"]
        MOD["👤 Moderator"]
        LEC["👤 Lecturer"]
        STU["👤 Student / Group Leader"]
    end

    PRS["🏛️ Project Review Scheduling System\n(PRS)\n\n• REST API :8080\n• Next.js Frontend :3000\n• gRPC Client\n• Redis Publisher"]

    subgraph External["External Systems"]
        SQL_MAIN[("SQL Server :1433\nProjectReviewSchedulingDb\n(Main DB)")]
        SQL_NOTIF[("SQL Server :1434\nNotificationDb\n(Notification DB)")]
        REDIS["Redis :6379\n(Message Broker)"]
        SMTP["SMTP Server :587\n(Email)"]
        GRPC["gRPC Report Service :5200"]
    end

    MOD -->|"HTTPS / Web UI\n(REST API)"| PRS
    LEC -->|"HTTPS / Web UI\n(REST API)"| PRS
    STU -->|"HTTPS / Web UI\n(REST API)"| PRS

    PRS <-->|"TDS / TCP\n(EF Core)"| SQL_MAIN
    PRS -->|"Redis Protocol\n(Pub/Sub events)"| REDIS
    PRS -->|"HTTP/2 gRPC"| GRPC
    GRPC <-->|"TDS / TCP\n(Read-only)"| SQL_MAIN

    REDIS -->|"Redis Protocol\n(Subscribe)"| NOTIF_SVC
    NOTIF_SVC["Notification Service :5300"] -->|"SMTP / TLS"| SMTP
    NOTIF_SVC <-->|"TDS / TCP\n(EF Core)"| SQL_NOTIF

    style PRS fill:#2e7d32,color:#fff
    style NOTIF_SVC fill:#E87722,color:#fff
```

**Main data flows:**
- Actor ↔ PRS: business operations via browser (Frontend → REST API).
- PRS ↔ SQL Server :1433: stores core business data.
- PRS → Redis: publishes events (`schedule:generated`, `schedule:published`, `schedule:reminder`, `schedule:completed`).
- Notification Service ← Redis: subscribes, sends email via SMTP, writes logs to SQL Server :1434.
- PRS → gRPC Service: queries workload, utilization, and scheduling status reports.

---

## 1.3 Actor List

| Actor | Role | Interaction |
|---|---|---|
| **Moderator** | Manages the full review round lifecycle: create rounds/slots, invite lecturers, configure compatibility scores, auto-generate schedules, manual adjustments, assign rooms, publish schedules, view statistical reports. | Web UI (Next.js) → REST API `:8080` — JWT Bearer, role `Moderator` |
| **Lecturer** | Participates in review panels: respond to invitations, register availability, view assigned schedules, submit feedback (comments, recommendations, notes), mark review sessions as completed. | Web UI (Next.js) → REST API `:8080` — JWT Bearer, role `Lecturer` |
| **Student / Group Leader** | Project group representative: register group availability for slots, view assigned review schedules and results/comments after the defense. | Web UI (Next.js) → REST API `:8080` — JWT Bearer, role `Student` |

---

## 1.4 External Systems List

| System | Purpose | Protocol |
|---|---|---|
| **SQL Server :1433** (Main DB) | Stores core business data: users, lecturers, groups, review rounds, slots, availability, schedules, rooms, feedback. Database: `ProjectReviewSchedulingDb`. | **TDS/TCP** (port 1433) — EF Core 8, ASP.NET Core Identity |
| **SQL Server :1434** (Notification DB) | Stores email/notification audit logs: channel, recipient, subject, status (Sent/Failed/Skipped). Database: `NotificationDb`. Separated per database-per-service pattern. | **TDS/TCP** (host port 1434) — EF Core 8 |
| **Redis :6379** | Pub/sub message broker between API and Notification Service. Channels: `schedule:generated`, `schedule:published`, `schedule:reminder`, `schedule:completed`. | **Redis Protocol** (RESP, port 6379) — StackExchange.Redis |
| **SMTP Server** | Sends notification emails on schedule publish and review reminders (24h before). Dev mode: log-only when Host is not configured. | **SMTP/TLS** (port 587, SSL) — `System.Net.Mail.SmtpClient` |
| **gRPC Report Service :5200** | Microservice reading main DB, providing reports: round report, lecturer workload, scheduling status. Called by API via gRPC client. | **HTTP/2 gRPC** (port 5200) — Protocol Buffers |

---

## 1.5 Use Case Diagram

### Moderator — 7 Use Cases

| # | Use Case | Brief Description | FR/SRS |
|---|---|---|---|
| UC-M1 | **Manage Review Round** | Create, view, update review round status | FR-01 |
| UC-M2 | **Manage Review Slot** | Create slots (date, time, max groups, required lecturers) | FR-02 |
| UC-M3 | **Invite Lecturer** | Send invitations for lecturers to join a review round | FR-03 |
| UC-M4 | **Configure Compatibility Score** | Set compatibility scores for lecturer pairs | SO-01 |
| UC-M5 | **Auto-generate Schedule** | Generate schedule based on availability and constraints | FR-06 |
| UC-M6 | **Adjust Schedule & Assign Room** | Reassign group/lecturer, assign room | FR-07, FR-08, FR-09 |
| UC-M7 | **Publish Schedule & View Reports** | Publish schedule, view REST/gRPC reports | FR-10, FR-13 |

### Lecturer — 5 Use Cases

| # | Use Case | Brief Description | FR/SRS |
|---|---|---|---|
| UC-L1 | **Respond to Invitation** | Accept / Decline invitation | FR-03 |
| UC-L2 | **Register Availability** | Select slots available for review participation | FR-04 |
| UC-L3 | **View Assigned Schedule** | View published schedule (via notification / system) | FR-10 |
| UC-L4 | **Submit Review Feedback** | Record comments, recommendations, evaluation notes | FR-11 |
| UC-L5 | **Mark as Completed** | Mark review session as completed | FR-12 |

### Student / Group Leader — 2 Use Cases

| # | Use Case | Brief Description | FR/SRS |
|---|---|---|---|
| UC-S1 | **Register Group Availability** | Declare slots the group can attend for review | FR-05 |
| UC-S2 | **View Schedule & Review Results** | View assigned schedule and post-review feedback | FR-10, FR-11 |

### Use Case Diagram (Mermaid)

```mermaid
flowchart LR
    subgraph MOD_UC["Moderator"]
        direction TB
        m1["UC-M1: Manage Review Round"]
        m2["UC-M2: Manage Review Slot"]
        m3["UC-M3: Invite Lecturer"]
        m4["UC-M4: Configure Compatibility"]
        m5["UC-M5: Auto-generate Schedule"]
        m6["UC-M6: Adjust Schedule & Assign Room"]
        m7["UC-M7: Publish & Reports"]
    end

    subgraph LEC_UC["Lecturer"]
        direction TB
        l1["UC-L1: Respond to Invitation"]
        l2["UC-L2: Register Availability"]
        l3["UC-L3: View Assigned Schedule"]
        l4["UC-L4: Submit Feedback"]
        l5["UC-L5: Mark as Completed"]
    end

    subgraph STU_UC["Student / Group Leader"]
        direction TB
        s1["UC-S1: Register Group Availability"]
        s2["UC-S2: View Schedule & Results"]
    end

    MOD(("Moderator")) --> m1 & m2 & m3 & m4 & m5 & m6 & m7
    LEC(("Lecturer")) --> l1 & l2 & l3 & l4 & l5
    STU(("Student")) --> s1 & s2

    PRS_SYS["PRS System"]

    m1 & m2 & m3 & m4 & m5 & m6 & m7 --> PRS_SYS
    l1 & l2 & l3 & l4 & l5 --> PRS_SYS
    s1 & s2 --> PRS_SYS
```

### Use Case Diagram (UML-style)

```mermaid
graph TB
    MOD((Moderator))
    LEC((Lecturer))
    STU((Student))

    subgraph PRS["Project Review Scheduling System"]
        direction TB

        subgraph ModeratorUCs[" "]
            UC1[Manage Review Round]
            UC2[Manage Review Slot]
            UC3[Invite Lecturer]
            UC4[Configure Compatibility Score]
            UC5[Auto-generate Schedule]
            UC6[Adjust Schedule & Assign Room]
            UC7[Publish Schedule & View Reports]
        end

        subgraph LecturerUCs[" "]
            UC8[Respond to Invitation]
            UC9[Register Availability]
            UC10[View Assigned Schedule]
            UC11[Submit Review Feedback]
            UC12[Mark as Completed]
        end

        subgraph StudentUCs[" "]
            UC13[Register Group Availability]
            UC14[View Schedule & Review Results]
        end
    end

    MOD --- UC1 & UC2 & UC3 & UC4 & UC5 & UC6 & UC7
    LEC --- UC8 & UC9 & UC10 & UC11 & UC12
    STU --- UC13 & UC14
```

---

## Evidence — UI Screenshots

> **Screenshot guide:** Run the system and visit the URLs below. Save images to `ProjectReviewScheduling.Infrastructure/Docs/images/`.

### Quick Start

```powershell
# Terminal 1 — Backend (from ProjectReviewScheduling folder)
cd E:\FPTU\semester8\PRN232\SchedulingProject\ProjectReviewScheduling
docker compose up -d

# Terminal 2 — Frontend
cd E:\FPTU\semester8\PRN232\SchedulingProject\ProjectReviewScheduling-FE
npm install
npm run dev
```

Visit: **http://localhost:3000/login**

### Demo Accounts (10 per role)

| Role | Email | Password |
|---|---|---|
| Moderator | `moderator@university.edu` (also `moderator02@` … `moderator10@`) | `Moderator@123` |
| Lecturer | `lecturer1@university.edu` … `lecturer10@university.edu` | `Lecturer@123` |
| Student | `student01@university.edu` … `student10@university.edu` | `Student@123` |

---

### Screenshot 1 — Login Page (3 roles)

**Requirement:** Login page showing the sign-in form and **Demo Accounts** section with 3 roles.

**URL:** `http://localhost:3000/login`

**Content to capture:**
- FPT University – Academic Portal banner
- Email / Password / Sign In form
- "Demo Accounts" divider with Moderator, Lecturer, Student (email + password)

![Login Page — 3 Demo Roles](./images/login-page.png)

---

### Screenshot 2 — Dashboard

**Requirement:** Dashboard after login, showing welcome message with role.

**URL:** `http://localhost:3000/dashboard`

**Content to capture:**
- Welcome: `Welcome back, {FullName} [{Role}]`
- Stats: Total Rounds, Registration Open, Scheduling, Published, Completed
- Recent Review Rounds table
- System Components: REST API, Redis, gRPC, Background Job

![Dashboard — Overview](./images/dashboard.png)

---

## Appendix — Deployment Architecture

| Service | Port | Technology |
|---|---|---|
| Frontend | 3000 | Next.js 14, Ant Design |
| REST API | 8080 | ASP.NET Core 8 |
| gRPC Report Service | 5200 | ASP.NET Core gRPC |
| Notification Service | 5300 | ASP.NET Core 8 |
| SQL Server (Main) | 1433 | MSSQL 2022 |
| SQL Server (Notification) | 1434 | MSSQL 2022 |
| Redis | 6379 | Redis 7 |
