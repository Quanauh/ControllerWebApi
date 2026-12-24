# Báo cáo thiết kế cơ sở dữ liệu HuanBank

Cơ sở dữ liệu dùng Oracle Database 21c Enterprise Edition, với schema `HUANBANK` trong PDB `ORCLPDB`.

HuanBank tổ chức dữ liệu thành ba phần chính. Hồ sơ khách hàng liên kết với tài khoản giữ số dư hiện tại. Nhật ký giao dịch ghi biến động riêng của từng tài khoản. Phân quyền kết hợp vai trò, quyền thao tác và điều kiện áp dụng. Trong **10 bảng** hiện có, 9 bảng phục vụ mô hình đang dùng và 1 bảng lưu liên kết phân quyền lịch sử.

## 1. Bản đồ các bảng

Số dòng trong bảng tính đến ngày 08/12/2026. PK là khóa chính. UK là khóa duy nhất ngoài khóa chính.

| Bảng | Số dòng | Khóa và ý nghĩa |
|---|---:|---|
| `CUSTOMERS` | 9 | PK `ID`. Hồ sơ gồm họ tên, điện thoại, email, ngày sinh và địa chỉ. Điện thoại và email bắt buộc, mỗi cột có một UK riêng. |
| `ACCOUNTS` | 9 | PK `ID`, UK `ACCOUNT_NUMBER`. Gắn tài khoản với khách hàng qua `CUSTOMER_ID`. Lưu mật khẩu, số dư, trạng thái và ngày tạo. |
| `TRANSACTIONS` | 147 | PK `ID` định danh từng dòng. `TRANSACTION_ID` nhóm các dòng thuộc cùng một nghiệp vụ. Mỗi dòng lưu tài khoản, tài khoản đối ứng nếu có, loại, số tiền, số dư trước/sau và thời điểm. |
| `ROLES` | 3 | PK `ID`, UK `ROLE_NAME`. Danh mục vai trò và mô tả. |
| `PERMISSIONS` | 6 | PK `ID`, UK `PERMISSION_CODE`. Danh mục quyền thao tác và mô tả. |
| `ABAC_RULES` | 14 | PK `ID`, UK `RULE_CODE`. Mỗi quy tắc có hành động, loại điều kiện, tham số số hoặc chữ, phút bắt đầu nếu có, cờ kích hoạt và mô tả. |
| `ACCOUNT_ROLES` | 9 | PK ghép `(ACCOUNT_ID, ROLE_ID)`. Mỗi dòng gán một vai trò cho một tài khoản. |
| `ROLE_PERMISSIONS` | 16 | PK ghép `(ROLE_ID, PERMISSION_CODE)`. Gán quyền thao tác cho vai trò. |
| `ROLE_ABAC_RULES` | 23 | PK ghép `(ROLE_ID, RULE_CODE)`. Cho phép nhiều vai trò dùng lại cùng một định nghĩa quy tắc. |
| `ABAC_RULES_PRE_SHARE` | 23 | PK `ID`, UK `(ROLE_ID, RULE_CODE)`. Lưu các liên kết lịch sử trước khi dùng chung quy tắc. Bảng này không có FK và nằm ngoài truy vấn xét quyền của API. |

## 2. Quan hệ và cách dùng khóa

Sơ đồ thể hiện đủ 9 khóa ngoại (FK) của schema. Cả 9 đều ở trạng thái `ENABLED / VALIDATED` và dùng `NO ACTION` khi xóa. Oracle sẽ chặn việc xóa bản ghi cha khi còn bản ghi con tham chiếu.

```mermaid
erDiagram
    CUSTOMERS ||--o{ ACCOUNTS : "ID → CUSTOMER_ID"
    ACCOUNTS ||--o{ TRANSACTIONS : "ACCOUNT_NUMBER → ACCOUNT_NUMBER"
    ACCOUNTS o|--o{ TRANSACTIONS : "ACCOUNT_NUMBER → COUNTERPART_ACCOUNT_NUMBER"
    ACCOUNTS ||--o{ ACCOUNT_ROLES : "ID → ACCOUNT_ID"
    ROLES ||--o{ ACCOUNT_ROLES : "ID → ROLE_ID"
    ROLES ||--o{ ROLE_PERMISSIONS : "ID → ROLE_ID"
    PERMISSIONS ||--o{ ROLE_PERMISSIONS : "PERMISSION_CODE → PERMISSION_CODE"
    ROLES ||--o{ ROLE_ABAC_RULES : "ID → ROLE_ID"
    ABAC_RULES ||--o{ ROLE_ABAC_RULES : "RULE_CODE → RULE_CODE"
```

Một khách hàng có thể sở hữu nhiều tài khoản vì `ACCOUNTS.CUSTOMER_ID` là FK bắt buộc và có thể lặp. Luồng đăng ký hiện tại tạo khách hàng, tạo tài khoản với số dư 0, rồi gán vai trò `Customer` trong cùng một giao dịch Oracle.

Khi nối bảng, cần chọn đúng loại khóa. Bảng gán vai trò tham chiếu **ID nội bộ của tài khoản**, còn hai cột tài khoản trong nhật ký tham chiếu **số tài khoản**. Tương tự, bảng gán quyền và bảng gán quy tắc tham chiếu **mã nghiệp vụ** của danh mục. Ba PK ghép ngăn việc gán trùng cùng một cặp. [Mã truy cập dữ liệu](../backend/DAO/AccountDAO.cs)

## 3. Số dư và nhật ký giao dịch

`ACCOUNTS.BALANCE` giữ số dư hiện tại để API đọc trực tiếp. Trong `TRANSACTIONS`, các cột `AMOUNT`, `BALANCE_BEFORE` và `BALANCE_AFTER` cùng dùng `NUMBER(18,2)` như số dư tài khoản. `TRANSACTION_DATE` dùng `TIMESTAMP(6)`, mặc định `SYSTIMESTAMP`. Khi ghi qua API, backend lấy giờ nghiệp vụ UTC+7 từ Oracle và dùng cùng thời điểm đó để tính hạn mức ngày và ghi nhật ký.

| Nghiệp vụ | Các dòng API ghi | Số dòng ngày 08/12/2026 |
|---|---|---:|
| Nạp | Một dòng `DEPOSIT` cho tài khoản nhận, số dư tăng. | 42 dòng |
| Rút | Một dòng `WITHDRAW` cho tài khoản rút, số dư giảm. | 15 dòng |
| Chuyển | Một dòng `TRANSFER_OUT` cho bên gửi và một dòng `TRANSFER_IN` cho bên nhận. Hai dòng có ID riêng, chung `TRANSACTION_ID`, cùng số tiền và tham chiếu tài khoản đối ứng của nhau. | 45 lượt chuyển, 90 dòng |

Trong luồng chuyển tiền, backend khóa hai tài khoản bằng `SELECT … FOR UPDATE` theo thứ tự số tài khoản, kiểm tra số dư, quyền và hạn mức, cập nhật hai số dư rồi ghi hai dòng nhật ký trước khi commit. Nạp và rút cũng khóa tài khoản và ghi số dư cùng nhật ký trong một giao dịch. Việc tạo đủ cặp chuyển tiền và giữ đúng phép tính số dư do luồng ghi này đảm nhiệm. [Các hàm ghi giao dịch](../backend/DAO/AccountDAO.cs)

## 4. Phân quyền

API tìm các vai trò của tài khoản đang hoạt động để xác định vai trò nào được cấp quyền thực hiện thao tác (RBAC). Với thao tác có điều kiện, API đọc các quy tắc đang bật của từng vai trò theo hành động (ABAC). Một vai trò phải thỏa các quy tắc áp dụng cho nó. Khi tài khoản có nhiều vai trò, chỉ cần một vai trò có quyền và thỏa các điều kiện. [Truy vấn quyền và quy tắc](../backend/DAO/AccountDAO.cs) · [Bộ đánh giá điều kiện](../backend/Authorization/AbacRules.cs)

| Vai trò hiện có | Quyền đã gán trong Oracle |
|---|---|
| `Customer`, `VIPCustomer` | `VIEW_ACCOUNT`, `VIEW_BALANCE`, `VIEW_HISTORY`, `DEPOSIT`, `WITHDRAW`, `TRANSFER` |
| `Admin` | `VIEW_ACCOUNT`, `VIEW_BALANCE`, `VIEW_HISTORY`, `DEPOSIT` |

Ngày 08/12/2026, cả 14 quy tắc đều đang bật. Có 2 quy tắc phạm vi truy cập tài khoản, 2 cho nạp, 2 cho rút và 8 cho chuyển tiền. Bảng hỗ trợ phạm vi tài khoản, ngưỡng tiền mỗi lần, hạn mức ngày, hạn mức theo giờ và số lần chuyển mỗi ngày. Oracle có `CHECK` cho 6 loại quy tắc, cờ `Y/N`, giá trị số không âm và phút trong ngày từ 0 đến 1439. Backend diễn giải tham số theo từng loại.

## 5. Sequence, chỉ mục và đối tượng Oracle

| Bảng đích | Sequence cấp `ID` | Cách cấp mã |
|---|---|---|
| `CUSTOMERS` | `SEQ_CUSTOMERS` | DAO lấy `NEXTVAL` trước khi chèn, rồi dùng lại ID khách hàng để ghi FK trong `ACCOUNTS`. Cột ID của khách hàng không có mặc định. |
| `ACCOUNTS` | `SEQ_ACCOUNT_IDS` | Mặc định của cột `ID`. |
| `ROLES` | `SEQ_ROLE_IDS` | Mặc định của cột `ID`. |
| `PERMISSIONS` | `SEQ_PERMISSION_IDS` | Mặc định của cột `ID`. |
| `ABAC_RULES` | `SEQ_ABAC_RULE_IDS` | Mặc định của cột `ID`. |
| `ABAC_RULES_PRE_SHARE` | `SEQ_ABAC_PRE_SHARE_IDS` | Mặc định của cột `ID` lịch sử. |
| `TRANSACTIONS` | `SEQ_TRANSACTIONS` | Có mặc định trên `ID`. DAO lấy trước một giá trị cho mỗi dòng và dùng ID dòng đầu làm mã nhóm cho giao dịch mới. |

Ba bảng liên kết dùng trực tiếp khóa của các bản ghi cha để tạo khóa chính ghép.

Schema có 10 khóa chính, 7 khóa duy nhất và 9 khóa ngoại. Trong 18 chỉ mục, 17 chỉ mục duy nhất hỗ trợ các khóa. Chỉ mục `IX_TRANSFERS_DAILY_USAGE(ACCOUNT_NUMBER, TRANSACTION_TYPE, TRANSACTION_DATE)` hỗ trợ tính tổng số tiền và đếm số giao dịch theo tài khoản, loại giao dịch và ngày.
