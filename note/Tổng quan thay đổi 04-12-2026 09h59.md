# Khóa chính của phiên giao dịch và khóa ghép của bảng liên kết

## Mục đích

Mỗi phiên nạp, rút hoặc chuyển tiền có một mã giao dịch duy nhất. Lịch sử đầy đủ được xếp theo mã tăng dần. Các bảng danh mục có khóa chính ID, còn bảng liên kết dùng khóa ghép và có thể tham chiếu mã nghiệp vụ dễ đọc.

## Thay đổi trên Oracle

Đã chạy cả hai migration trên Oracle local, schema `HUANBANK`, PDB `ORCLPDB`. Đã chạy lại script sau khi hoàn tất để kiểm tra khả năng chạy lại.

| Script | Bảng và thay đổi |
|---|---|
| `backend/migrations/005_transaction_sessions.sql` | `TRANSACTIONS` dùng `TRANSACTION_ID` làm khóa chính và tổ chức dữ liệu theo khóa này (Oracle index-organized table). Mỗi phiên có một dòng. `TRANSACTION_ENTRIES` dùng khóa ghép `(TRANSACTION_ID, ACCOUNT_NUMBER)` và lưu số dư trước, sau cùng thời điểm ghi của từng tài khoản. `TRANSACTIONS_PRE_005` là bảng gốc được giữ ở chế độ chỉ đọc. |
| `backend/migrations/006_catalog_id_keys.sql` | Bổ sung ID từ sequence hiện có cho `ABAC_RULES` và `PERMISSIONS`, đặt ID làm khóa chính và đặt mã nghiệp vụ làm khóa duy nhất. Khóa ngoại trong `ROLE_ABAC_RULES` và `ROLE_PERMISSIONS` tham chiếu các mã đó. |

Đã kiểm tra các khóa ghép của `ACCOUNT_ROLES`, `ROLE_ABAC_RULES`, `ROLE_PERMISSIONS` và `TRANSACTION_ENTRIES`. Mỗi bảng này chỉ lưu khóa của các đối tượng được liên kết, cùng thuộc tính của liên kết nếu có. `ACCOUNTS`, `CUSTOMERS` và `ROLES` đã có khóa chính `ID`.

## Thay đổi trong ứng dụng

- `backend/DAO/AccountDAO.cs` ghi phiên, bút toán và cập nhật số dư trong cùng một transaction Oracle. Hạn mức chuyển tiền theo ngày đếm phiên của tài khoản gửi. Truy vấn lịch sử lấy số dư và thời điểm của đúng tài khoản, trả về mã phiên và sắp tăng dần theo mã.
- `backend/DAO/Models/AccountDataModels.cs`, `backend/service/BankService.cs`, `backend/service/Models/BankServiceModels.cs`, `backend/Controllers/AccountController.cs` và `backend/DTOs/Responses/AccountResponses.cs` truyền trường `transactionId` đến client. `backend/DAO/FakeAccountDAO.cs` cũng ánh xạ mã giao dịch ở đường đọc lịch sử.
- `frontend/src/api/types.ts`, `frontend/src/Dashboard.tsx` và `frontend/src/components/TransactionList.tsx` dùng mã giao dịch làm khóa từng mục. Danh sách lịch sử đầy đủ giữ thứ tự mã tăng dần từ API. Danh sách rút gọn ở trang tổng quan lấy 5 mã gần nhất, mã lớn nhất trước.
- `backend/migrations/inspect_transactions.sql` chứa truy vấn dùng trực tiếp trong SQL Developer với `ORDER BY TRANSACTION_ID ASC`. Oracle chỉ bảo đảm thứ tự kết quả khi truy vấn chỉ định `ORDER BY`.

## Kết quả kiểm tra

- Đã đối chiếu hai chiều toàn bộ 142 dòng lịch sử cũ với dữ liệu dựng lại từ 98 phiên và 142 bút toán. Có 39 phiên nạp, 15 phiên rút và 44 phiên chuyển. Cả 9 phiên chuyển cũ có hai thời điểm ghi khác nhau đều giữ được thời điểm riêng của mỗi phía.
- Kiểm tra qua HTTP bằng hai tài khoản thử. Nạp 12.000 ₫, chuyển 5.000 ₫ và rút 3.000 ₫ thành công. Lịch sử hai bên trả cùng mã phiên chuyển, đúng chiều, đúng tài khoản đối ứng, số dư trước/sau và thứ tự mã tăng dần.
- Đã dọn hai tài khoản thử và ba giao dịch thử. Đối chiếu lại số dư, liên kết tài khoản–role, role–quyền và role–rule với dữ liệu trước migration. Tất cả khớp. Oracle đã cấp số sequence cho dữ liệu thử nên các số đó có thể bị bỏ qua.
- Bộ kiểm thử `AccessControlSmoke` và build frontend đều thành công. NuGet còn báo NU1902 và NU1903 cho phụ thuộc `System.Security.Cryptography.Pkcs` phiên bản 8.0.1.
