# Báo cáo giao diện frontend HuanBank

**Ngày lập:** 24/11/2026  
**Phạm vi:** phiên bản giao diện React đầu tiên trong `HuanBank.Api/frontend`.

## 1. Mục tiêu và kết quả

Frontend cung cấp giao diện web để người dùng đăng ký, đăng nhập, xem thông tin tài khoản, xem lịch sử và thực hiện các thao tác chuyển tiền, nạp tiền, rút tiền. Giao diện gọi API ASP.NET Core hiện có trong thư mục `../backend`; không dùng dữ liệu giao dịch giả lập.

Ứng dụng đã được tạo bằng React, TypeScript và Vite. Giao diện có bố cục cho màn hình máy tính và điện thoại. Các biểu tượng dùng thư viện `lucide-react`.

## 2. Các bước đã thực hiện để tạo frontend

1. **Khảo sát backend.** Đọc `AuthController`, `AccountController`, `TransactionController`, các DTO request/response, cấu hình JWT và `launchSettings.json` để xác định endpoint, dữ liệu và cổng chạy API (`http://localhost:5079`).
2. **Tạo khung dự án.** Dùng mẫu `react-ts` của Vite, cài các gói React và `lucide-react`. Vite cung cấp lệnh chạy phát triển `npm run dev`; TypeScript và Vite tạo bản build bằng `npm run build`.
3. **Định nghĩa dữ liệu API.** Tạo [`src/api/types.ts`](../src/api/types.ts) cho `AccountInfo`, `Transaction` và dữ liệu đăng ký. Nhờ đó các màn hình biết rõ tên và kiểu của từng trường.
4. **Tạo lớp gọi API.** Tạo [`src/api/client.ts`](../src/api/client.ts) với một hàm `request()` dùng chung. Hàm này gửi JSON, thêm `Authorization: Bearer <token>` khi cần, đọc phản hồi và chuyển lỗi HTTP thành thông báo cho giao diện. Các hàm `login`, `register`, `account`, `history`, `transfer`, `deposit`, `withdraw` được gom tại đây.
5. **Kết nối frontend với backend khi phát triển.** Cấu hình [`vite.config.ts`](../vite.config.ts) để request bắt đầu bằng `/api` được chuyển đến `http://localhost:5079` và bỏ tiền tố `/api`. Ví dụ `/api/Auth/Login` đến backend thành `/Auth/Login`.
6. **Xây dựng màn hình xác thực.** `AuthScreen` trong [`src/App.tsx`](../src/App.tsx) có biểu mẫu đăng nhập và đăng ký, trạng thái đang gửi, thông báo lỗi và tùy chọn hiện/ẩn mật khẩu. Ngày sinh từ ô chọn ngày được đổi từ `yyyy-MM-dd` sang `dd/MM/yyyy` theo yêu cầu hiện tại của backend.
7. **Xây dựng các màn hình sau đăng nhập.** `Dashboard` tải thông tin tài khoản và lịch sử; hiển thị số dư, thông tin chủ tài khoản và giao dịch gần đây. Thanh điều hướng mở trang lịch sử, chuyển tiền, nạp tiền và rút tiền.
8. **Xử lý biểu mẫu giao dịch.** `TransactionForm` kiểm tra số tiền là số nguyên dương, kiểm tra số dư trước thao tác rút/chuyển và ngăn chuyển cho chính tài khoản đang dùng. Sau khi API báo thành công, giao diện tải lại số dư và lịch sử. Backend vẫn là nơi kiểm tra quyền và quyết định giao dịch hợp lệ.
9. **Thiết kế giao diện.** Viết [`src/App.css`](../src/App.css) cho bố cục, màu sắc, biểu mẫu và màn hình nhỏ; [`src/index.css`](../src/index.css) chứa kiểu chữ và thiết lập chung. Cập nhật `index.html` với ngôn ngữ và tiêu đề HuanBank.
10. **Kiểm tra và sắp xếp thư mục.** Chạy `npm run build` thành công. Kiểm tra trang frontend và đường proxy đến Swagger của backend đều trả HTTP 200. Sau đó chuyển frontend vào `HuanBank.Api/frontend`, mã API vào `HuanBank.Api/backend` và cập nhật README cùng `.gitignore`.

## 3. Cấu trúc chính

```text
HuanBank.Api/
├─ backend/                ASP.NET Core Web API
└─ frontend/
   ├─ index.html           Trang HTML gắn ứng dụng React
   ├─ vite.config.ts       Proxy /api trong môi trường phát triển
   ├─ src/
   │  ├─ main.tsx          Khởi tạo React
   │  ├─ App.tsx           Màn hình, điều hướng, trạng thái
   │  ├─ App.css           Giao diện và responsive
   │  ├─ index.css         Kiểu chung
   │  └─ api/
   │     ├─ client.ts      Hàm gọi API
   │     └─ types.ts       Kiểu dữ liệu
   └─ note/                Các báo cáo frontend
```

`node_modules/` chứa gói đã cài và `dist/` chứa kết quả build; cả hai là thư mục sinh ra, được Git bỏ qua.

## 4. Chức năng và API tương ứng

| Chức năng | Endpoint backend | Màn hình sử dụng |
| --- | --- | --- |
| Đăng nhập | `POST /Auth/Login` | Đăng nhập |
| Đăng ký | `POST /Auth/Register` | Đăng ký |
| Thông tin tài khoản | `GET /Account/{accountNumber}/AccountInfo` | Tổng quan |
| Lịch sử giao dịch | `GET /Account/{accountNumber}/TransactionHistory` | Tổng quan, lịch sử |
| Chuyển tiền | `POST /Transaction/TransferMoney` | Chuyển tiền |
| Nạp tiền | `POST /Transaction/{accountNumber}/Deposit` | Nạp tiền |
| Rút tiền | `POST /Transaction/Withdraw` | Rút tiền |

Luồng đăng nhập: biểu mẫu → `api.login()` → backend trả JWT → React giữ phiên trong bộ nhớ → `Dashboard` dùng JWT để gọi API. Token không được lưu vào `localStorage` hoặc `sessionStorage`; tải lại trang sẽ phải đăng nhập lại.

## 5. Cách chạy và kiểm tra

Mở hai terminal tại `HuanBank.Api`:

```powershell
cd backend
dotnet run --launch-profile http
```

```powershell
cd frontend
npm install
npm run dev
```

Mở địa chỉ Vite in ra terminal, thường là `http://localhost:5173`. Kiểm tra bản build bằng `npm run build` trong `frontend`.

**Đã kiểm tra:** frontend build thành công bằng TypeScript và Vite; frontend và proxy API từng trả HTTP 200. Backend và project `AccessControlSmoke` cũng build thành công sau khi đổi cấu trúc thư mục.

**Chưa kiểm tra:** chưa dùng tài khoản thật để thử toàn bộ luồng đăng nhập và giao dịch; chưa thực hiện kiểm tra trực quan trên trình duyệt. Vì vậy đây là phiên bản giao diện đầu tiên, chưa được xác nhận là hoàn thiện cho môi trường sử dụng thật.

## 6. Lưu ý cho bước tiếp theo

- Khi triển khai, cấu hình chuyển tiếp `/api` đến backend hoặc cấu hình CORS phù hợp; proxy của Vite chỉ hoạt động trong lúc phát triển.
- Dùng HTTPS và thiết kế phiên đăng nhập phù hợp trước khi đưa ứng dụng ngân hàng vào sử dụng thật.
- Sau khi có tài khoản kiểm thử, kiểm tra từng màn hình với các quyền backend thực tế, cả trường hợp thành công lẫn lỗi.
