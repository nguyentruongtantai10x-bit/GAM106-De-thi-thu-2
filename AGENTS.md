# KHÓA CÔNG NGHỆ — KHÔNG ĐƯỢC THAY ĐỔI

Dự án này là bài thi GAM106 - Đề thi thử 2. Stack bị khóa cứng theo đề thi.
AI/agent phải tuân thủ các mục dưới cho mọi thay đổi. Nếu yêu cầu mới xung đột,
PHẢI DỪNG VÀ HỎI người dùng. Không tự ý thay thế, thêm tùy chọn, hay "nâng cấp" sang công nghệ khác.

## Stack bắt buộc (whitelist)

| Thành phần | Bắt buộc | Phiên bản khóa |
|---|---|---|
| Nền tảng | ASP.NET Core Web API, C# | `net10.0` |
| ORM | Entity Framework Core | `10.0.12` |
| CSDL | MySQL | provider `MySql.EntityFrameworkCore` `10.0.12` |
| Tạo CSDL | EF Core Migration | migration trong `src/GuildApi/Migrations/` |
| API docs | Swagger / Swashbuckle | `Swashbuckle.AspNetCore` `10.0.0` |
| Xác thực | JWT Authentication | `Microsoft.AspNetCore.Authentication.JwtBearer` `10.0.0` |
| Lưu token | Cookie HttpOnly | cookie `guild_token` |

## Danh sách cấm (blacklist)

- SQLite, InMemory, SQL Server, PostgreSQL, MariaDB, MongoDB, Redis.
- Pomelo.EntityFrameworkCore.MySql (xung đột EF Core 10).
- Nền tảng khác: Python/FastAPI, Node, Java, PHP, Go.
- Thay Migration bằng `EnsureCreated`, script SQL tay, hoặc migrate bằng tool khác.
- Trả JWT trong response body. Trả entity thay vì DTO. Trả Password/PasswordHash.
- Thêm bảng thứ 5 hoặc đổi tên/cấu trúc 4 bảng: `Player`, `GuildMember`, `Guild`, `JoinRequest`.
- Viết Unit Test (đề không yêu cầu). Script `scripts/verify.py` là kiểm tra HTTP, không phải unit test.

## Nguyên tắc khi sửa code

1. Chạy `dotnet build src/GuildApi/GuildApi.csproj` — phải 0 error.
2. Giữ nguyên 4 bảng, kiểu cột, PK/FK/UQ theo `DE_THI_trang1.png`.
3. Mọi nghiệp vụ vàng quan trọng nằm trong transaction.
4. Quyền Rank đọc từ CSDL tại thời điểm gọi API.
5. Lỗi trả `{"message": "..."}` bằng tiếng Việt có dấu.
6. Không commit `bin/`, `obj/`, `.vs/`, mật khẩu MySQL thật, khóa JWT thật.

## Chạy được trên máy khác
- `appsettings.json` có sẵn chuỗi kết nối mẫu và `Jwt:Key` mẫu (>= 32 ký tự).
- Khởi động tự Migrate và tự tạo dữ liệu mẫu nếu bảng trống.
- Không file nào chỉ có trên máy này (user-secrets, biến môi trường).

## Kiểm tra khóa công nghệ

Chạy trước khi commit:

```powershell
dotnet list src/GuildApi/GuildApi.csproj package
git grep -nEi 'sqlite|inmemory|pomelo|fastapi|nodejs|jwt.*body' -- . ':!DE_THI.txt' ':!THONG_TIN_DU_AN.md' ':!README.md' ':!AGENTS.md' ':!.gitignore'
```

Lệnh `git grep` phải không có kết quả. `dotnet list package` phải còn đúng các package ở bảng trên,
không có package thay thế cho EF provider, JWT, Swagger.

## Trạng thái

- Đã khóa ngày 2026-12-07.
- Kiểm tra thực tế lần cuối: `python scripts/verify.py` → 17/17 PASS.
- Không push GitHub khi chưa có credentials do người dùng cung cấp.
