# YÊU CẦU ĐỀ GAM106 – ĐỀ THI THỬ 2

> File này là nguồn sự thật duy nhất cho mọi việc đối chiếu. Chép nguyên văn đề (Phần I-IV + Phụ lục) và bảng sơ đồ CSDL. Mọi thay đổi code đối chiếu theo file này, không thêm/bớt/đổi yêu cầu.

---

## Toàn văn đề (trích từ DE_THI.txt)

### I. YÊU CẦU CHUNG
- Xây dựng source Back-End (Web API) cho hệ thống quản lý Bang hội của một game online theo sơ đồ cơ sở dữ liệu tại Phần II và các yêu cầu nghiệp vụ tại Phần III.
- Bắt buộc dùng ASP.NET Core Web API (C#), Entity Framework Core và MySQL; cơ sở dữ liệu được tạo bằng Migration.
- Toàn bộ API phải được công bố và thử được trên Swagger.
- Mọi lỗi trả về JSON dạng `{"message": "..."}`, nội dung tiếng Việt có dấu, mã HTTP đúng ý nghĩa (400, 401, 403, 404, 409).
- Đẩy source lên GitHub ở chế độ Public và nộp link repository. Repo phải có `.gitignore`; không đẩy `bin/`, `obj/`, `.vs/` và mật khẩu MySQL thật.
- Chỉ chấm các commit trước hạn nộp. Không yêu cầu viết test.

### II. SƠ ĐỒ QUAN HỆ CƠ SỞ DỮ LIỆU
- Hình 1. Sơ đồ quan hệ giữa `Player – GuildMember – Guild – JoinRequest` (xem `DE_THI_trang1.png`).
- `Player – GuildMember` (1 – 0..1): mỗi người chơi thuộc tối đa một bang; `PlayerId` vừa là khóa chính vừa là khóa ngoại của `GuildMember`.
- `Guild – GuildMember` (1 – n): một bang có nhiều thành viên; mỗi bang luôn có đúng một thành viên có `Rank = Leader`.
- `Player – JoinRequest` và `Guild – JoinRequest` (1 – n): một người chơi gửi được nhiều đơn theo thời gian; một bang nhận nhiều đơn.
- Giá trị hợp lệ: `Role ∈ {Player, Admin}`; `Rank ∈ {Leader, Officer, Member}`; `Status ∈ {Pending, Accepted, Rejected, Cancelled}`.

### III. YÊU CẦU NGHIỆP VỤ

**1. Dữ liệu khởi tạo**
- Hệ thống có sẵn tối thiểu 1 Admin, 10 người chơi và 2 bang hội. Mỗi bang có 1 Leader, ít nhất 1 Officer và 1 Member; ít nhất 3 người chơi chưa vào bang nào.
- Có sẵn ít nhất 3 đơn xin gia nhập, gồm đủ các trạng thái `Pending`, `Accepted`, `Rejected`.
- Mật khẩu mặc định của mọi tài khoản là `Abc@123`; mỗi người chơi có sẵn 1000 Gold.

**2. Tài khoản (mọi người dùng)**
1. **Đăng ký**: `Username` 4–20 ký tự, chỉ gồm chữ cái không dấu và chữ số, không trùng (không phân biệt hoa thường); mật khẩu tối thiểu 6 ký tự; `DisplayName` bắt buộc. Tài khoản mới có `Role = Player`, `Gold = 1000`.
2. **Đăng nhập** bằng `Username` và mật khẩu. Sai tài khoản hoặc mật khẩu: báo lỗi. Tài khoản bị khóa: báo `"Tài khoản đã bị khóa"`.
3. **Xem thông tin cá nhân**: `Username`, `DisplayName`, `Gold`, `Role`; nếu đang ở bang thì kèm tên bang, `Rank` và `ContributedGold`.
4. **Đổi mật khẩu**: phải nhập đúng mật khẩu hiện tại; mật khẩu mới phải khác mật khẩu cũ.
5. **Đăng xuất**.

**3. Người chơi chưa có bang**
1. **Xem danh sách bang** (mọi người chơi đều xem được): phân trang (`page`, `pageSize` mặc định 10, tối đa 20), tìm theo tên bang. Mỗi bang gồm `GuildName`, tên Leader, số thành viên hiện tại/`MaxMembers`, `Treasury`. Kết quả kèm `totalItems` và `totalPages`.
2. **Tạo bang**: phí 500 Gold, không đủ Gold thì không được tạo; tên bang không trùng (không phân biệt hoa thường); người tạo trở thành Leader; `MaxMembers = 10`, `Treasury = 0`. Việc trừ Gold và tạo bang phải nằm trong một transaction.
3. **Gửi đơn xin gia nhập một bang**: không được gửi khi đã có bang, khi bang đã đủ người hoặc khi đang có một đơn `Pending` khác.
4. **Xem các đơn của mình** (mới nhất trước) và **hủy đơn** đang `Pending` (chuyển sang `Cancelled`).

**4. Thành viên bang (mọi Rank)**
1. **Xem danh sách thành viên bang mình**: `Username`, `DisplayName`, `Rank`, `ContributedGold`, `JoinedAt`; sắp xếp `Leader → Officer → Member`, cùng Rank thì `ContributedGold` giảm dần.
2. **Góp vàng vào quỹ bang**: số vàng lớn hơn 0 và không vượt quá Gold hiện có. Trừ Gold người chơi, cộng Treasury và cộng `ContributedGold` trong một transaction.
3. **Rời bang**. Leader không được rời bang khi bang còn thành viên khác.

**5. Officer và Leader**
1. **Xem danh sách đơn** `Pending` gửi vào bang mình.
2. **Duyệt đơn**: kiểm tra lại tại thời điểm duyệt rằng bang còn chỗ và người gửi chưa vào bang nào. Hợp lệ thì đơn chuyển `Accepted`, người gửi trở thành Member; không hợp lệ thì báo lỗi và đơn giữ nguyên `Pending`. Ghi `HandledAt`.
3. **Từ chối đơn**: đơn chuyển `Rejected`, ghi `HandledAt`.
4. **Đuổi thành viên** có Rank thấp hơn mình: Officer chỉ đuổi được Member; Leader đuổi được Officer và Member.

**6. Chỉ Leader**
1. **Cập nhật bang**: đổi tên (không trùng) và `MaxMembers` (từ 10 đến 50, không nhỏ hơn số thành viên hiện tại).
2. **Thăng/giáng chức**: Member lên Officer hoặc Officer xuống Member; mỗi bang tối đa 3 Officer.
3. **Nhường chức Leader** cho một thành viên khác trong bang: người nhận thành Leader, Leader cũ thành Member.
4. **Giải tán bang**: chỉ khi bang chỉ còn mình Leader. Toàn bộ Treasury hoàn vào Gold của Leader, các đơn `Pending` của bang chuyển `Rejected`, sau đó xóa bang. Tất cả trong một transaction.

**7. Admin**
1. **Xem danh sách người chơi**: phân trang, tìm theo `Username`, kèm tên bang nếu có.
2. **Khóa/mở khóa tài khoản** người chơi (không khóa được Admin). Người bị khóa không gọi được API nào nữa, kể cả khi đang đăng nhập.

**8. Ràng buộc**
- Chưa đăng nhập thì chỉ được dùng chức năng đăng ký và đăng nhập.
- Quyền theo Rank phải đọc từ CSDL tại thời điểm gọi API: người vừa bị giáng chức, bị đuổi hoặc vừa nhường Leader mất quyền tương ứng ngay lập tức, không cần đăng nhập lại.
- Admin không tham gia bang (không tạo bang, không gửi đơn).
- Gold, Treasury và `ContributedGold` không bao giờ âm.
- Mật khẩu được lưu dạng băm (hash); không API nào trả về mật khẩu hoặc `PasswordHash`. API trả dữ liệu qua DTO, không trả entity.

### IV. THANG ĐIỂM

| Mức | Điểm | Tiêu chí |
|-----|------|----------|
| 1 | 5 | Source ASP.NET Core (C#) chạy được; CSDL MySQL tạo bằng EF Core Migration đúng sơ đồ Phần II; có dữ liệu khởi tạo; Swagger hiển thị đầy đủ các API. |
| 2 | 8 | Đạt mức 1 và đáp ứng đúng toàn bộ yêu cầu nghiệp vụ, ràng buộc và transaction tại Phần III. |
| 3 | 9 | Đạt mức 2; xác thực bằng JWT; phân quyền Admin/Player bằng Role và phân quyền Leader/Officer/Member bằng policy (hoặc authorization handler) kiểm tra theo dữ liệu hiện tại trong CSDL. |
| 4 | 10 | Đạt mức 3; giấu token đăng nhập (cookie HttpOnly, không trả token trong body) và token mất hiệu lực ngay khi đăng xuất hoặc đổi mật khẩu. |

> Ghi chú: điểm tính theo mức cao nhất đạt được; mức sau chỉ được xét khi đã đạt trọn mức trước.

**Các lỗi bị trừ điểm:**

| Lỗi | Xử lý |
|-----|-------|
| Dùng CSDL InMemory, SQLite hoặc không tạo CSDL bằng Migration | Không đạt mức 1 |
| Làm bằng ngôn ngữ/nền tảng khác ASP.NET Core (C#) | Không chấm |
| API trả về `PasswordHash` hoặc mật khẩu (kể cả mật khẩu mặc định) | Không xét mức 3, 4 |
| Clone về không chạy được vì thiếu cấu hình (`connection string`, `Jwt:Key`) | −1,0 |
| Thiếu `.gitignore`; đẩy `bin/`, `obj/`, `.vs/`, file rác, mật khẩu MySQL thật lên GitHub | −0,5 |
| Thông báo lỗi không dấu, tiếng Anh hoặc trả chuỗi thô thay vì JSON `{"message"}` | −0,5 |
| Đăng nhập bắt người dùng tự chọn vai trò; Controller trả entity thay vì DTO | −0,5 mỗi lỗi |
| Commit sau hạn nộp | Không tính phần commit đó |

### PHỤ LỤC. TÌNH HUỐNG KIỂM TRA MẪU
> Giảng viên sẽ dùng các tình huống tương tự dưới đây khi chấm (không giới hạn ở các tình huống này):
1. Người chơi có 300 Gold tạo bang → báo lỗi không đủ Gold; Gold vẫn là 300, không có bang mới.
2. Bang đang có 10/10 thành viên, Officer duyệt một đơn `Pending` → báo lỗi bang đã đủ người; đơn vẫn `Pending`.
3. Officer O bị Leader giáng xuống Member, sau đó O dùng phiên đăng nhập cũ để duyệt đơn → 403.
4. Người chơi X gửi đơn vào bang A (`Pending`), sau đó X tự tạo bang B; Officer bang A duyệt đơn của X → báo lỗi X đã có bang.
5. Leader giải tán bang có Treasury 1200 → Gold của Leader tăng 1200, bang bị xóa, các đơn `Pending` của bang chuyển `Rejected`.
6. Admin khóa tài khoản Y khi Y đang đăng nhập → lần gọi API tiếp theo của Y bị từ chối (401 hoặc 403).

---

## BẢNG SƠ ĐỒ CSDL (chép từ DE_THI_trang1.png và THONG_TIN_DU_AN.md)

### Bảng Player
| Cột | Kiểu | Ràng buộc | Ghi chú |
|-----|------|-----------|---------|
| `PlayerId` | int | PK | |
| `Username` | varchar(20) | UNIQUE | không phân biệt hoa thường khi so khớp |
| `DisplayName` | nvarchar(50) | NOT NULL | |
| `PasswordHash` | varchar(255) | NOT NULL | lưu băm, không bao giờ trả ra |
| `Gold` | int | NOT NULL | khởi tạo = 1000 |
| `Role` | varchar(10) | NOT NULL | `Player` hoặc `Admin` |
| `IsLocked` | bit | NOT NULL, default 0 | |

### Bảng Guild
| Cột | Kiểu | Ràng buộc | Ghi chú |
|-----|------|-----------|---------|
| `GuildId` | int | PK, identity | |
| `GuildName` | nvarchar(50) | UNIQUE | không phân biệt hoa thường khi so khớp |
| `MaxMembers` | int | NOT NULL, default 10 | giá trị hợp lệ 10..50 |
| `Treasury` | int | NOT NULL, default 0 | không âm |
| `CreatedAt` | datetime | NOT NULL | |

### Bảng GuildMember
| Cột | Kiểu | Ràng buộc | Ghi chú |
|-----|------|-----------|---------|
| `PlayerId` | int | PK, FK → `Player.PlayerId` | mỗi người chơi thuộc tối đa 1 bang |
| `GuildId` | int | FK → `Guild.GuildId` | |
| `Rank` | varchar(10) | NOT NULL | `Leader`, `Officer`, `Member` |
| `ContributedGold` | int | NOT NULL, default 0 | không âm |
| `JoinedAt` | datetime | NOT NULL | |

### Bảng JoinRequest
| Cột | Kiểu | Ràng buộc | Ghi chú |
|-----|------|-----------|---------|
| `RequestId` | int | PK, identity | |
| `PlayerId` | int | FK → `Player.PlayerId` | |
| `GuildId` | int | FK → `Guild.GuildId` | |
| `Status` | varchar(10) | NOT NULL | `Pending`, `Accepted`, `Rejected`, `Cancelled` |
| `CreatedAt` | datetime | NOT NULL | |
| `HandledAt` | datetime | NULL | ghi khi duyệt/từ chối |

### Quan hệ
- `Player ↔ GuildMember`: 1 – 0..1 (một người chơi tối đa 1 bang).
- `Guild ↔ GuildMember`: 1 – n (một bang nhiều thành viên; mỗi bang đúng 1 Leader).
- `Player ↔ JoinRequest`: 1 – n.
- `Guild ↔ JoinRequest`: 1 – n.

### Giá trị hợp lệ
- `Role`: `Player`, `Admin`.
- `Rank`: `Leader`, `Officer`, `Member`.
- `Status`: `Pending`, `Accepted`, `Rejected`, `Cancelled`.

---

## GIẢ ĐỊNH

> Mục này cho các chỗ đề chưa rõ. Khi gặp chỗ mơ hồ, ghi vào đây, chọn cách an toàn, báo lại.

- Chưa có giả định nào được ghi. (Nếu đề có chỗ mơ hồ, thêm ở đây trước khi code.)
