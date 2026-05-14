# Chạy VanLocWeb trên máy (Windows)

Hướng dẫn này giải thích cách chạy dự án **VanLocWeb** (ASP.NET Core) trên Windows, sử dụng máy chủ **PostgreSQL** cục bộ.

---

## ✅ Yêu cầu trước

1. **.NET SDK (8.0+)**
   - Kiểm tra cài đặt:
     ```powershell
     dotnet --info
     ```

2. **PostgreSQL (18.x)**
   - Cài đặt từ https://www.postgresql.org/download/windows/
   - Đảm bảo PostgreSQL đang chạy.
   - Xác nhận `psql` có sẵn:
     ```powershell
     "C:\Program Files\PostgreSQL\18\bin\psql.exe" --version
     ```

---

## 🗂️ Thiết lập dự án (một lần)

1. Mở PowerShell trong thư mục dự án:
   ```powershell
   cd "c:\Users\hp\Downloads\VanLocWeb-main\VanLocWeb-main"
   ```

2. Khôi phục gói NuGet:
   ```powershell
   dotnet restore "VanLocWeb-main.sln"
   ```

---

## 🧩 Thiết lập PostgreSQL cho ứng dụng

Ứng dụng cần một cơ sở dữ liệu **`vanloc`** và một tài khoản PostgreSQL để kết nối.

### 1) Khởi động PostgreSQL (nếu chưa chạy)

Nếu PostgreSQL đã cài nhưng chưa chạy, khởi động:

```powershell
& "C:\Program Files\PostgreSQL\18\bin\pg_ctl.exe" -D "C:\Program Files\PostgreSQL\18\data" start
```

### 2) Thiết lập mật khẩu cố định cho user `postgres` (chỉ làm 1 lần)

```powershell
$env:PGPASSWORD = "postgres123!"
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -c "ALTER USER postgres WITH PASSWORD 'postgres123!';"
Remove-Variable PGPASSWORD -ErrorAction SilentlyContinue
```

### 3) Tạo cơ sở dữ liệu `vanloc`

```powershell
$env:PGPASSWORD = "postgres123!"
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -c "CREATE DATABASE vanloc;"
Remove-Variable PGPASSWORD -ErrorAction SilentlyContinue
```

---

## 🚀 Chạy ứng dụng (PostgreSQL)

Thiết lập chuỗi kết nối và chạy ứng dụng:

```powershell
cd "c:\Users\hp\Downloads\VanLocWeb-main\VanLocWeb-main"
$env:DATABASE_URL = "postgres://postgres:postgres123!@localhost:5432/vanloc"
dotnet run --project "VanLocWeb.csproj"
```

Mở trình duyệt truy cập:

- http://localhost:5067

> Ứng dụng sẽ tự động áp dụng các migration EF Core khi khởi động.

---

## 🧪 Xác nhận PostgreSQL đang được sử dụng

Chạy:

```powershell
$env:PGPASSWORD='postgres123!'
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -d vanloc -c "SELECT tablename FROM pg_tables WHERE schemaname='public' ORDER BY tablename;"
Remove-Variable PGPASSWORD -ErrorAction SilentlyContinue
```

Bạn sẽ thấy các bảng như `AdminUsers`, `NewsItems`, `SiteStats`, v.v.

---

## ⚠️ Nếu PostgreSQL không khả dụng

Ứng dụng có fallback dùng **SQLite** (file `vanloc.db` trong thư mục gốc). Điều này hữu ích để thử nghiệm nhanh, nhưng môi trường production nên dùng PostgreSQL.

---

## 🧠 Ghi chú nhanh

- Thông tin admin mặc định (tạo khi chạy lần đầu):
  - **Username:** `admin`
  - **Password:** `admin123`

- Muốn đổi mật khẩu hoặc cấu hình database, chỉnh biến môi trường `DATABASE_URL`.

---

Nếu bạn muốn, mình có thể cung cấp thêm script PowerShell tự động thiết lập PostgreSQL và chạy ứng dụng chỉ với 1 lệnh.
