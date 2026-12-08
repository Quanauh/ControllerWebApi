# HuanBank

```text
HuanBank.Api/
├─ backend/   ASP.NET Core Web API
└─ frontend/  React + TypeScript + Vite
```

## Khóa chính và bảng liên kết

`ACCOUNTS`, `ROLES`, `CUSTOMERS` và `TRANSACTIONS` dùng khóa chính `ID`. Hai bảng cấu hình dùng mã ổn định làm khóa chính: `PERMISSIONS.PERMISSION_CODE` và `ABAC_RULES.RULE_CODE`. Mở tab **Data** của bảng liên kết trong SQL Developer để đọc trực tiếp mã quyền hoặc mã quy tắc. Chạy [inspect_access_links.sql](backend/migrations/inspect_access_links.sql) bằng F5 để xem thêm tên role, số tài khoản và mô tả.

| Bảng liên kết | Khóa chính ghép từ hai khóa ngoại |
| --- | --- |
| `ACCOUNT_ROLES` | `(ACCOUNT_ID, ROLE_ID)` |
| `ROLE_PERMISSIONS` | `(ROLE_ID, PERMISSION_CODE)` |
| `ROLE_ABAC_RULES` | `(ROLE_ID, RULE_CODE)` |

[Migration 003](backend/migrations/003_link_table_keys.sql) áp dụng sau migration 001 và 002. Tạm dừng ghi dữ liệu và sao lưu hai bảng cấu hình cùng ba bảng liên kết trước khi chạy. Script chuyển từng liên kết từ ID sang mã tương ứng trước khi bỏ cột cũ. Các bảng chính tiếp tục dùng ID và một tài khoản vẫn có thể có nhiều role.

## Chạy dự án

Mở hai terminal ở thư mục này:

```powershell
cd backend
dotnet run --launch-profile http
```

```powershell
cd frontend
npm install
npm run dev
```

API chạy tại `http://localhost:5079` theo `backend/Properties/launchSettings.json`. Vite thường chạy tại `http://localhost:5173` và chuyển `/api/...` đến API qua `frontend/vite.config.ts`.

Backend đọc `.env` trong chính thư mục `backend` khi chạy ở chế độ Development. File này đã được chuyển cùng backend và được Git bỏ qua. Hướng dẫn cấu trúc và luồng dữ liệu của giao diện nằm trong [frontend/README.md](frontend/README.md).
