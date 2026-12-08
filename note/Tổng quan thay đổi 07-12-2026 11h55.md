# Rút gọn bảng ABAC_RULES_PRE_SHARE

## Mục đích

Lưu các liên kết role–rule tại thời điểm sao lưu bằng ba cột: `ID`, `ROLE_ID`, `RULE_CODE`. Mã của rule dùng chung thống nhất với danh mục hiện hành.

## Thay đổi

- Đã tạo và chạy `backend/migrations/008_pre_share_role_codes.sql` trên Oracle local `HUANBANK@ORCLPDB`. Bảng được sửa là `ABAC_RULES_PRE_SHARE`.
- Giữ ID lịch sử, đặt khóa chính trên `ID` và ràng buộc duy nhất trên cặp `(ROLE_ID, RULE_CODE)`. Bỏ bảy cột định nghĩa điều kiện khỏi bảng lịch sử.
- Ánh xạ từng dòng theo role, thao tác, loại điều kiện, giá trị, mốc giờ, trạng thái và mô tả. Ba dòng ID 12, 13 và 14 hiện cùng dùng mã `DEPOSIT_MIN`.
- Backend tiếp tục đọc chính sách hiện hành từ `ABAC_RULES` và `ROLE_ABAC_RULES`. Đã lưu đủ dữ liệu trước khi rút gọn tại `backend/backupsql/008_pre_share_before_1796619307632.json`.

## Kiểm tra

Oracle xác nhận bảng còn đúng ba cột và đủ 23 dòng. Hai ràng buộc khóa đều đang bật. Đối chiếu hai chiều với các cặp role–rule đang áp dụng tại thời điểm migration cho kết quả 0 cặp khác biệt. Đã chạy lại migration thành công.
