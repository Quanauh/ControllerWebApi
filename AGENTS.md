# Báo cáo thay đổi

Mỗi lần chỉnh sửa mã nguồn hoặc cơ sở dữ liệu của dự án, tạo một báo cáo Markdown bằng tiếng Việt trong thư mục `note/` ở gốc repo. Nếu cùng một yêu cầu sửa cả code và database, ghi chung vào một báo cáo.

Đặt tên theo mẫu `Tổng quan thay đổi DD-MM-YYYY HHhmm.md`, dùng thời điểm hoàn tất theo giờ Việt Nam (UTC+7). Nếu tên đã tồn tại trong cùng phút, thêm giây vào tên để giữ cả hai báo cáo.

Trong báo cáo, ghi mục đích, các file hoặc bảng đã sửa và kết quả kiểm tra. Nếu liên quan đến migration, ghi rõ script đã được chuẩn bị hay đã chạy trên database nào. Đính kèm liên kết tới báo cáo trong phản hồi hoàn tất.

# Sequence trong Oracle

Mỗi sequence cấp mã cho một bảng duy nhất. Khi viết lệnh INSERT, trigger hoặc migration, dùng sequence của chính bảng đích. Khi ghi khóa ngoại, dùng khóa đã cấp của bản ghi được tham chiếu.
