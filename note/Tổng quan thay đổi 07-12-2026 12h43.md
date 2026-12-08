# Trang chủ sau đăng nhập và log thao tác tài khoản

## Mục đích

Sau khi đăng nhập thành công, người dùng vào trang chủ của chính mình. Trang chủ hiển thị số tài khoản từ phiên đăng nhập và các thao tác có thể chọn. Dữ liệu tài khoản, lịch sử và số dư được tải khi người dùng chọn xem.

## Các file đã sửa

| File | Thay đổi |
| --- | --- |
| `frontend/src/routes.ts`, `frontend/src/App.tsx` | Thêm đường dẫn trang chủ và chuyển đến đó sau khi đăng nhập, kể cả khi trước đó người dùng mở một liên kết yêu cầu đăng nhập. |
| `frontend/src/pages/HomePage.tsx` | Thêm trang chủ với các liên kết xem thông tin, xem lịch sử, chuyển, nạp và rút tiền. |
| `frontend/src/Dashboard.tsx`, `frontend/src/pages/dashboardData.ts` | Tách yêu cầu theo trang đang xem. Mỗi lần mở trang thông tin hoặc lịch sử chỉ gửi một yêu cầu, kể cả trong React StrictMode. Sau giao dịch thành công, trở lại trang chủ kèm thông báo. |
| `frontend/src/pages/OverviewPage.tsx` | Trang thông tin chỉ hiển thị và làm mới thông tin của tài khoản được chọn. |
| `frontend/src/pages/TransactionPage.tsx`, `frontend/src/api/client.ts` | Thêm nút xem số dư trên biểu mẫu. Người dùng có thể thực hiện giao dịch ngay khi chưa xem số dư. Backend kiểm tra số dư khi xử lý rút hoặc chuyển tiền. |
| `backend/Controllers/AccountController.cs`, `backend/service/BankService.cs` | Ghi “Xem số dư” tại API xem số dư. Khi nạp tiền, việc đọc số dư để trả về trong kết quả không ghi thêm hành động xem. Chỉ ghi “Xem thông tin” thành công sau khi tìm thấy bản ghi. |

## Kết quả kiểm tra

- Build frontend và chạy lint thành công.
- Bộ kiểm tra phân quyền `AccessControlSmoke` chạy thành công ở cấu hình Release. NuGet báo NU1902 và NU1903 cho phiên bản hiện có của `System.Security.Cryptography.Pkcs` (8.0.1).
- Chạy Chrome với frontend ở chế độ phát triển, bật StrictMode, dùng API giả lập và đếm từng request. Mở liên kết lịch sử khi chưa đăng nhập, sau đó đăng nhập chỉ gửi một POST đăng nhập và vào trang chủ. Vào lại trang chủ không gửi request nghiệp vụ.
- Mỗi lần chọn xem thông tin, chọn tài khoản khác, mở lịch sử hoặc bấm làm mới chỉ gửi một GET đến API tương ứng. Bấm xem số dư gửi một GET số dư.
- Mở từng biểu mẫu chuyển, nạp và rút tiền không gửi request nghiệp vụ. Sau khi xác nhận, mỗi biểu mẫu gửi một POST giao dịch và trở về trang chủ với thông báo thành công.
- Các phép thử không dùng tài khoản thật hoặc kết nối Oracle. Không thay đổi bảng hay chạy migration.
