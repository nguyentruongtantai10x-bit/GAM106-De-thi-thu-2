# GAM106 - Đề thi thử 2: Web API quản lý Bang hội

Nguồn chuẩn (đối chiếu): `C:\Users\Admin\Downloads\Đề thi thử 2 - GAM106.pdf` (5 trang). Text trích: `DE_THI.txt`, sơ đồ CSDL: `DE_THI_trang1.png`.
Nguồn chat (kế hoạch, tham khảo): https://chatgpt.com/share/6b166178-c410-83ec-b331-592499e231cf
Khi chat và PDF khác nhau, lấy PDF làm chuẩn.

## Công nghệ bắt buộc
- ASP.NET Core Web API (C#), Entity Framework Core, MySQL.
- Tạo database bằng EF Core Migration. Không dùng SQLite / InMemory.
- Swagger, JWT Authentication, Cookie HttpOnly. GitHub Public.
- Không viết Unit Test (đề không yêu cầu).

## 4 bảng (theo sơ đồ trang 1; giữ nguyên tên, kiểu, quan hệ)
- `Player`: `PlayerId int PK`, `Username varchar(20) UQ`, `DisplayName nvarchar(50)`, `PasswordHash varchar(255)`, `Gold int`, `Role varchar(10)`, `IsLocked bit`.
- `GuildMember`: `PlayerId int PK,FK`, `GuildId int FK`, `Rank varchar(10)`, `ContributedGold int`, `JoinedAt datetime`.
- `Guild`: `GuildId int PK`, `GuildName nvarchar(50) UQ`, `MaxMembers int`, `Treasury int`, `CreatedAt datetime`.
- `JoinRequest`: `RequestId int PK`, `PlayerId int FK`, `GuildId int FK`, `Status varchar(10)`, `CreatedAt datetime`, `HandledAt datetime NULL`.
- Quan hệ: Player–GuildMember `1 – 0..1`; Guild–GuildMember `1 – n`; Player–JoinRequest `1 – n`; Guild–JoinRequest `1 – n`. Mỗi bang đúng 1 `Rank = Leader`.
- Role: Player, Admin. Rank: Leader, Officer, Member. Status: Pending, Accepted, Rejected, Cancelled.

## Chức năng
- Tài khoản: đăng ký, đăng nhập, profile, đổi mật khẩu, đăng xuất.
- Chưa có bang: xem bang, tạo bang, gửi đơn, xem đơn, hủy đơn.
- Thành viên: xem thành viên, góp vàng, rời bang.
- Officer/Leader: xem đơn, duyệt, từ chối, đuổi thành viên.
- Leader: đổi tên bang, tăng MaxMembers, thăng/giáng chức, nhường Leader, giải tán bang.
- Admin: xem người chơi, khóa/mở khóa tài khoản.

## Quy tắc nghiệp vụ
- Chưa đăng nhập chỉ dùng được đăng ký và đăng nhập.
- Quyền Rank đọc từ CSDL tại thời điểm gọi API (policy/authorization handler). Giáng chức, đuổi, nhường Leader mất quyền ngay, không cần đăng nhập lại.
- Admin không tham gia bang: không tạo bang, không gửi đơn. Không khóa được Admin.
- Tạo bang tốn 500 Gold; người tạo thành Leader; MaxMembers ban đầu 10.
- Mỗi bang: đúng 1 Leader, tối đa 3 Officer. MaxMembers cập nhật 10..50.
- Gold, Treasury, ContributedGold không âm. Mọi giao dịch vàng quan trọng dùng Transaction.
- Officer chỉ đuổi Member; Leader đuổi Officer/Member. Không đuổi người rank bằng hoặc cao hơn.
- Leader không rời bang khi còn thành viên khác; chỉ giải tán khi còn duy nhất Leader.
- Giải tán: hoàn Treasury vào Gold Leader, Pending -> Rejected, xóa bang (Transaction).

## Dữ liệu mẫu bắt buộc
- Ít nhất 1 Admin, 10 player, 2 bang; mỗi bang 1 Leader, >=1 Officer, >=1 Member.
- Ít nhất 3 player chưa có bang; 3 đơn với trạng thái Pending, Accepted, Rejected.
- Mật khẩu mặc định `Abc@123` (hash). Mỗi player 1000 Gold.

## Thang điểm (phải đạt trọn mức trước mới xét mức sau)
- Mức 1 (5đ): chạy được, Migration đúng, seed data, Swagger đầy đủ.
- Mức 2 (8đ): toàn bộ nghiệp vụ, ràng buộc, Transaction.
- Mức 3 (9đ): JWT, phân quyền Role/Policy đọc từ CSDL tại thời điểm gọi API.
- Mức 4 (10đ): token trong Cookie HttpOnly, không trả token trong body, vô hiệu hóa token khi logout/đổi mật khẩu.

## Quy ước phản hồi
- Lỗi: `{"message": "Nội dung lỗi bằng tiếng Việt có dấu"}`.
- Status: 400/401/403/404/409.
- Controller không trả Entity, không trả Password/PasswordHash. Dùng DTO.

## Lỗi trừ điểm (phụ lục trang 4)
- Dùng InMemory/SQLite hoặc không tạo CSDL bằng Migration → không đạt Mức 1.
- Làm bằng ngôn ngữ/nền tảng khác ASP.NET Core (C#) → không chấm.
- API trả PasswordHash hoặc mật khẩu, kể cả mật khẩu mặc định → không xét Mức 3, 4.
- Clone không chạy do thiếu cấu hình (`connection string`, `Jwt:Key`) → −1,0.
- Thiếu `.gitignore`; đẩy `bin/`, `obj/`, `.vs/`, file rác, mật khẩu MySQL thật → −0,5.
- Lỗi không dấu, tiếng Anh, hoặc chuỗi thô thay vì JSON `{"message"}` → −0,5.
- Bắt người dùng tự chọn vai trò khi đăng nhập; Controller trả entity thay vì DTO → −0,5 mỗi lỗi.
- Commit sau hạn nộp → không tính phần commit đó.

## Kiểm tra đặc biệt của giảng viên
1. Có 300 Gold tạo bang -> lỗi, Gold vẫn 300.
2. Bang 10/10 -> không duyệt đơn.
3. Officer bị giáng chức dùng phiên cũ -> 403.
4. Gửi đơn vào bang A rồi tự tạo bang B -> không duyệt đơn cũ.
5. Giải tán bang có 1200 Treasury -> hoàn 1200 Gold, xóa bang, Pending -> Rejected.
6. Admin khóa tài khoản đang đăng nhập -> API tiếp theo bị từ chối.

## Giai đoạn triển khai (theo chat)
1. Khởi tạo dự án + cấu hình MySQL/Swagger.
2. Thiết kế 4 entity, quan hệ, Migration.
3. Seed data.
4. Tài khoản.
5. Người chơi chưa có bang.
6. Thành viên bang.
7. Officer/Leader.
8. Chỉ Leader.
9. Admin.
10. JWT + phân quyền động.
11. Cookie HttpOnly + vô hiệu hóa token.
12. Xử lý lỗi + DTO.
13. Kiểm tra thực tế toàn bộ nghiệp vụ.
14. Hoàn thiện Swagger.
15. GitHub Public + README bàn giao.

## Khác biệt chat vs PDF (lấy PDF)
- PDF có: "Chưa đăng nhập chỉ dùng đăng ký/đăng nhập"; "Admin không tham gia bang (không tạo bang, không gửi đơn)"; "Chỉ chấm commit trước hạn nộp"; cần cấu hình `connection string` và `Jwt:Key` để clone chạy được; "trả PasswordHash/kể cả mật khẩu mặc định → không xét Mức 3,4".
- Chat thêm (PDF không yêu cầu): tìm tên bang "không phân biệt hoa thường"; một số chi tiết kiểm tra chi tiết hơn. Không tự ý thêm vào nghiệm thu.
- Mức 3 PDF ghi rõ: phân quyền bằng policy hoặc authorization handler, đọc dữ liệu hiện tại trong CSDL.
