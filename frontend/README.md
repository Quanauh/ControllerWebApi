# Giao diện HuanBank

Frontend React + TypeScript + Vite cho `HuanBank.Api`. Giao diện dùng API thật, không dùng dữ liệu mẫu.

## Chạy trên máy

Cần Node.js và .NET SDK. Backend cần file `.env` hợp lệ trong `HuanBank.Api/backend` hoặc các biến môi trường tương ứng để kết nối Oracle và ký JWT.

Mở hai cửa sổ terminal tại thư mục `HuanBank.Api`:

```powershell
cd backend
dotnet run --launch-profile http
```

```powershell
cd frontend
npm install
npm run dev
```

Mở địa chỉ Vite in ra terminal, thường là `http://localhost:5173`. Vite chuyển các request `/api/...` sang `http://localhost:5079` theo [vite.config.ts](vite.config.ts). Nếu đổi cổng backend, sửa `target` trong file đó. Lệnh `npm run build` kiểm tra TypeScript và tạo bản build trong `dist`.

## Cấu trúc để đọc code

```text
frontend/
├─ index.html          # Điểm gắn ứng dụng React
├─ vite.config.ts      # Chuyển tiếp /api sang ASP.NET Core khi phát triển
├─ src/
│  ├─ main.tsx         # Khởi tạo React
│  ├─ App.tsx          # Ghép URL với trang và kiểm tra phiên đăng nhập
│  ├─ routes.ts        # Các đường dẫn khớp với endpoint backend
│  ├─ Dashboard.tsx    # Menu chung và dữ liệu tài khoản
│  ├─ pages/           # Giao diện xác thực, tổng quan, lịch sử và giao dịch
│  ├─ components/      # Thương hiệu, số dư ẩn/hiện và danh sách giao dịch
│  ├─ App.css          # Bố cục, màu sắc, responsive
│  ├─ index.css        # Kiểu chữ và reset cơ bản
│  └─ api/
│     ├─ types.ts      # Kiểu dữ liệu API
│     └─ client.ts     # Các hàm gọi API
└─ note/              # Báo cáo và ghi chép về frontend
```

Báo cáo chi tiết về phiên bản giao diện đầu tiên nằm tại [note/BAO_CAO_GIAO_DIEN_FRONTEND.md](note/BAO_CAO_GIAO_DIEN_FRONTEND.md).

Mở `/` để vào `/Auth/Login`. Mỗi màn hình có URL riêng. Chẳng hạn, với tài khoản `12345`, trang lịch sử là `/Account/12345/TransactionHistory` và trang nạp tiền là `/Transaction/12345/Deposit`. Mở trang giao dịch sẽ hiển thị form. Khi người dùng xác nhận, form mới gửi yêu cầu `POST` qua `/api`.

`AuthPage` nhận số tài khoản và mật khẩu rồi gọi `api.login()`. `App` giữ JWT trong bộ nhớ và `Dashboard` tải thông tin tài khoản. Nếu người dùng mở trực tiếp hoặc tải lại trang cần đăng nhập, ứng dụng sẽ yêu cầu đăng nhập rồi quay lại trang đã mở khi tài khoản phù hợp.

`TransactionPage` kiểm tra đầu vào rồi gọi `runTransaction` trong `Dashboard`. Sau khi backend xử lý thành công, ứng dụng quay về trang tổng quan và tải lại số dư, lịch sử.

`input type="date"` trả ngày theo `yyyy-MM-dd`; giao diện chuyển sang `dd/MM/yyyy` vì validator hiện tại của API yêu cầu định dạng đó.

## Lưu ý khi triển khai

Máy chủ frontend cần trả `index.html` cho các URL trang của React Router khi người dùng truy cập trực tiếp hoặc tải lại. Các request bắt đầu bằng `/api/` cần được chuyển tiếp đến backend trước quy tắc này.

`/api` đang được Vite chuyển tiếp chỉ trong chế độ phát triển. Khi triển khai frontend, cần một reverse proxy chuyển `/api` đến backend trên cùng origin, hoặc cấu hình địa chỉ API và CORS phù hợp. Dùng HTTPS ở môi trường triển khai. Cơ chế đăng nhập hiện tại phù hợp để phát triển giao diện; nếu đưa vào dùng thực tế, nên thiết kế lại phiên đăng nhập bằng cookie `HttpOnly` hoặc backend for frontend.
