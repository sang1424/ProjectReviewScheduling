# MÔ TẢ HỆ THỐNG — Project Review Scheduling System (PRS)

**Loại tài liệu:** Mô tả hệ thống bằng văn bản  
**Dự án:** PRN232 — Project Review Scheduling System  
**Phiên bản:** 1.0  
**Cập nhật:** 27/07/2026

> Tài liệu này mô tả logic vận hành, actors, hệ thống bên ngoài và use case của PRS **bằng lời văn**, phục vụ đọc hiểu và thuyết trình.  
> File kèm diagram chi tiết: [`PRS_System_Analysis.md`](./PRS_System_Analysis.md)

---

## 1. Tổng quan hệ thống

**Project Review Scheduling System (PRS)** là nền tảng web giúp trường đại học quản lý và sắp xếp lịch bảo vệ / review dự án theo từng học kỳ. Thay vì xếp lịch thủ công bằng bảng tính, PRS tập trung toàn bộ quy trình vào một hệ thống: tạo đợt review, thu khả dụng, xếp lịch tự động, gán phòng, công bố lịch, thu feedback và xuất báo cáo.

Hệ thống phục vụ **ba nhóm người dùng** (Moderator, Lecturer, Student/Group Leader) thông qua giao diện web Next.js. Phía backend gồm REST API xử lý nghiệp vụ, microservice báo cáo (gRPC) và microservice thông báo (Notification Service) — kết nối với nhau qua Redis và hai cơ sở dữ liệu SQL Server độc lập.

**Mục tiêu thiết kế:**
- Giảm xung đột lịch (giảng viên trùng giờ, nhóm trùng slot, supervisor review nhóm mình).
- Tăng tính công bằng (xếp lịch theo availability đã đăng ký).
- Tách service để dễ mở rộng (email, báo cáo không làm chậm API chính).

---

## 2. Logic Context Diagram

Context Diagram mô tả **PRS nằm ở trung tâm** — biên giới hệ thống — và các tương tác với bên ngoài. Không đi sâu vào code bên trong từng module.

### 2.1. PRS là gì trong diagram?

PRS (hộp trung tâm) đại diện cho **toàn bộ phần mềm do team phát triển**, bao gồm:

| Thành phần | Vai trò |
|---|---|
| **Frontend (Next.js, port 3000)** | Giao diện người dùng, hiển thị form, bảng, dashboard |
| **REST API (ASP.NET Core, port 8080)** | Xử lý nghiệp vụ, xác thực JWT, đọc/ghi Main DB |
| **gRPC Client** | Gọi sang Report Service khi cần thống kê |
| **Redis Publisher** | Phát sự kiện cho Notification Service |

Người dùng **chỉ tương tác trực tiếp với PRS** qua trình duyệt. Họ không gọi Redis, SMTP hay gRPC trực tiếp.

### 2.2. Luồng 1 — Actor ↔ PRS (đồng bộ, nghiệp vụ chính)

**Ai tham gia:** Moderator, Lecturer, Student/Group Leader.

**Cách hoạt động:**
1. User mở trình duyệt, truy cập Frontend.
2. Đăng nhập → Frontend gọi `POST /api/auth/login` → API trả JWT.
3. Mọi thao tác sau (tạo round, đăng ký availability, publish lịch…) đều gửi request REST kèm token.
4. API xử lý, đọc/ghi database, trả JSON.
5. Frontend cập nhật giao diện.

**Đặc điểm:** Luồng **request–response trực tiếp**. User thấy kết quả ngay (thành công / lỗi).

**Ví dụ:** Moderator tạo Review Round → API lưu vào Main DB → trả danh sách round mới → Frontend hiển thị bảng.

### 2.3. Luồng 2 — PRS ↔ SQL Server :1433 (Main Database)

**Mục đích:** Lưu trữ **toàn bộ dữ liệu nghiệp vụ cốt lõi**.

**Database:** `ProjectReviewSchedulingDb`  
**Protocol:** TDS/TCP qua EF Core 8  
**Port:** 1433

**Dữ liệu lưu trữ:** users, lecturers, students, project groups, review rounds, review slots, availability, schedules, rooms, feedback, lecturer preferences…

Main DB là **single source of truth** — mọi quyết định nghiệp vụ (ai review lúc nào, ở phòng nào) đều lấy từ đây.

### 2.4. Luồng 3 — PRS → Redis → Notification Service (bất đồng bộ)

**Mục đích:** Xử lý **email và thông báo** mà **không chặn** phản hồi API.

**Cơ chế:**
1. Khi có sự kiện quan trọng, REST API **publish message** lên Redis (port 6379).
2. Notification Service (port 5300) **subscribe** các channel tương ứng.
3. Nhận event → gửi email qua SMTP → ghi log vào Notification DB (:1434).

**Các channel Redis:**

| Channel | Khi nào phát sinh |
|---|---|
| `schedule:generated` | Moderator sinh lịch tự động xong |
| `schedule:published` | Moderator publish lịch review |
| `schedule:reminder` | Background job nhắc lịch (24 giờ trước buổi review) |
| `schedule:completed` | Lecturer đánh dấu buổi review hoàn thành |

**Ví dụ end-to-end — Publish lịch:**
1. Moderator bấm Publish trên web.
2. API cập nhật `IsPublished = true` trên Main DB.
3. API publish event `schedule:published` kèm danh sách lecturer + group leader lên Redis.
4. API trả **200 OK ngay** — Moderator thấy thành công.
5. Notification Service (chạy nền) nhận event, gửi email "[Published] Review schedule for…", ghi log Sent/Failed vào DB :1434.

**Lợi ích kiến trúc:** API phản hồi nhanh; email có thể retry độc lập; Notification Service restart không ảnh hưởng PRS chính.

### 2.5. Luồng 4 — PRS → gRPC Report Service → Main DB (báo cáo)

**Mục đích:** Tách **truy vấn thống kê nặng** khỏi REST API.

**Protocol:** HTTP/2 gRPC (port 5200)

**Luồng:**
1. Moderator mở trang Reports trên Frontend.
2. Frontend gọi REST API → API gọi gRPC client.
3. gRPC Report Service đọc **read-only** từ Main DB (:1433).
4. Trả về: utilization, success rate, lecturer workload, scheduling status.

**Lợi ích:** API REST nhẹ hơn; Report Service scale độc lập khi dữ liệu lớn.

### 2.6. Tóm tắt Context Diagram bằng lời

> Ba role người dùng thao tác qua web vào PRS. PRS lưu dữ liệu chính trên SQL `:1433`. Khi cần báo cáo, PRS gọi gRPC Service `:5200` đọc cùng DB đó. Khi cần gửi email, PRS bắn event lên Redis `:6379`; Notification Service `:5300` nhận event, gửi qua SMTP `:587` và ghi log vào SQL `:1434`. PRS **không** nói chuyện trực tiếp với SMTP hay Notification DB.

---

## 3. Danh sách Actors

Actor là **người dùng bên ngoài** tương tác với hệ thống. PRS có đúng **3 actors**, ánh xạ 1:1 với ba role trong ASP.NET Core Identity.

### 3.1. Moderator

**Vai trò:** Quản trị viên / cán bộ phụ trách đợt review.

**Trách nhiệm chính:**
- Tạo và quản lý Review Round (Draft → Registration Open → Scheduling → Published → Completed).
- Tạo Review Slot (ngày, giờ, max groups, required lecturers).
- Mời giảng viên tham gia đợt review.
- Cấu hình điểm compatibility giữa các cặp giảng viên.
- Sinh lịch tự động và chỉnh sửa thủ công khi cần.
- Gán phòng, publish lịch, xem báo cáo thống kê.

**Tương tác qua:** Web UI (Next.js) → REST API port 8080, xác thực JWT, role `Moderator`.

**Trang FE liên quan:** Review Rounds, Schedules, Lecturers, Rooms, Reports, gRPC Reports.

---

### 3.2. Lecturer

**Vai trò:** Giảng viên tham gia hội đồng review dự án.

**Trách nhiệm chính:**
- Phản hồi lời mời tham gia (Accept / Decline).
- Đăng ký các slot có thể tham gia review.
- Xem lịch được phân công sau khi publish.
- Gửi feedback: comments, recommendations, evaluation notes.
- Đánh dấu buổi review đã hoàn thành.

**Tương tác qua:** Web UI → REST API port 8080, JWT, role `Lecturer`.

**Ràng buộc nghiệp vụ:** Chỉ lecturer **được mời và đã accept** mới đăng ký availability. Không được review nhóm mình supervise (SC-01).

**Trang FE liên quan:** Lecturers (respond invitation), Availability, Feedback.

---

### 3.3. Student / Group Leader

**Vai trò:** Đại diện nhóm sinh viên (group leader) — mỗi nhóm có đúng một leader.

**Trách nhiệm chính:**
- Đăng ký availability của **cả nhóm** cho các slot review.
- Xem lịch review sau khi được publish.
- Xem kết quả / nhận xét sau buổi bảo vệ.

**Tương tác qua:** Web UI → REST API port 8080, JWT, role `Student`.

**Trang FE liên quan:** Availability (group), Groups, Schedules (xem).

---

### 3.4. Bảng tổng hợp Actors

| Actor | Vai trò tóm tắt | Tương tác qua | Role JWT |
|---|---|---|---|
| Moderator | Quản lý toàn bộ vòng đời đợt review và scheduling | HTTPS → Frontend → REST API :8080 | `Moderator` |
| Lecturer | Tham gia hội đồng, feedback, hoàn thành review | HTTPS → Frontend → REST API :8080 | `Lecturer` |
| Student / Group Leader | Đăng ký availability nhóm, xem lịch & kết quả | HTTPS → Frontend → REST API :8080 | `Student` |

---

## 4. Danh sách External Systems

External System là **hệ thống bên ngoài biên giới PRS** — PRS phụ thuộc vào chúng nhưng không sở hữu source code (trừ service do team viết như gRPC / Notification).

### 4.1. SQL Server :1433 — Main Database

| Thuộc tính | Giá trị |
|---|---|
| **Mục đích** | Lưu trữ dữ liệu nghiệp vụ chính |
| **Database** | `ProjectReviewSchedulingDb` |
| **Protocol** | TDS/TCP, port 1433 |
| **Công nghệ** | EF Core 8, ASP.NET Core Identity |
| **Ai sử dụng** | REST API (read/write), gRPC Report Service (read-only) |

**Dữ liệu tiêu biểu:** ApplicationUser, Lecturer, Student, ProjectGroup, ReviewRound, ReviewSlot, LecturerAvailability, GroupAvailability, ReviewSchedule, Room, ReviewFeedback, LecturerPreference.

---

### 4.2. SQL Server :1434 — Notification Database

| Thuộc tính | Giá trị |
|---|---|
| **Mục đích** | Audit log email / notification |
| **Database** | `NotificationDb` |
| **Protocol** | TDS/TCP, host port 1434 |
| **Công nghệ** | EF Core 8 |
| **Ai sử dụng** | Notification Service (read/write) |

**Dữ liệu tiêu biểu:** NotificationLog (channel, recipient, subject, status Sent/Failed/Skipped, payload, timestamp).

**Lý do tách DB:** Mô hình **database-per-service** — Notification Service sở hữu data riêng, không chia sẻ schema với Main DB.

---

### 4.3. Redis :6379 — Message Broker

| Thuộc tính | Giá trị |
|---|---|
| **Mục đích** | Pub/Sub events giữa API và Notification Service |
| **Protocol** | Redis Protocol (RESP), port 6379 |
| **Công nghệ** | StackExchange.Redis |
| **Publisher** | REST API (SchedulingService, ScheduleCommandHandlers, Background Job) |
| **Subscriber** | Notification Service |

**Channels:** `schedule:generated`, `schedule:published`, `schedule:reminder`, `schedule:completed`.

---

### 4.4. SMTP Server — Email

| Thuộc tính | Giá trị |
|---|---|
| **Mục đích** | Gửi email thông báo publish lịch, nhắc lịch review |
| **Protocol** | SMTP/TLS, port 587 (SSL) |
| **Công nghệ** | `System.Net.Mail.SmtpClient` trong Notification Service |
| **Dev mode** | Nếu chưa cấu hình `SmtpSettings:Host` → chỉ log ra console |

**Ai sử dụng:** Chỉ Notification Service — REST API **không** gửi email trực tiếp.

---

### 4.5. gRPC Report Service :5200

| Thuộc tính | Giá trị |
|---|---|
| **Mục đích** | Báo cáo thống kê: utilization, workload, scheduling status |
| **Protocol** | HTTP/2 gRPC, port 5200 |
| **Công nghệ** | ASP.NET Core gRPC, Protocol Buffers |
| **Ai gọi** | REST API (gRPC client) — Frontend gọi gián tiếp qua REST proxy |

**RPC chính:** `GetRoundReport`, `GetLecturerWorkload`, `GetSchedulingStatus`.

---

### 4.6. Bảng tổng hợp External Systems

| System | Port | Mục đích | Protocol | Service sử dụng |
|---|---|---|---|---|
| SQL Server (Main) | 1433 | Dữ liệu nghiệp vụ | TDS/TCP | REST API, gRPC Service |
| SQL Server (Notification) | 1434 | Log notification | TDS/TCP | Notification Service |
| Redis | 6379 | Message broker | Redis Pub/Sub | REST API, Notification Service |
| SMTP Server | 587 | Gửi email | SMTP/TLS | Notification Service |
| gRPC Report Service | 5200 | Báo cáo thống kê | HTTP/2 gRPC | REST API (client) |

---

## 5. Use Case Diagram — Mô tả theo Role

Use Case mô tả **chức năng người dùng thực hiện** trên PRS. Tổng cộng **14 use case** — Moderator 7, Lecturer 5, Student 2.

### 5.1. Moderator — 7 Use Cases

#### UC-M1: Quản lý Review Round (FR-01)

Moderator tạo đợt review mới với tên, học kỳ, ngày mở/đóng đăng ký. Cập nhật trạng thái theo vòng đời: Draft → Registration Open → Scheduling → Published → Completed. Đây là bước khởi tạo mọi quy trình scheduling.

#### UC-M2: Quản lý Review Slot (FR-02)

Trong mỗi round, Moderator định nghĩa các slot review: ngày, giờ bắt đầu/kết thúc. Cấu hình `MaxGroupsPerSlot` và `RequiredLecturersPerSlot` theo từng đợt (ví dụ Round 1: max 3 nhóm, 2 GV; Round 3: max 3 nhóm, 3 GV).

#### UC-M3: Mời Lecturer (FR-03)

Moderator gửi lời mời tới giảng viên cho một review round. Chỉ lecturer được mời mới có thể đăng ký availability và được xếp vào lịch. Lecturer phản hồi Accept hoặc Decline.

#### UC-M4: Cấu hình Compatibility Score (SO-01)

Moderator thiết lập điểm tương thích (0–10) giữa các cặp giảng viên. Thuật toán scheduling ưu tiên ghép panel có tổng điểm compatibility cao hơn.

#### UC-M5: Sinh lịch tự động (FR-06)

Moderator kích hoạt generate schedule. Hệ thống chạy thuật toán greedy tuân thủ SC-01 → SC-07, tối ưu workload (SO-02) và compatibility (SO-01). Kết quả: gán nhóm + panel giảng viên vào từng slot.

#### UC-M6: Chỉnh sửa lịch & Gán phòng (FR-07, FR-08, FR-09)

Sau khi generate, Moderator có thể chỉnh thủ công: reassign nhóm sang slot khác, đổi giảng viên trong panel, gán phòng cho schedule. Tạo và quản lý danh sách phòng (tên, capacity).

#### UC-M7: Publish lịch & Xem báo cáo (FR-10, FR-13)

Moderator publish lịch → trạng thái round chuyển Published, mọi người xem được lịch chính thức. Hệ thống publish event Redis → email thông báo. Moderator xem báo cáo: total groups, utilization, success rate, lecturer workload — qua REST hoặc gRPC.

---

### 5.2. Lecturer — 5 Use Cases

#### UC-L1: Phản hồi lời mời (FR-03)

Lecturer nhận invitation cho một review round, chọn Accept hoặc Decline. Chỉ trạng thái Accepted mới được phép đăng ký availability.

#### UC-L2: Đăng ký Availability (FR-04)

Lecturer chọn các review slot mình có thể tham gia làm hội đồng. Hệ thống chỉ xếp lecturer vào slot đã đăng ký (SC-04).

#### UC-L3: Xem lịch được phân công (FR-10)

Sau khi Moderator publish, Lecturer xem lịch review được gán: ngày, giờ, phòng, nhóm được review. Có thể nhận email thông báo qua Notification Service.

#### UC-L4: Gửi Review Feedback (FR-11)

Sau buổi review, Lecturer ghi nhận xét: comments, recommendations, evaluation notes cho từng nhóm.

#### UC-L5: Đánh dấu hoàn thành (FR-12)

Lecturer đánh dấu buổi review session đã hoàn tất. Hệ thống publish event `schedule:completed` lên Redis.

---

### 5.3. Student / Group Leader — 2 Use Cases

#### UC-S1: Đăng ký Availability nhóm (FR-05)

Group Leader đăng ký **tất cả slot** mà nhóm có thể tham gia review. Hệ thống chỉ xếp nhóm vào slot đã đăng ký (SC-05).

#### UC-S2: Xem lịch & Kết quả review (FR-10, FR-11)

Sau publish, Group Leader xem lịch review của nhóm: ngày, giờ, phòng, panel giảng viên. Sau buổi review, xem feedback từ giảng viên.

---

### 5.4. Bảng tổng hợp Use Cases

| ID | Actor | Use Case | SRS |
|---|---|---|---|
| UC-M1 | Moderator | Quản lý Review Round | FR-01 |
| UC-M2 | Moderator | Quản lý Review Slot | FR-02 |
| UC-M3 | Moderator | Mời Lecturer | FR-03 |
| UC-M4 | Moderator | Cấu hình Compatibility Score | SO-01 |
| UC-M5 | Moderator | Sinh lịch tự động | FR-06 |
| UC-M6 | Moderator | Chỉnh sửa lịch & Gán phòng | FR-07, FR-08, FR-09 |
| UC-M7 | Moderator | Publish lịch & Xem báo cáo | FR-10, FR-13 |
| UC-L1 | Lecturer | Phản hồi lời mời | FR-03 |
| UC-L2 | Lecturer | Đăng ký Availability | FR-04 |
| UC-L3 | Lecturer | Xem lịch được phân công | FR-10 |
| UC-L4 | Lecturer | Gửi Review Feedback | FR-11 |
| UC-L5 | Lecturer | Đánh dấu hoàn thành | FR-12 |
| UC-S1 | Student | Đăng ký Availability nhóm | FR-05 |
| UC-S2 | Student | Xem lịch & Kết quả review | FR-10, FR-11 |

---

### 5.5. Quan hệ Use Case với quy trình nghiệp vụ

Thứ tự use case theo **luồng thực tế một đợt review**:

```
1. UC-M1, UC-M2     → Tạo round + slot
2. UC-M3, UC-L1     → Mời GV + GV accept
3. UC-L2, UC-S1     → Đăng ký availability (GV + nhóm)
4. UC-M4            → (Tuỳ chọn) Cấu hình compatibility
5. UC-M5, UC-M6     → Generate + chỉnh sửa + gán phòng
6. UC-M7            → Publish + báo cáo
7. UC-L3, UC-S2     → Xem lịch
8. UC-L4, UC-L5     → Feedback + hoàn thành
```

---

## 6. Quy trình nghiệp vụ tổng thể (kết nối các phần)

PRS vận hành theo **8 giai đoạn** (theo SRS §2.1):

| Giai đoạn | Actor chính | Use Case / Luồng kỹ thuật |
|---|---|---|
| 1. Tạo Review Round | Moderator | UC-M1, UC-M2 → Main DB |
| 2. Mời Lecturer | Moderator, Lecturer | UC-M3, UC-L1 → Main DB |
| 3. Đăng ký Availability | Lecturer, Student | UC-L2, UC-S1 → Main DB |
| 4. Scheduling | Moderator | UC-M4, UC-M5 → SchedulingService → Main DB |
| 5. Gán phòng | Moderator | UC-M6 → Main DB |
| 6. Publish | Moderator | UC-M7 → Main DB + Redis → Notification → SMTP |
| 7. Thực hiện review | Lecturer | UC-L3, UC-L4, UC-L5 |
| 8. Reporting | Moderator | UC-M7 → gRPC Service → Main DB |

---

## 7. Tài khoản demo (seed data)

Hệ thống seed **10 tài khoản mỗi role** khi khởi động API:

| Role | Email pattern | Password |
|---|---|---|
| Moderator | `moderator@university.edu`, `moderator02@` … `moderator10@university.edu` | `Moderator@123` |
| Lecturer | `lecturer1@` … `lecturer10@university.edu` | `Lecturer@123` |
| Student | `student01@` … `student10@university.edu` | `Student@123` |

---

## 8. Tài liệu liên quan

| File | Nội dung |
|---|---|
| [`PRS_System_Analysis.md`](./PRS_System_Analysis.md) | Bản phân tích có diagram Mermaid, bảng task 1.1–1.5, hướng dẫn screenshot |
| `ProjectReviewScheduling/README.md` | Hướng dẫn cài đặt, cấu trúc backend |
| SRS v1.0 | Yêu cầu chức năng FR-01 → FR-13, ràng buộc SC, tối ưu SO |

---

*Tài liệu mô tả hệ thống PRS — phiên bản văn bản, phục vụ đọc hiểu và thuyết trình.*
