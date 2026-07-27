# PHÂN TÍCH HỆ THỐNG — Project Review Scheduling System (PRS)

**Dự án:** PRN232 — Project Review Scheduling System  
**Phiên bản:** 1.0  
**Ngày:** 25/07/2026

> 📄 **Mô tả hệ thống bằng văn bản** (logic Context Diagram, Actors, External Systems, Use Case — không diagram):  
> [`PRS_System_Description.md`](./PRS_System_Description.md)

---

## 1.1 Mô tả tổng quan hệ thống

### Giới thiệu

**Project Review Scheduling System (PRS)** là hệ thống web hỗ trợ quản lý và sắp xếp lịch bảo vệ / review dự án trong môi trường giáo dục đại học. Hệ thống tập trung hóa toàn bộ quy trình từ khâu tạo đợt review, thu thập khả dụng của giảng viên và nhóm sinh viên, xếp lịch tự động theo ràng buộc, gán phòng, công bố lịch, thu feedback đến báo cáo thống kê — nhằm giảm xung đột lịch và tăng tính công bằng, minh bạch.

Hệ thống được xây dựng theo kiến trúc **microservices**: REST API (ASP.NET Core 8), gRPC Report Service, Notification Service, frontend Next.js 14, kết nối qua Redis message broker và hai cơ sở dữ liệu SQL Server độc lập.

### Hệ thống phục vụ ai?

| Đối tượng | Mô tả |
|---|---|
| **Moderator** | Cán bộ / giảng viên phụ trách quản lý đợt review: tạo round, slot, mời giảng viên, cấu hình tham số, sinh lịch, gán phòng, publish và xem báo cáo. |
| **Lecturer** | Giảng viên tham gia hội đồng review: phản hồi lời mời, đăng ký khả dụng, xem lịch được phân công, gửi nhận xét và đánh dấu hoàn thành buổi review. |
| **Student / Group Leader** | Đại diện nhóm sinh viên (group leader): đăng ký khả dụng của nhóm, xem lịch review được phân công và kết quả/nhận xét sau buổi bảo vệ. |

### Phạm vi hệ thống

Hệ thống bao phủ các chức năng cốt lõi theo SRS:

1. **Quản lý đợt review (Review Round)** — tạo, cập nhật trạng thái (Draft → Registration Open → Scheduling → Published → Completed).
2. **Quản lý slot review** — định nghĩa ngày, giờ, số nhóm tối đa và số giảng viên bắt buộc mỗi slot.
3. **Mời giảng viên** — chỉ giảng viên được mời mới có thể đăng ký khả dụng và được xếp lịch.
4. **Đăng ký khả dụng** — giảng viên và nhóm sinh viên khai báo các slot có thể tham gia.
5. **Xếp lịch tự động** — thuật toán greedy tuân thủ 7 ràng buộc (SC-01 → SC-07) và tối ưu compatibility, cân bằng workload.
6. **Chỉnh sửa lịch thủ công** — reassign nhóm/giảng viên, chuyển slot.
7. **Quản lý & gán phòng** — tạo phòng, gán vào lịch review.
8. **Công bố lịch** — publish và gửi thông báo email qua Notification Service.
9. **Feedback & hoàn thành review** — giảng viên ghi nhận xét, đánh dấu buổi review hoàn tất.
10. **Báo cáo & thống kê** — utilization, success rate, workload qua REST API và gRPC.

**Ngoài phạm vi hiện tại:** đồng bộ calendar, export PDF/Excel, AI optimization, đa campus (SRS Future Enhancements).

---

## 1.2 Context Diagram

Hệ thống PRS nằm ở trung tâm, tương tác với 3 actor người dùng qua giao diện web và 4 hệ thống bên ngoài qua các giao thức tương ứng.

```mermaid
flowchart TB
    subgraph Actors["Actors (Người dùng)"]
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

    style PRS fill:#003087,color:#fff
    style NOTIF_SVC fill:#E87722,color:#fff
```

**Luồng dữ liệu chính:**
- Actor ↔ PRS: thao tác nghiệp vụ qua trình duyệt (Frontend → REST API).
- PRS ↔ SQL Server :1433: lưu trữ dữ liệu nghiệp vụ chính.
- PRS → Redis: publish sự kiện (`schedule:generated`, `schedule:published`, `schedule:reminder`, `schedule:completed`).
- Notification Service ← Redis: subscribe, gửi email qua SMTP, ghi log vào SQL Server :1434.
- PRS → gRPC Service: truy vấn báo cáo workload, utilization, scheduling status.

---

## 1.3 Danh sách Actors

| Actor | Vai trò | Tương tác qua |
|---|---|---|
| **Moderator** | Quản lý toàn bộ vòng đời đợt review: tạo round/slot, mời giảng viên, cấu hình compatibility score, sinh lịch tự động, chỉnh sửa thủ công, gán phòng, publish lịch, xem báo cáo thống kê. | Web UI (Next.js) → REST API `:8080` — JWT Bearer, role `Moderator` |
| **Lecturer** | Tham gia hội đồng review: phản hồi lời mời, đăng ký khả dụng, xem lịch phân công, gửi feedback (comments, recommendations, notes), đánh dấu buổi review hoàn thành. | Web UI (Next.js) → REST API `:8080` — JWT Bearer, role `Lecturer` |
| **Student / Group Leader** | Đại diện nhóm dự án: đăng ký khả dụng của nhóm cho các slot, xem lịch review được phân công và kết quả/nhận xét sau buổi bảo vệ. | Web UI (Next.js) → REST API `:8080` — JWT Bearer, role `Student` |

---

## 1.4 Danh sách External Systems

| System | Mục đích | Protocol |
|---|---|---|
| **SQL Server :1433** (Main DB) | Lưu trữ dữ liệu nghiệp vụ chính: users, lecturers, groups, review rounds, slots, availability, schedules, rooms, feedback. Database: `ProjectReviewSchedulingDb`. | **TDS/TCP** (port 1433) — EF Core 8, ASP.NET Core Identity |
| **SQL Server :1434** (Notification DB) | Lưu trữ audit log email/notification: channel, recipient, subject, status (Sent/Failed/Skipped). Database: `NotificationDb`. Tách biệt theo mô hình database-per-service. | **TDS/TCP** (host port 1434) — EF Core 8 |
| **Redis :6379** | Message broker pub/sub giữa API và Notification Service. Channels: `schedule:generated`, `schedule:published`, `schedule:reminder`, `schedule:completed`. | **Redis Protocol** (RESP, port 6379) — StackExchange.Redis |
| **SMTP Server** | Gửi email thông báo khi publish lịch và nhắc lịch review (24h trước). Dev mode: log-only khi chưa cấu hình Host. | **SMTP/TLS** (port 587, SSL) — `System.Net.Mail.SmtpClient` |
| **gRPC Report Service :5200** | Microservice đọc main DB, cung cấp báo cáo: round report, lecturer workload, scheduling status. API gọi qua gRPC client. | **HTTP/2 gRPC** (port 5200) — Protocol Buffers |

---

## 1.5 Use Case Diagram

### Moderator — 7 Use Cases

| # | Use Case | Mô tả ngắn | FR/SRS |
|---|---|---|---|
| UC-M1 | **Quản lý Review Round** | Tạo, xem, cập nhật trạng thái đợt review | FR-01 |
| UC-M2 | **Quản lý Review Slot** | Tạo slot (ngày, giờ, max groups, required lecturers) | FR-02 |
| UC-M3 | **Mời Lecturer** | Gửi lời mời giảng viên tham gia đợt review | FR-03 |
| UC-M4 | **Cấu hình Compatibility Score** | Thiết lập điểm tương thích cặp giảng viên | SO-01 |
| UC-M5 | **Sinh lịch tự động** | Generate schedule theo availability và ràng buộc | FR-06 |
| UC-M6 | **Chỉnh sửa lịch & Gán phòng** | Reassign group/lecturer, assign room | FR-07, FR-08, FR-09 |
| UC-M7 | **Publish lịch & Xem báo cáo** | Công bố lịch, xem report REST/gRPC | FR-10, FR-13 |

### Lecturer — 5 Use Cases

| # | Use Case | Mô tả ngắn | FR/SRS |
|---|---|---|---|
| UC-L1 | **Phản hồi lời mời** | Accept / Decline invitation | FR-03 |
| UC-L2 | **Đăng ký Availability** | Chọn các slot có thể tham gia review | FR-04 |
| UC-L3 | **Xem lịch được phân công** | Xem schedule đã publish (qua notification / hệ thống) | FR-10 |
| UC-L4 | **Gửi Review Feedback** | Ghi comments, recommendations, evaluation notes | FR-11 |
| UC-L5 | **Đánh dấu hoàn thành** | Mark review session as completed | FR-12 |

### Student / Group Leader — 2 Use Cases

| # | Use Case | Mô tả ngắn | FR/SRS |
|---|---|---|---|
| UC-S1 | **Đăng ký Availability nhóm** | Khai báo slot nhóm có thể tham gia review | FR-05 |
| UC-S2 | **Xem lịch & Kết quả review** | Xem lịch được phân công và feedback sau buổi review | FR-10, FR-11 |

### Use Case Diagram (Mermaid)

```mermaid
flowchart LR
    subgraph MOD_UC["Moderator"]
        direction TB
        m1["UC-M1: Quản lý Review Round"]
        m2["UC-M2: Quản lý Review Slot"]
        m3["UC-M3: Mời Lecturer"]
        m4["UC-M4: Cấu hình Compatibility"]
        m5["UC-M5: Sinh lịch tự động"]
        m6["UC-M6: Chỉnh sửa lịch & Gán phòng"]
        m7["UC-M7: Publish & Báo cáo"]
    end

    subgraph LEC_UC["Lecturer"]
        direction TB
        l1["UC-L1: Phản hồi lời mời"]
        l2["UC-L2: Đăng ký Availability"]
        l3["UC-L3: Xem lịch phân công"]
        l4["UC-L4: Gửi Feedback"]
        l5["UC-L5: Đánh dấu hoàn thành"]
    end

    subgraph STU_UC["Student / Group Leader"]
        direction TB
        s1["UC-S1: Đăng ký Availability nhóm"]
        s2["UC-S2: Xem lịch & Kết quả"]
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
            UC1[Quản lý Review Round]
            UC2[Quản lý Review Slot]
            UC3[Mời Lecturer]
            UC4[Cấu hình Compatibility Score]
            UC5[Sinh lịch tự động]
            UC6[Chỉnh sửa lịch & Gán phòng]
            UC7[Publish lịch & Xem báo cáo]
        end

        subgraph LecturerUCs[" "]
            UC8[Phản hồi lời mời]
            UC9[Đăng ký Availability]
            UC10[Xem lịch được phân công]
            UC11[Gửi Review Feedback]
            UC12[Đánh dấu hoàn thành]
        end

        subgraph StudentUCs[" "]
            UC13[Đăng ký Availability nhóm]
            UC14[Xem lịch & Kết quả review]
        end
    end

    MOD --- UC1 & UC2 & UC3 & UC4 & UC5 & UC6 & UC7
    LEC --- UC8 & UC9 & UC10 & UC11 & UC12
    STU --- UC13 & UC14
```

---

## Minh chứng — Screenshot giao diện

> **Hướng dẫn chụp màn hình:** Chạy hệ thống và truy cập các URL bên dưới. Lưu ảnh vào thư mục `docs/images/`.

### Cách chạy nhanh

```powershell
# Terminal 1 — Backend (từ thư mục ProjectReviewScheduling)
cd E:\FPTU\semester8\PRN232\SchedulingProject\ProjectReviewScheduling
docker compose up -d

# Terminal 2 — Frontend
cd E:\FPTU\semester8\PRN232\SchedulingProject\ProjectReviewScheduling-FE
npm install
npm run dev
```

Truy cập: **http://localhost:3000/login**

### Demo Accounts (3 roles)

| Role | Email | Password |
|---|---|---|
| Moderator | `moderator@university.edu` | `Moderator@123` |
| Lecturer | `lecturer1@university.edu` | `Lecturer@123` |
| Student | `student01@university.edu` | `Student@123` |

---

### Screenshot 1 — Login Page (3 roles)

**Yêu cầu:** Trang login hiển thị form đăng nhập và phần **Demo Accounts** với 3 role.

**URL:** `http://localhost:3000/login`

**Nội dung cần thể hiện:**
- Banner FPT University – Academic Portal
- Form Email / Password / Sign In
- Divider "Demo Accounts" với 3 dòng: Moderator, Lecturer, Student (email + password)

![Login Page — 3 Demo Roles](./images/login-page.png)

---

### Screenshot 2 — Dashboard

**Yêu cầu:** Dashboard sau khi đăng nhập, hiển thị welcome message kèm role.

**URL:** `http://localhost:3000/dashboard`

**Nội dung cần thể hiện:**
- Welcome: `Welcome back, {FullName} [{Role}]`
- Thống kê: Total Rounds, Registration Open, Scheduling, Published, Completed
- Bảng Recent Review Rounds
- System Components: REST API, Redis, gRPC, Background Job

![Dashboard — Overview](./images/dashboard.png)

---

## Phụ lục — Kiến trúc triển khai

| Service | Port | Công nghệ |
|---|---|---|
| Frontend | 3000 | Next.js 14, Ant Design |
| REST API | 8080 | ASP.NET Core 8 |
| gRPC Report Service | 5200 | ASP.NET Core gRPC |
| Notification Service | 5300 | ASP.NET Core 8 |
| SQL Server (Main) | 1433 | MSSQL 2022 |
| SQL Server (Notification) | 1434 | MSSQL 2022 |
| Redis | 6379 | Redis 7 |
