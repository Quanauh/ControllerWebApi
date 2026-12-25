# Báo cáo cấu trúc backend HuanBank

Backend là một ứng dụng ASP.NET Core chạy trên .NET 10. Frontend gửi yêu cầu HTTP đến ba controller phụ trách đăng nhập, tra cứu tài khoản và giao dịch tiền. Các controller gọi `BankService` để xử lý nghiệp vụ. Khi cần đọc hoặc ghi dữ liệu, service gọi `AccountDAO`, lớp dùng Dapper để thực thi SQL trên Oracle.

## Kiến trúc backend theo tầng

Luồng xử lý nghiệp vụ đi từ **Controller → Service → DAO → Oracle**. Controller làm việc với `IBankService`, còn `BankService` truy cập dữ liệu qua `IAccountDAO`. Khi ứng dụng khởi động, ASP.NET Core dùng cấu hình trong `Program.cs` để cấp các lớp triển khai `BankService` và `AccountDAO` cho từng request. [Program.cs](../backend/main/Program.cs)

### 1. Tầng API (Controller)

| Thư mục | Vai trò |
|---|---|
| [Controllers/](../backend/Controllers) | Khai báo endpoint, nhận tham số, gọi service và trả mã HTTP. |
| [DTOs/](../backend/DTOs) | Tập hợp các kiểu dữ liệu mô tả nội dung API nhận và trả. |
| [DTOs/Requests/](../backend/DTOs/Requests) | Định nghĩa dữ liệu đầu vào như `TransferRequest` với tài khoản nhận và số tiền chuyển. |
| [DTOs/Responses/](../backend/DTOs/Responses) | Định nghĩa dữ liệu trả về khi tra cứu tài khoản, số dư và lịch sử giao dịch. |

`AuthController`, `AccountController` và `TransactionController` tiếp nhận yêu cầu HTTP. Controller đọc tham số đường dẫn hoặc nội dung JSON, gọi service rồi chuyển kết quả nghiệp vụ thành mã HTTP và nội dung phản hồi. Chẳng hạn, khi đăng ký, `AuthController` chuyển DTO `RegisterRequest` thành `RegisterAccountCommand` cho service. Nếu service báo số tài khoản đã tồn tại, controller trả HTTP 409. [AuthController.cs](../backend/Controllers/AuthController.cs) · [DTO yêu cầu](../backend/DTOs/Requests) · [DTO phản hồi](../backend/DTOs/Responses)

### 2. Tầng nghiệp vụ (Service)

| Thư mục | Vai trò |
|---|---|
| [service/](../backend/service) | Chứa hợp đồng `IBankService` và lớp `BankService` điều phối các thao tác tài khoản. |
| [service/Models/](../backend/service/Models) | Mô tả đầu vào và kết quả ở tầng nghiệp vụ, như `RegisterAccountCommand`, `LoginOutcome` và `BusinessResponse`. |
| [Validation/](../backend/Validation) | Kiểm tra dữ liệu đăng ký, số tiền và tài khoản đối ứng trước khi service yêu cầu ghi giao dịch. |
| [enum/](../backend/enum) | Định nghĩa các kết quả mà validator và service trả về, như `RegistrationValidationResult` và `LoginResult`. |

`IBankService` định nghĩa các thao tác mà controller có thể gọi. `BankService` triển khai trình tự xử lý cho từng thao tác và dùng validator để kiểm tra đầu vào. Ví dụ, khi chuyển tiền, service kiểm tra số tiền, tài khoản gửi và nhận có khác nhau hay không, rồi tra cứu sự tồn tại của hai tài khoản qua DAO. Khi các điều kiện này thỏa mãn, service gọi `TryTransferMoney` và chuyển kết quả từ DAO thành `BusinessResponse` cho controller. [IBankService.cs](../backend/service/IBankService.cs) · [BankService.cs](../backend/service/BankService.cs) · [MoneyTransactionValidator.cs](../backend/Validation/MoneyTransactionValidator.cs)

### 3. Tầng truy cập dữ liệu (DAO)

| Thư mục | Vai trò |
|---|---|
| [DAO/](../backend/DAO) | Khai báo các thao tác đọc, ghi qua `IAccountDAO`. Lớp `AccountDAO` triển khai các thao tác này trên Oracle. |
| [DAO/Models/](../backend/DAO/Models) | Chứa dữ liệu đầu vào cho lệnh ghi, các bản ghi ánh xạ từ kết quả SQL và kết quả cập nhật số dư. |

`AccountDAO` triển khai `IAccountDAO`, lấy kết nối Oracle từ lớp `Database` và dùng Dapper để thực thi SQL. Với truy vấn đọc, DAO ánh xạ dòng dữ liệu sang kiểu tương ứng trong `DAO/Models`. Với giao dịch chuyển tiền, DAO khóa hai tài khoản, kiểm tra số dư và hạn mức theo dữ liệu tại thời điểm ghi. Việc trừ tiền, cộng tiền và ghi hai dòng lịch sử nằm trong cùng một transaction Oracle để các thay đổi được commit cùng nhau. [IAccountDAO.cs](../backend/DAO/IAccountDAO.cs) · [AccountDAO.cs](../backend/DAO/AccountDAO.cs) · [Connectdb.cs](../backend/util/Connectdb.cs)

**Dữ liệu trả về qua các tầng.** Khi tra cứu thông tin tài khoản, DAO trả `AccountRecord`, service chuyển thành `AccountDetails`, rồi controller tạo `AccountInfoResponse` và định dạng ngày sinh thành `dd/MM/yyyy` cho frontend. [Model của DAO](../backend/DAO/Models/AccountDataModels.cs) · [Model của service](../backend/service/Models/BankServiceModels.cs) · [AccountController.cs](../backend/Controllers/AccountController.cs)

### Khởi động, hạ tầng và các thành phần dùng chung

| Thư mục | Vai trò |
|---|---|
| [main/](../backend/main) | `Program.cs` đọc cấu hình, đăng ký các lớp triển khai và sắp xếp middleware xác thực, phân quyền trước khi ánh xạ controller. |
| [Properties/](../backend/Properties) | `launchSettings.json` định nghĩa các cấu hình khởi chạy API khi phát triển. |
| [Authorization/](../backend/Authorization) | Khai báo quyền, xử lý policy của endpoint và đánh giá điều kiện giao dịch theo vai trò. |
| [Exceptions/](../backend/Exceptions) | Định nghĩa ngoại lệ trùng số tài khoản, điện thoại và email. DAO phát sinh ngoại lệ khi nhận diện lỗi tương ứng, service chuyển thành kết quả đăng ký. |
| [util/](../backend/util) | `TokenService` cấp JWT cho luồng đăng nhập. Lớp `Database` cung cấp kết nối Oracle cho DAO. |
| [wwwroot/](../backend/wwwroot) | Chứa tài nguyên tĩnh của ứng dụng web. |
| [wwwroot/swagger-ui/](../backend/wwwroot/swagger-ui) | Chứa `custom.css` để định dạng giao diện tài liệu API Swagger. |

Các script Oracle của dự án nằm trong [migrations/](../backend/migrations).

**Xác thực và phân quyền.** Khi đăng nhập thành công, `AuthController` gọi `TokenService` để cấp JWT. Với endpoint yêu cầu quyền, middleware xác thực token và `PermissionHandler` đọc vai trò, quyền và phạm vi tài khoản qua `IAccountDAO` trước khi controller xử lý. Khi ghi giao dịch, DAO dùng `AbacEvaluator` để xét các điều kiện như hạn mức ngay trong transaction. [TokenService.cs](../backend/util/TokenService.cs) · [PermissionRequirement.cs](../backend/Authorization/PermissionRequirement.cs) · [AbacRules.cs](../backend/Authorization/AbacRules.cs)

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

## Cấu hình ứng dụng

Trong môi trường Development, ứng dụng đọc `backend/.env`. Biến `Jwt__Key` chứa khóa ký dài tối thiểu 32 byte UTF-8. Biến `ConnectionStrings__Oracle` cung cấp chuỗi kết nối Oracle. Biến môi trường của tiến trình được ưu tiên nếu trùng tên. Mẫu cấu hình nằm trong [.env.example](../backend/.env.example).
