# Khôi phục thiết kế một bảng giao dịch

## Mục đích

Quay lại thiết kế ban đầu của `TRANSACTIONS`, bỏ cột `ID` và đọc lịch sử theo `TRANSACTION_ID` tăng dần. Một lần chuyển tiền gồm một dòng gửi và một dòng nhận mang cùng mã giao dịch.

## Các thay đổi

- Đã chạy `backend/migrations/007_restore_transaction_rows.sql` trên Oracle local, schema `HUANBANK`, PDB `ORCLPDB`. Script đối chiếu lịch sử đang dùng với bảng gốc trên cả tám cột nghiệp vụ và số dòng, kiểm tra hai chiều trước khi chuyển tên bảng. Đã kiểm tra không có dòng giao dịch mới ngoài 142 dòng gốc tại thời điểm này.
- `TRANSACTIONS_PRE_005` trở lại tên `TRANSACTIONS`. Đã gỡ bảng phiên và bảng `TRANSACTION_ENTRIES` của thiết kế tách bảng, bỏ cột `ID` và khóa chính gắn với cột đó. Bảng có lại hai khóa ngoại tài khoản và chỉ mục tính hạn mức ngày của thiết kế ban đầu.
- `backend/DAO/AccountDAO.cs` ghi giao dịch trực tiếp vào `TRANSACTIONS`. Chuyển tiền ghi `TRANSFER_OUT` và `TRANSFER_IN` trong cùng transaction Oracle với việc cập nhật số dư. Nạp và rút ghi một dòng. Hạn mức chuyển ngày tính trên `TRANSFER_OUT`. Lịch sử đọc trực tiếp từ bảng và dùng `ORDER BY TRANSACTION_ID ASC`.
- `backend/migrations/inspect_transactions.sql` hiển thị đủ tám cột, sắp xếp theo mã tăng dần và hiển thị dòng gửi trước dòng nhận khi mã trùng. Tab Data trong SQL Developer dùng cấu hình Sort của chính tab đó.

## Kết quả kiểm tra

- Schema còn một bảng giao dịch nghiệp vụ là `TRANSACTIONS`. Đếm được 142 dòng thuộc 98 giao dịch, gồm 39 dòng nạp, 15 dòng rút, 44 dòng gửi và 44 dòng nhận. Hai tổng kiểm tra dữ liệu trên tám cột khớp với trước migration. Số dư của cả tám tài khoản cũng khớp.
- Đọc lịch sử qua DAO thực cho cả sáu tài khoản có giao dịch, đối chiếu thứ tự toàn bộ 142 dòng với kết quả Oracle sắp theo mã. Đã kiểm tra đăng nhập và đọc lịch sử rỗng qua HTTP.
- Thử chèn hai dòng chuyển khoản cùng mã trong Oracle và rollback. Không dùng thêm số sequence cho phép thử. Bộ kiểm thử `AccessControlSmoke` chạy thành công. Migration chạy lại thành công.
