# Cố định sequence theo bảng

## Mục đích

Mỗi bảng sinh khóa bằng sequence riêng. Các liên kết dùng lại giá trị khóa đã cấp cho bản ghi được tham chiếu.

## Các file đã sửa

- `backend/DAO/AccountDAO.cs`: bỏ hàm nhận tên sequence qua tham số. Luồng tạo khách hàng gọi trực tiếp `SEQ_CUSTOMERS.NEXTVAL`. Luồng ghi giao dịch dùng `SEQ_TRANSACTIONS`; hai dòng chuyển khoản cùng dùng mã của một giao dịch.
- `backend/DAO/FakeAccountDAO.cs`: cố định sequence trong các lệnh lấy mã khách hàng, giao dịch và lịch sử số dư của DAO dành cho schema cũ.
- `AGENTS.md`: ghi quy ước sử dụng sequence riêng theo bảng cho backend, trigger và migration.

## Kết quả kiểm tra

- Trên Oracle local `HUANBANK@ORCLPDB`, cả bốn mặc định sinh ID khớp với sequence tương ứng: `ACCOUNTS → SEQ_ACCOUNT_IDS`, `ABAC_RULES → SEQ_ABAC_RULE_IDS`, `ROLES → SEQ_ROLE_IDS`, `PERMISSIONS → SEQ_PERMISSION_IDS`. Hai luồng còn lại lấy số ngay trong backend: `CUSTOMERS → SEQ_CUSTOMERS` và `TRANSACTIONS → SEQ_TRANSACTIONS`.
- Không có trigger trên các bảng hiện hành. Các procedure giao dịch của schema cũ có trạng thái `INVALID`; backend đang sử dụng `AccountDAO`.
- `ABAC_RULES` có 14 ID từ 221 đến 234 và 23 liên kết qua `RULE_CODE`. Mốc 221 đến từ việc migration 006 dùng lại sequence sẵn có của chính bảng.
- Các truy vấn kiểm tra chỉ đọc metadata và dữ liệu. Không chạy migration, không gọi `NEXTVAL` để kiểm tra và không đổi khóa chính hiện có.
- Bộ kiểm thử `AccessControlSmoke` chạy thành công. NuGet vẫn báo NU1902 và NU1903 đối với `System.Security.Cryptography.Pkcs` 8.0.1.
