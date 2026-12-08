# Đổi tên các rule ABAC dùng chung

## Mục đích

Bỏ tiền tố role trong mã của các rule được gán cho nhiều role. Những rule dành riêng cho một role tiếp tục dùng mã có tiền tố.

## Các mã đã đổi trong Oracle

| Mã cũ | Mã mới | Role áp dụng |
|---|---|---|
| `C_DEPOSIT_MIN` | `DEPOSIT_MIN` | Customer, VIPCustomer, Admin |
| `A_DEPOSIT_DAILY` | `DEPOSIT_DAILY` | Customer, VIPCustomer, Admin |
| `C_SCOPE` | `OWN_ACCOUNT_SCOPE` | Customer, VIPCustomer |
| `V_AFTER_17` | `TRANSFER_AFTER_17` | Customer, VIPCustomer |
| `C_TRANSFER_MIN` | `TRANSFER_MIN` | Customer, VIPCustomer |
| `C_WITHDRAW_MIN` | `WITHDRAW_MIN` | Customer, VIPCustomer |
| `V_WITHDRAW_DAILY` | `WITHDRAW_DAILY` | Customer, VIPCustomer |

## File và bảng đã sửa

- Đã tạo và chạy `backend/migrations/004_shared_rule_codes.sql` trên schema `HUANBANK`, Oracle local `ORCLPDB`. Script đổi mã trong `ABAC_RULES` và cập nhật khóa ngoại trong `ROLE_ABAC_RULES` trong cùng một giao dịch.
- Đã cập nhật dữ liệu mẫu và kết quả mong đợi trong `backend/tests/AccessControlSmoke/Program.cs`.
- Bảng sao lưu `ABAC_RULES_PRE_SHARE` lưu các mã tại thời điểm trước khi gộp rule.

## Kết quả kiểm tra

- Đối chiếu 14 định nghĩa và 23 liên kết role–rule trước và sau migration. Sau khi quy đổi tên, toàn bộ role, hành động, loại rule, giá trị số, giá trị văn bản, mốc giờ, trạng thái và mô tả đều khớp.
- Cả 7 rule riêng giữ tiền tố của role tương ứng. Chạy lại migration thành công, số rule và số liên kết vẫn lần lượt là 14 và 23.
- Bộ kiểm thử `AccessControlSmoke` chạy thành công. NuGet còn báo cảnh báo NU1902 và NU1903 cho phụ thuộc `System.Security.Cryptography.Pkcs` 8.0.1.
