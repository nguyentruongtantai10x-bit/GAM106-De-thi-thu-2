# GAM106 — Đề thi thử 2: Web API quản lý Bang hội

ASP.NET Core Web API (C#) + Entity Framework Core + MySQL + EF Core Migration + Swagger + JWT trong cookie HttpOnly.

## Cấu hình

Sửa `src/GuildApi/appsettings.json` hoặc dùng biến môi trường (không nên đẩy mật khẩu thật lên repo):

```powershell
$env:ConnectionStrings__MySql = 'Server=localhost;Database=gam106_guild;Uid=root;Pwd=<mật-khẩu>;CharSet=utf8mb4;'
$env:Jwt__Key = '<chuỗi-bí-mật-dài-tối-thiểu-32-ký-tự>'
```

Tạo database (Migration sẽ tạo bảng):

```sql
CREATE DATABASE IF NOT EXISTS gam106_guild CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

Chạy:

```bash
dotnet build src/GuildApi/GuildApi.csproj
dotnet run --project src/GuildApi/GuildApi.csproj
```

Swagger: `http://localhost:<port>/` . Migration và dữ liệu mẫu được áp dụng tự động lúc khởi động.

## Tài khoản mẫu

Mật khẩu mặc định `Abc@123`. Mỗi người chơi có 1000 Gold.

| Vai trò | Username | Ghi chú |
|---|---|---|
| Admin | `admin01` | Không tham gia bang, khóa/mở khóa player |
| Leader bang 1 | `player01` | Bang "Bang Rồng" |
| Officer bang 1 | `player02` | |
| Member bang 1 | `player03`, `player09` | |
| Leader bang 2 | `player05` | Bang "Bang Sóng" |
| Officer bang 2 | `player06` | |
| Member bang 2 | `player08` | |
| Chưa có bang | `player04`, `player07`, `player10` | |

Có sẵn 3 đơn: Pending, Accepted, Rejected.

## API

| Nhóm | Endpoint |
|---|---|
| Tài khoản | `POST /api/auth/register`, `POST /api/auth/login`, `GET /api/auth/me`, `POST /api/auth/change-password`, `POST /api/auth/logout` |
| Bang | `GET /api/guilds?page&pageSize&search`, `POST /api/guilds`, `GET /api/guilds/{id}/members`, `PUT /api/guilds/{id}`, `DELETE /api/guilds/{id}` |
| Đơn | `POST /api/requests/guilds/{id}`, `GET /api/requests/me`, `DELETE /api/requests/{id}`, `GET /api/guilds/{id}/requests`, `POST /api/requests/{id}/accept`, `POST /api/requests/{id}/reject` |
| Thành viên | `POST /api/members/contribute`, `POST /api/members/leave`, `POST /api/members/{id}/kick`, `POST /api/members/{id}/promote`, `POST /api/members/{id}/demote`, `POST /api/members/transfer-leader` |
| Admin | `GET /api/admin/players?page&pageSize&search`, `PUT /api/admin/players/{id}/lock`, `PUT /api/admin/players/{id}/unlock` |

Đăng nhập ghi JWT vào cookie `guild_token` (HttpOnly, SameSite=Lax). Body không chứa token. Swagger gửi cookie tự động. Mọi lỗi trả `{"message": "..."}` tiếng Việt có dấu.

Quyền Leader/Officer/Member được đọc lại từ CSDL ở mỗi request; token cũ mất hiệu lực ngay khi bị giáng chức/đuổi/nhường chức, bị khóa, đăng xuất hoặc đổi mật khẩu.

## Kiểm tra thực tế

```powershell
$env:BASE_URL='http://127.0.0.1:<port>'
$env:MYSQL_PWD='<mật-khẩu-root>'
$env:PYTHONIOENCODING='utf-8'
python scripts/verify.py
```

Script kiểm tra 17 tình huống của đề (gồm 6 tình huống phụ lục). Kết quả gần nhất: 17/17 PASS.

Lưu ý: script thay đổi dữ liệu trên database đang chạy để tạo tình huống; hãy tạo lại database sạch trước khi chạy lại.

## Cấu trúc đề

- `DE_THI.txt` — trích toàn bộ nội dung PDF.
- `DE_THI_trang1.png` — sơ đồ 4 bảng.
- `THONG_TIN_DU_AN.md` — tóm tắt yêu cầu và các điểm chat/PDF khác nhau.

## GitHub

Chưa push: cần thông tin xác thực GitHub của bạn. Repository phải ở chế độ Public, có `.gitignore`, không chứa `bin/`, `obj/`, `.vs/` hay mật khẩu MySQL thật.
