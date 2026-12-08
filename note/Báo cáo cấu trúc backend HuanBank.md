# Báo cáo cấu trúc backend HuanBank

Backend là một ứng dụng ASP.NET Core chạy trên .NET 10. Frontend gửi yêu cầu HTTP đến ba controller phụ trách đăng nhập, tra cứu tài khoản và giao dịch tiền. Các controller gọi `BankService` để xử lý nghiệp vụ. Khi cần đọc hoặc ghi dữ liệu, service gọi `AccountDAO`, lớp dùng Dapper để thực thi SQL trên Oracle.

## Các lớp và tệp chính

| Khi cần tìm hiểu | Tệp hoặc thư mục | Trách nhiệm |
|---|---|---|
| API khởi động với cấu hình nào? | [main/Program.cs](../backend/main/Program.cs) | Đọc cấu hình, đăng ký các service, thiết lập xác thực JWT, phân quyền và ánh xạ các controller. Bật Swagger UI trong môi trường Development. |
| Frontend gửi và nhận dữ liệu gì? | [DTOs/Requests](../backend/DTOs/Requests), [DTOs/Responses](../backend/DTOs/Responses), [Controllers](../backend/Controllers) | DTO mô tả các trường dữ liệu. Controller xác định phương thức HTTP, đường dẫn, mã trạng thái và nội dung phản hồi. Một số phản hồi, như kết quả đăng nhập, được tạo trực tiếp trong controller. |
| Ai kiểm tra dữ liệu và điều phối giao dịch? | [Validation](../backend/Validation), [service/BankService.cs](../backend/service/BankService.cs) | Validator kiểm tra thông tin đăng ký và yêu cầu giao dịch. Service kết hợp kết quả kiểm tra với dữ liệu tài khoản để quyết định bước tiếp theo. |
| Hệ thống cấp token và xét quyền ở đâu? | [util/TokenService.cs](../backend/util/TokenService.cs), [Authorization](../backend/Authorization) | Token xác định tài khoản đăng nhập. Quyền của vai trò quyết định tài khoản được thực hiện thao tác nào. Quy tắc theo thuộc tính xét thêm phạm vi tài khoản và các điều kiện giao dịch. |
| Câu SQL và ranh giới giao dịch nằm ở đâu? | [DAO/AccountDAO.cs](../backend/DAO/AccountDAO.cs), [util/Connectdb.cs](../backend/util/Connectdb.cs) | Lớp Database mở kết nối Oracle. AccountDAO truy vấn tài khoản, vai trò, quy tắc và lịch sử, đồng thời quản lý transaction khi cập nhật số dư. |
| Theo dõi thay đổi cấu trúc dữ liệu ở đâu? | [migrations](../backend/migrations) | Các script đánh số ghi lại thay đổi về phân quyền, khóa và giao dịch. Hai script có tiền tố `inspect_` phục vụ việc kiểm tra dữ liệu và liên kết. |

## Các đường dẫn frontend gọi

| Phương thức và đường dẫn | Chức năng |
|---|---|
| `POST /Auth/Register` | Tạo tài khoản. Trả HTTP 201 khi thành công và 409 nếu số tài khoản, điện thoại hoặc email đã tồn tại. |
| `POST /Auth/Login` | Kiểm tra thông tin đăng nhập và vai trò. Khi thành công, trả JWT cùng hai cờ quyền xem và nạp tiền cho tài khoản khác. |
| `GET /Account/{accountNumber}/AccountInfo` | Đọc thông tin tài khoản theo phạm vi được cấp. |
| `GET /Account/{accountNumber}/Balance` | Đọc số dư của tài khoản trên đường dẫn. |
| `GET /Account/{accountNumber}/TransactionHistory` | Đọc lịch sử giao dịch của tài khoản trên đường dẫn. |
| `POST /Transaction/{accountNumber}/Deposit` | Nạp tiền vào tài khoản trên đường dẫn. Kết quả thành công có số dư mới. |
| `POST /Transaction/Withdraw` | Rút tiền từ tài khoản xác định qua JWT. |
| `POST /Transaction/TransferMoney` | Chuyển tiền từ tài khoản xác định qua JWT đến tài khoản nhận trong nội dung yêu cầu. |

## Theo dấu một giao dịch chuyển tiền

1. Frontend gửi JWT, tài khoản nhận và số tiền. Middleware xác minh token, kiểm tra vai trò đang hoạt động rồi xét quyền chuyển tiền. Tài khoản gửi được lấy từ danh tính đã xác thực. [Program.cs](../backend/main/Program.cs) · [PermissionRequirement.cs](../backend/Authorization/PermissionRequirement.cs)
2. Controller chuyển dữ liệu sang `BankService.TransferMoney`. Service kiểm tra số tiền, trường hợp tự chuyển và sự tồn tại của hai tài khoản trước khi gọi DAO. [TransactionController.cs](../backend/Controllers/TransactionController.cs) · [BankService.cs](../backend/service/BankService.cs)
3. Trong một transaction Oracle, `TryTransferMoney` kiểm tra số dư, quyền và hạn mức áp dụng tại thời điểm giao dịch. Khi hợp lệ, DAO cập nhật hai số dư, ghi một dòng `TRANSFER_OUT` và một dòng `TRANSFER_IN` liên kết với nhau, rồi mới commit. Nhờ đó hai phía của giao dịch được ghi cùng nhau. [AccountDAO.cs](../backend/DAO/AccountDAO.cs) · [AbacRules.cs](../backend/Authorization/AbacRules.cs)
4. Controller trả HTTP 200 khi thành công, 400 khi số tiền sai hoặc thiếu số dư, 403 khi quy tắc từ chối và 404 khi không tìm thấy tài khoản. Nếu có lỗi hệ thống ngoài dự kiến, middleware trả HTTP 500 kèm `traceId` để đối chiếu với log. [TransactionController.cs](../backend/Controllers/TransactionController.cs) · [Program.cs](../backend/main/Program.cs)

## Cấu hình khi chạy trên máy

Trong môi trường Development, ứng dụng đọc `backend/.env`. Biến `Jwt__Key` chứa khóa ký dài tối thiểu 32 byte UTF-8. Biến `ConnectionStrings__Oracle` cung cấp chuỗi kết nối Oracle. Biến môi trường của tiến trình được ưu tiên nếu trùng tên. Mẫu cấu hình nằm trong [.env.example](../backend/.env.example).

Từ thư mục gốc của repo, chạy `dotnet build backend/HuanBank.Api.csproj` để biên dịch và `dotnet run --project backend/HuanBank.Api.csproj` để khởi động. Trong Development, mở đường dẫn `/swagger` tại địa chỉ ứng dụng in ra. Serilog ghi log theo ngày tại `logs/log_.txt` với ngày được thêm vào tên tệp. [Cấu hình khởi chạy](../backend/Properties/launchSettings.json) · [Cấu hình ứng dụng](../backend/main/Program.cs)
