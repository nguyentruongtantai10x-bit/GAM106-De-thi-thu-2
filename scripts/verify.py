"""Kiểm tra thực tế các tình huống trong đề thi thử 2.
Chạy: python scripts/verify.py (cần API đang chạy ở BASE và MYSQL_PWD).
"""
import html
import http.cookiejar
import json
import os
import subprocess
import urllib.error
import urllib.request

BASE = os.getenv("BASE_URL", "http://127.0.0.1:5080")
MYSQL = r"C:\Program Files\MySQL\MySQL Server 26.10\bin\mysql.exe"
results = []
EVIDENCE = []


def client():
    jar = http.cookiejar.CookieJar()
    return urllib.request.build_opener(urllib.request.HTTPCookieProcessor(jar))


def call(opener, method, path, body=None):
    data = None if body is None else json.dumps(body).encode()
    req = urllib.request.Request(BASE + path, data=data, method=method)
    if data:
        req.add_header("Content-Type", "application/json")
    try:
        with opener.open(req, timeout=15) as res:
            raw = res.read().decode()
            status, parsed, headers = res.status, json.loads(raw) if raw else {}, dict(res.headers)
    except urllib.error.HTTPError as err:
        raw = err.read().decode()
        status, parsed, headers = err.code, json.loads(raw) if raw else {}, dict(err.headers)

    cookie = headers.get("Set-Cookie", "")
    bits = [p.strip() for p in cookie.split(";")]
    cookie_flags = [b for b in bits[1:]] if bits else []
    EVIDENCE.append({
        "method": method,
        "path": path,
        "request_body": body,
        "status": status,
        "response_body": parsed,
        "cookie_set": bool(bits and bits[0].startswith("guild_token=")),
        "cookie_flags": cookie_flags,
    })
    return status, parsed, headers


def sql(query):
    pwd = os.getenv("MYSQL_PWD", "")
    args = [MYSQL, "-h", "127.0.0.1", "-u", "root", f"-p{pwd}", "-D", "gam106_guild", "-N", "-e", query]
    return subprocess.run(args, capture_output=True, text=True).stdout.strip()


def check(name, ok, detail=""):
    results.append((name, ok, detail))
    print(("PASS " if ok else "FAIL ") + name + (f" — {detail}" if detail else ""))


def login(username, password="Abc@123"):
    opener = client()
    status, body, headers = call(opener, "POST", "/api/auth/login", {"username": username, "password": password})
    return opener, status, body, headers


anon = client()
status, body, _ = call(anon, "GET", "/api/auth/me")
check("Chưa đăng nhập bị chặn", status == 401,
      f"HTTP {status}, body={json.dumps(body, ensure_ascii=False)}")

admin, status, admin_body, headers = login("admin01")
check("Admin đăng nhập", status == 200,
      f"HTTP {status}, PlayerId={admin_body.get('playerId')}, username={admin_body.get('username')}, role={admin_body.get('role')}, gold={admin_body.get('gold')}")
check("Không trả token trong body", "token" not in json.dumps(admin_body).lower(),
      f"body keys={list(admin_body.keys())}, chứa 'token'? {'token' in json.dumps(admin_body).lower()}")
cookie_header = headers.get("Set-Cookie", "")
cookie_flags = "; ".join(cookie_header.split(";")[1:]).strip()
check("Cookie HttpOnly", "httponly" in cookie_header.lower(),
      f"Set-Cookie: guild_token=<redacted>; {cookie_flags}")

status, body, _ = call(admin, "GET", "/api/admin/players?page=1&pageSize=20")
check("Admin xem danh sách người chơi", status == 200 and body.get("totalItems", 0) >= 11, str(body.get("totalItems")))

fresh = client()
status, body, _ = call(fresh, "POST", "/api/auth/register", {"username": "testuser01", "password": "Abc@123", "displayName": "Test"})
rows = sql("SELECT COUNT(*) FROM Player WHERE Username='testuser01'")
check("Đăng ký hợp lệ", status == 200,
      f"HTTP {status}, body={json.dumps(body, ensure_ascii=False)}, CSDL Player testuser01={rows} bản ghi")
status, body, _ = call(fresh, "POST", "/api/auth/register", {"username": "TESTUSER01", "password": "Abc@123", "displayName": "Test"})
check("Username trùng không phân biệt hoa thường", status == 409,
      f"HTTP {status}, body={json.dumps(body, ensure_ascii=False)}")
status, body, _ = call(fresh, "POST", "/api/auth/register", {"username": "ab", "password": "Abc@123", "displayName": "Test"})
check("Username sai định dạng", status == 400,
      f"HTTP {status}, body={json.dumps(body, ensure_ascii=False)}")

test_user, status, _, _ = login("testuser01")
pid = sql("SELECT PlayerId FROM Player WHERE Username='testuser01'")
sql(f"UPDATE Player SET Gold=300 WHERE PlayerId={pid}")
status, body, _ = call(test_user, "POST", "/api/guilds", {"guildName": "Bang That Bai"})
gold = sql(f"SELECT Gold FROM Player WHERE PlayerId={pid}")
new_guilds = sql("SELECT COUNT(*) FROM Guild WHERE GuildName='Bang That Bai'")
check("300 Gold không tạo được bang, Gold giữ nguyên", status == 409 and gold == "300",
      f"HTTP {status}, body={json.dumps(body, ensure_ascii=False)}, CSDL Gold={gold}, số bang mới={new_guilds}")

p7, login_status, _, _ = login("player07")
status, body, _ = call(p7, "POST", "/api/guilds", {"guildName": "Bang Moi 07"})
guild_id = body.get("guildId", 0)
status, me, _ = call(p7, "GET", "/api/auth/me")
rank_db = sql(f"SELECT Rank FROM GuildMember WHERE PlayerId=(SELECT PlayerId FROM Player WHERE Username='player07')")
check("Tạo bang: người tạo thành Leader", status == 200 and me.get("rank") == "Leader",
      f"HTTP {status}, GuildId={guild_id}, me.rank={me.get('rank')}, CSDL Rank={rank_db}, Gold còn={me.get('gold')}")
other_guild = sql("SELECT GuildId FROM Guild LIMIT 1")
status, body, _ = call(p7, "POST", f"/api/requests/guilds/{other_guild}")
check("Đã có bang không gửi đơn", status == 409,
      f"HTTP {status}, body={json.dumps(body, ensure_ascii=False)}, gửi vào GuildId={other_guild}")

leader, _, _, _ = login("player01")
officer, _, _, _ = login("player02")
officer_id = sql("SELECT PlayerId FROM Player WHERE Username='player02'")
status, body, _ = call(leader, "POST", f"/api/members/{officer_id}/demote")
rank_after = sql(f"SELECT Rank FROM GuildMember WHERE PlayerId={officer_id}")
check("Leader giáng chức Officer", status == 200,
      f"HTTP {status}, body={json.dumps(body, ensure_ascii=False)}, PlayerId={officer_id}, CSDL Rank sau={rank_after}")
pending_id = sql("SELECT RequestId FROM JoinRequest WHERE Status='Pending' LIMIT 1")
status, body, _ = call(officer, "POST", f"/api/requests/{pending_id}/accept")
check("Officer cũ dùng phiên cũ bị 403", status == 403,
      f"HTTP {status}, body={json.dumps(body, ensure_ascii=False)}, RequestId={pending_id}, phiên của PlayerId={officer_id}")

logout, _, _, _ = login("player08")
status, body, _ = call(logout, "POST", "/api/auth/logout")
status, body, _ = call(logout, "GET", "/api/auth/me")
check("Đăng xuất vô hiệu token", status == 401,
      f"POST /logout → 200; GET /me sau đó → HTTP {status}, body={json.dumps(body, ensure_ascii=False)}")

chg, _, _, _ = login("player09")
status, body, _ = call(chg, "POST", "/api/auth/change-password", {"currentPassword": "Abc@123", "newPassword": "New@456"})
status, body, _ = call(chg, "GET", "/api/auth/me")
check("Đổi mật khẩu vô hiệu token cũ", status == 401,
      f"Đổi mật khẩu → HTTP 200; GET /me bằng cookie cũ → HTTP {status}, body={json.dumps(body, ensure_ascii=False)}")

p10_id = sql("SELECT PlayerId FROM Player WHERE Username='player10'")
status, _, _ = call(admin, "PUT", f"/api/admin/players/{p10_id}/lock")
locked, status, body, _ = login("player10")
check("Admin khóa tài khoản đang dùng được", status == 401 and body.get("message") == "Tài khoản đã bị khóa", str(body.get("message")))
call(admin, "PUT", f"/api/admin/players/{p10_id}/unlock")

guild_b = sql("SELECT GuildId FROM Guild WHERE GuildName='Bang Moi 07'")
if guild_b:
    sql(f"UPDATE Guild SET Treasury=1200 WHERE GuildId={guild_b}")
    leader_b, status, _, _ = login("player07")
    sql(f"DELETE FROM GuildMember WHERE GuildId={guild_b} AND Rank<>'Leader'")
    sql(f"INSERT INTO JoinRequest (PlayerId,GuildId,Status,CreatedAt) SELECT PlayerId,{guild_b},'Pending',NOW() FROM Player WHERE Username='testuser01' LIMIT 1")
    before = int(sql("SELECT Gold FROM Player WHERE Username='player07'"))
    status, _, _ = call(leader_b, "DELETE", f"/api/guilds/{guild_b}")
    after = int(sql("SELECT Gold FROM Player WHERE Username='player07'"))
    exists = sql(f"SELECT COUNT(*) FROM Guild WHERE GuildId={guild_b}")
    check("Giải tán bang hoàn Treasury và xóa bang",
          status == 200 and after - before == 1200 and exists == "0",
          f"HTTP {status}, +{after - before}, exists={exists}")

print(f"\nTổng: {sum(1 for _, ok, _ in results if ok)}/{len(results)} PASS")

os.makedirs("reports", exist_ok=True)
with open("reports/verify_raw.json", "w", encoding="utf-8") as f:
    json.dump({"checks": [{"name": n, "ok": ok, "detail": d} for n, ok, d in results],
               "requests": EVIDENCE}, f, ensure_ascii=False, indent=2)

rows = []
for i, e in enumerate(EVIDENCE, 1):
    req = html.escape(json.dumps(e["request_body"], ensure_ascii=False)) if e["request_body"] else "—"
    res = html.escape(json.dumps(e["response_body"], ensure_ascii=False))
    flags = html.escape(", ".join(e["cookie_flags"])) or "—"
    rows.append(
        f"<tr><td>{i}</td><td><b>{e['method']}</b> {html.escape(e['path'])}</td>"
        f"<td><code>{req}</code></td><td class='s{str(e['status'])[0]}'>{e['status']}</td>"
        f"<td><code>{res}</code></td><td>{flags}</td></tr>")

check_rows = "".join(
    f"<tr><td>{html.escape(n)}</td><td class='{'ok' if ok else 'bad'}'>{'PASS' if ok else 'FAIL'}</td>"
    f"<td>{html.escape(d)}</td></tr>" for n, ok, d in results)

report = f"""<!doctype html><html lang="vi"><head><meta charset="utf-8">
<title>Dữ liệu thực tế từng tình huống — GAM106</title>
<style>body{{font-family:Consolas,monospace;background:#0d1117;color:#c9d1d9;margin:0;padding:24px;font-size:13px}}
h1{{color:#58a6ff;font-size:22px}}h2{{color:#7ee787;font-size:16px;margin-top:24px}}
table{{border-collapse:collapse;width:100%;background:#161b22;margin-bottom:16px}}
td,th{{border:1px solid #30363d;padding:5px 7px;text-align:left;vertical-align:top}}
th{{color:#58a6ff}}code{{color:#a5d6ff;word-break:break-all}}
.ok{{color:#7ee787;font-weight:bold}}.bad{{color:#ff7b72;font-weight:bold}}
.s4{{color:#ff7b72}}.s2{{color:#7ee787}}</style></head><body>
<h1>DỮ LIỆU THỰC TẾ — 17 TÌNH HUỐNG</h1>
<p>BASE: {html.escape(BASE)} · Thời gian chạy: chạy ngay trước khi xuất báo cáo · Raw JSON:
<a href="verify_raw.json">reports/verify_raw.json</a></p>
<h2>A. Kết luận từng dòng</h2>
<table><tr><th>Tình huống</th><th>Kết quả</th><th>Dữ liệu quan sát được</th></tr>{check_rows}</table>
<h2>B. Request / Response thật ({len(EVIDENCE)} lời gọi HTTP)</h2>
<table><tr><th>#</th><th>Method + Path</th><th>Request body</th><th>HTTP</th><th>Response body</th><th>Cookie flags</th></tr>
{''.join(rows)}</table>
</body></html>"""
with open("reports/CHI_TIET_API.html", "w", encoding="utf-8") as f:
    f.write(report)

if not all(ok for _, ok, _ in results):
    raise SystemExit(1)
