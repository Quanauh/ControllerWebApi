# Đánh lại ID rule và bổ sung khóa chính cho từng dòng giao dịch

## Mục đích và nguyên nhân

Migration 003 bỏ ID của danh mục. Migration 006 bổ sung lại ID và gọi NEXTVAL của SEQ_ABAC_RULE_IDS cho các dòng đã có. Sequence của bảng vẫn tiếp tục từ lần sử dụng trước, dẫn đến dải 221–234. Đây là sequence riêng của ABAC_RULES.

## Các file và đối tượng đã sửa

- Đã chạy `backend/migrations/009_dedicated_sequences_and_transaction_pk.sql` trên Oracle local `HUANBANK@ORCLPDB`, sau đó chạy lại thành công. Trong ABAC_RULES, ID mới bằng ID cũ trừ 220 cho cả 14 dòng đang có. SEQ_ABAC_RULE_IDS được đặt để cấp tiếp từ 15. ROLE_ABAC_RULES liên kết qua RULE_CODE.
- ABAC_RULES_PRE_SHARE dùng sequence riêng SEQ_ABAC_PRE_SHARE_IDS cho bản ghi mới, bắt đầu từ 24. Các bảng nối có khóa ghép sử dụng khóa của các đối tượng đã tồn tại.
- TRANSACTIONS có thêm ID với khóa chính PK_TRANSACTIONS_ROW. 147 dòng cũ được cấp ID từ 1 đến 147 theo TRANSACTION_ID, ưu tiên dòng gửi trước dòng nhận. SEQ_TRANSACTIONS tiếp tục cấp mã riêng cho bảng; đã gỡ SEQ_TRANSACTION_ROW_IDS sau khi kiểm tra phụ thuộc và các giá trị mặc định.
- `backend/DAO/AccountDAO.cs` lấy một giá trị SEQ_TRANSACTIONS cho mỗi dòng mới. ID của dòng đầu là mã giao dịch mới; dòng nhận lấy ID riêng và dùng lại mã giao dịch của dòng gửi. Các số sequence phục vụ phiên cũ đã vượt 147 nên ID tiếp theo có thể cách dải đã đánh lại.
- `backend/migrations/inspect_transactions.sql` hiển thị cả mã phiên và ID từng dòng.

## Kết quả kiểm tra

- Oracle xác nhận 14 ID từ 1 đến 14, sequence rule sẵn sàng từ 15 và khóa chính trên TRANSACTIONS.ID ở trạng thái ENABLED. Giữ đủ 147 dòng, 147 ID duy nhất và 102 mã giao dịch. Phiên 221 có dòng gửi ID 146 và dòng nhận ID 147.
- Đối chiếu cấu hình từng rule, 23 liên kết role–rule và dữ liệu PRE_SHARE trước/sau. Số lượng và tổng kiểm tra của lịch sử giao dịch cùng số dư tài khoản đều khớp.
- Kiểm thử AccessControlSmoke thành công. Đã gọi hàm ghi giao dịch của backend với Oracle trong transaction thử, xác minh hai dòng có ID riêng và cùng TRANSACTION_ID rồi rollback. Các số sequence đã cấp trong quá trình kiểm tra có thể tạo khoảng trống. Build báo NU1902/NU1903 ở dependency System.Security.Cryptography.Pkcs 8.0.1.
- Tiến trình API Debug đang chạy lúc kiểm tra dùng được cột ID mới qua mặc định Oracle. Hàm ghi mới đã được build và kiểm tra ở cấu hình Release.
