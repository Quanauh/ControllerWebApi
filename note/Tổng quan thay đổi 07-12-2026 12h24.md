# Đánh lại ID của danh mục quyền

## Mục đích

Migration 006 đã cấp ID 21–26 khi bổ sung lại khóa chính của PERMISSIONS bằng sequence riêng SEQ_PERMISSION_IDS. Migration 009 chỉ đánh lại dải ID của danh mục ABAC_RULES. Lần này điều chỉnh riêng sáu quyền về 1–6 theo đúng thứ tự cũ.

## Thay đổi

Đã tạo và chạy `backend/migrations/010_permission_ids.sql` trên Oracle local `HUANBANK@ORCLPDB`. Migration cập nhật `PERMISSIONS.ID` bằng ID cũ trừ 20 và đặt `SEQ_PERMISSION_IDS` để cấp tiếp từ 7.

## Kiểm tra

Oracle xác nhận các ID từ 1 đến 6 lần lượt thuộc VIEW_BALANCE, VIEW_HISTORY, WITHDRAW, VIEW_ACCOUNT, DEPOSIT và TRANSFER. Đã đối chiếu mã, mô tả của cả sáu quyền và toàn bộ 16 cặp ROLE_ID–PERMISSION_CODE trước/sau. Kết quả khớp. Đã chạy lại migration và kiểm tra sequence vẫn sẵn sàng ở 7.