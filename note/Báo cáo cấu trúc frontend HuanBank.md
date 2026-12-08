# Báo cáo cấu trúc frontend HuanBank

Thư mục `frontend/` của `HuanBank.Api` có **33 tệp được Git theo dõi** tại thời điểm đối chiếu ngày 08-12-2026. Bản trên máy có thêm ba tài liệu Markdown được Git bỏ qua. Số đếm này chỉ bao gồm mã nguồn, cấu hình, tài nguyên và tài liệu dự án.

Frontend dùng **React** để hiển thị giao diện, **TypeScript** để mô tả và kiểm tra kiểu dữ liệu, **React Router** để chọn màn hình theo URL, và **Vite** để chạy và đóng gói ứng dụng.

Sau khi đăng nhập, người dùng đến trang chủ tài khoản để chọn một trong năm chức năng. Chẳng hạn, khi chọn **Xem thông tin tài khoản**, Dashboard gọi API lấy hồ sơ, OverviewPage đặt số dư vào thẻ tài khoản và BalanceAmount cho phép ẩn hoặc hiện số tiền.

## 1. Ứng dụng khởi động như thế nào?

```text
index.html
└── src/main.tsx                  Gắn React vào trang và bật điều hướng theo URL
    └── src/App.tsx               Kiểm tra phiên đăng nhập và chọn màn hình
        ├── AuthPage.tsx          Đăng nhập hoặc đăng ký
        └── Dashboard.tsx         Khung sau đăng nhập, tải dữ liệu theo màn hình
            └── <Outlet>          Vị trí hiển thị trang tương ứng với URL
                ├── HomePage.tsx
                ├── OverviewPage.tsx
                ├── HistoryPage.tsx
                └── TransactionPage.tsx
```

Ví dụ, với phiên đăng nhập của tài khoản `123`, mở `/Account/123/TransactionHistory` sẽ hiển thị HistoryPage và gọi API lịch sử. Khi chuyển sang `/Account/123/AccountInfo`, `AccountLayout` tạo lại Dashboard theo khóa điều hướng. Trang mới gọi API thông tin tài khoản.

## 2. Các file khởi động, điều hướng và giao diện chung

Các đường dẫn được tính từ thư mục `frontend/`. File `.tsx` chứa TypeScript và có thể viết giao diện bằng JSX, chẳng hạn `<button>Chuyển tiền</button>`. Trong dự án này, các file `.ts` chủ yếu chứa hàm xử lý, kiểu dữ liệu hoặc cấu hình.

| File | Công dụng trong HuanBank |
|---|---|
| [index.html](../frontend/index.html) | Trang HTML đầu tiên trình duyệt mở. Khai báo tiếng Việt, tiêu đề tab, tạo `<div id="root">` và nạp `src/main.tsx`. |
| [src/main.tsx](../frontend/src/main.tsx) | Tìm phần tử `root`, gắn ứng dụng React vào đó, nạp CSS toàn cục và bọc App trong `BrowserRouter` để ứng dụng đọc được URL. |
| [src/App.tsx](../frontend/src/App.tsx) | Khai báo màn hình ứng với từng đường dẫn, quản lý đăng nhập và đăng xuất. `AccountLayout` trong file này kiểm tra quyền khi URL trỏ tới tài khoản khác. Phiên được giữ bằng `useState`, nên nhấn F5 sẽ phải đăng nhập lại. |
| [src/routes.ts](../frontend/src/routes.ts) | Tập trung các mẫu URL, kiểu `Page`, kiểu `Session` và hàm `pagePath()`. Ví dụ, `pagePath('overview', '123')` tạo `/Account/123/AccountInfo`. Cả giao diện và lớp gọi API đều dùng các đường dẫn này. |
| [src/Dashboard.tsx](../frontend/src/Dashboard.tsx) | Hiển thị khung điều hướng và truyền dữ liệu cho trang con qua `<Outlet context={...}>`. Khi mở trang thông tin, gọi `api.account()`. Khi mở lịch sử, gọi `api.history()` và giữ thứ tự API trả về. Trên form giao dịch, nút **Xem số dư** mới gọi `api.balance()`. Nếu lời gọi đang cần xác thực trả HTTP 401, Dashboard kết thúc phiên và chuyển lý do về màn hình đăng nhập. |
| [src/index.css](../frontend/src/index.css) | Đặt kiểu mặc định cho toàn ứng dụng, gồm phông chữ, màu nền, lề trang, nút, ô nhập và viền khi dùng bàn phím. |
| [src/App.css](../frontend/src/App.css) | Định dạng màn hình đăng nhập, menu bên, thẻ số dư, form giao dịch và danh sách lịch sử. Các quy tắc `@media` điều chỉnh bố cục trên màn hình nhỏ. |
| [src/formatMoney.ts](../frontend/src/formatMoney.ts) | Chứa hàm `formatMoney()` để hiển thị tiền theo định dạng Việt Nam, đơn vị VND, không có phần thập phân. Số dư và danh sách giao dịch cùng dùng hàm này. |

## 3. Các màn hình trong `src/pages/`

| File | Công dụng trong HuanBank |
|---|---|
| [AuthPage.tsx](../frontend/src/pages/AuthPage.tsx) | Dùng chung cho đăng nhập và đăng ký. Khi đăng nhập, trang gọi `api.login()` rồi chuyển phiên về App. Khi đăng ký, trang đổi ngày sinh từ `yyyy-MM-dd` sang `dd/MM/yyyy`, gọi API rồi đưa người dùng về màn hình đăng nhập với số tài khoản đã điền sẵn. |
| [HomePage.tsx](../frontend/src/pages/HomePage.tsx) | Trang chủ tại `/Account/:accountNumber` hiển thị số tài khoản và năm lối vào gồm thông tin tài khoản, lịch sử giao dịch, chuyển tiền, nạp tiền và rút tiền. Mở trang này không phát sinh yêu cầu đọc dữ liệu. |
| [OverviewPage.tsx](../frontend/src/pages/OverviewPage.tsx) | Hiển thị số dư, chủ tài khoản, điện thoại, email và nút làm mới. Người có quyền xem tài khoản khác có thể chọn số tài khoản cần xem. Khi đang xem tài khoản khác và có quyền nạp, trang hiển thị liên kết nạp tiền cho tài khoản đó. |
| [HistoryPage.tsx](../frontend/src/pages/HistoryPage.tsx) | Trang lịch sử lấy danh sách và hàm làm mới từ Dashboard, hiển thị tổng số giao dịch rồi giao phần vẽ từng dòng cho TransactionList. |
| [TransactionPage.tsx](../frontend/src/pages/TransactionPage.tsx) | Dùng chung một form cho chuyển, nạp và rút. Form yêu cầu số tiền nguyên dương trong phạm vi số nguyên an toàn, chặn chuyển cho chính mình và so sánh số tiền chuyển hoặc rút với số dư nếu đã tải. Người có quyền nạp cho tài khoản khác có thể đổi người nhận. Nút xem số dư chỉ xuất hiện với tài khoản của mình hoặc khi có quyền xem tài khoản khác. |
| [dashboardData.ts](../frontend/src/pages/dashboardData.ts) | Định nghĩa dữ liệu các trang con nhận từ Dashboard, gồm tài khoản, lịch sử, quyền, trạng thái làm mới và các hàm thao tác. Khi thấy `useDashboardData()` trong một trang, bạn có thể lần về Dashboard để biết dữ liệu đến từ đâu. |

### Đường dẫn màn hình và yêu cầu khi mở trang

| Đường dẫn giao diện | Dữ liệu và thao tác |
|---|---|
| `/Auth/Login` và `/Auth/Register` | Gửi yêu cầu đăng nhập hoặc đăng ký khi người dùng gửi form. |
| `/Account/:accountNumber` | Hiển thị trang chủ từ thông tin phiên. |
| `/Account/:accountNumber/AccountInfo` | Tự tải thông tin và số dư bằng `GET /api/Account/{accountNumber}/AccountInfo`. |
| `/Account/:accountNumber/TransactionHistory` | Tự tải lịch sử của tài khoản đang đăng nhập bằng `GET /api/Account/{accountNumber}/TransactionHistory`. |
| `/Transaction/TransferMoney`, `/Transaction/:accountNumber/Deposit` và `/Transaction/Withdraw` | Hiển thị form. Nút **Xem số dư** gọi `GET /api/Account/{accountNumber}/Balance`. Xác nhận giao dịch sẽ gửi `POST` đến đường dẫn tương ứng có tiền tố `/api`. |

Khi URL chứa số tài khoản khác với phiên đăng nhập, giao diện chỉ cho mở trang thông tin nếu có quyền xem hoặc trang nạp nếu có quyền nạp cho tài khoản khác. Các trường hợp còn lại quay về trang chủ của chính người dùng.

## 4. Các phần giao diện dùng lại trong `src/components/`

| File | Công dụng trong HuanBank |
|---|---|
| [Brand.tsx](../frontend/src/components/Brand.tsx) | Hiển thị biểu tượng tòa nhà, chữ HuanBank và dòng “Ngân hàng số của bạn”. Màn hình đăng nhập và menu sau đăng nhập đều dùng component này. |
| [BalanceAmount.tsx](../frontend/src/components/BalanceAmount.tsx) | Nhận số dư qua tham số `balance`. Mặc định số dư được che. Khi bấm biểu tượng con mắt, component đổi trạng thái và dùng `formatMoney()` để hiện số tiền. |
| [AccountPicker.tsx](../frontend/src/components/AccountPicker.tsx) | Cho nhập số tài khoản rồi chuyển đến URL xem tổng quan hoặc nạp tiền cho tài khoản đó. Việc đổi URL khiến ứng dụng chọn đúng tài khoản để xử lý. |
| [TransactionList.tsx](../frontend/src/components/TransactionList.tsx) | Trang lịch sử dùng component này để hiển thị toàn bộ giao dịch theo thứ tự API trả về, kèm ngày giờ, tài khoản đối ứng nếu có và số tiền có dấu. Component có tùy chọn `compact` lấy tối đa năm dòng, nhưng hiện chưa có màn hình nào bật. |

## 5. Frontend giao tiếp với backend qua `src/api/`

| File | Công dụng trong HuanBank |
|---|---|
| [client.ts](../frontend/src/api/client.ts) | Tập trung các lời gọi HTTP qua `fetch()`. Mọi yêu cầu dùng tiền tố `/api`. Hàm `request()` gắn `Authorization: Bearer …` khi có token, đọc JSON và chuyển lỗi HTTP thành `ApiError`. Các màn hình gọi những hàm có tên nghiệp vụ như `api.login()`, `api.history()` và `api.transfer()`. |
| [types.ts](../frontend/src/api/types.ts) | Mô tả hình dạng dữ liệu trao đổi với API. `AccountInfo` là thông tin tài khoản, `Transaction` là một giao dịch, `RegisterInput` là dữ liệu gửi khi đăng ký. Trường số dư có tên `balance` trong `AccountInfo`. |

### Khi người dùng bấm “Xác nhận chuyển tiền”

1. TransactionPage đọc số tài khoản nhận và số tiền, kiểm tra dữ liệu rồi gọi `runTransaction('transfer', ...)`.
2. Dashboard nhận lệnh và gọi `api.transfer()` với token của phiên đăng nhập.
3. `api/client.ts` gửi `POST /api/Transaction/TransferMoney`. Khi chạy phát triển, cấu hình Vite bỏ tiền tố `/api` và chuyển yêu cầu đến `http://localhost:5079/Transaction/TransferMoney`.
4. Khi API báo thành công, Dashboard đưa người dùng về `/Account/:accountNumber` của chính họ và hiển thị thông báo thành công. Khi người dùng mở trang thông tin hoặc lịch sử, Dashboard mới gọi API tương ứng để đọc dữ liệu mới.

Muốn đổi cách kiểm tra ô nhập số tiền, bạn mở `TransactionPage.tsx`. Muốn xem JSON được gửi đi, bạn mở `api/client.ts`. Muốn đổi hành vi sau khi chuyển thành công, bạn mở `Dashboard.tsx`.

## 6. Các file cấu hình và công cụ

| File | Công dụng trong HuanBank |
|---|---|
| [package.json](../frontend/package.json) | Khai báo thư viện như React, React Router, lucide-react và các lệnh của dự án. `npm run dev` chạy giao diện, `npm run build` kiểm tra TypeScript rồi đóng gói, `npm run lint` kiểm tra quy tắc mã và `npm run preview` mở bản đã build. |
| [package-lock.json](../frontend/package-lock.json) | Ghi phiên bản cụ thể của các thư viện và phụ thuộc mà npm đã giải quyết, giúp các lần cài đặt tái tạo cùng cây thư viện. |
| [vite.config.ts](../frontend/vite.config.ts) | Bật plugin React và cấu hình chuyển tiếp `/api` đến backend ở cổng `5079` khi phát triển. Đây là nơi xem nếu frontend chạy được nhưng yêu cầu đang đi sai cổng API. |
| [tsconfig.json](../frontend/tsconfig.json) | Cấu hình TypeScript cấp chung, tham chiếu đến hai cấu hình riêng cho mã trình duyệt và mã công cụ. |
| [tsconfig.app.json](../frontend/tsconfig.app.json) | Áp dụng cho `src/`. Cho phép TypeScript hiểu JSX và các API trình duyệt như `document`, đồng thời kiểm tra các lỗi như khai báo biến rồi bỏ quên. |
| [tsconfig.node.json](../frontend/tsconfig.node.json) | Áp dụng cho `vite.config.ts`, cung cấp kiểu dữ liệu của Node.js cho phần cấu hình công cụ. |
| [.oxlintrc.json](../frontend/.oxlintrc.json) | Cấu hình Oxlint. Ví dụ, dự án bật quy tắc báo lỗi khi gọi React Hook sai cách. |
| [.gitignore](../frontend/.gitignore) | Cho Git biết các file và thư mục frontend cần bỏ qua, gồm `node_modules/`, `dist/`, log và một số thiết lập trình soạn thảo. |

## 7. Tài nguyên hình ảnh và tài liệu

Giao diện dùng các biểu tượng từ `lucide-react`. Năm tài nguyên dưới đây có trong Git. Mã React, CSS và HTML hiện chưa tham chiếu trực tiếp đến chúng.

| File | Công dụng hoặc ý nghĩa |
|---|---|
| [public/favicon.svg](../frontend/public/favicon.svg) | Ảnh SVG dành cho biểu tượng tab. Tệp `index.html` hiện chưa khai báo liên kết đến ảnh này. |
| [public/icons.svg](../frontend/public/icons.svg) | Tập hợp nhiều biểu tượng SVG trong một file. Tài nguyên ở `public/` có thể được phục vụ trực tiếp theo tên, ví dụ `/icons.svg`. |
| [src/assets/hero.png](../frontend/src/assets/hero.png) | Ảnh minh họa PNG có sẵn trong mã nguồn. |
| [src/assets/react.svg](../frontend/src/assets/react.svg) | Logo React dạng SVG. |
| [src/assets/vite.svg](../frontend/src/assets/vite.svg) | Logo Vite dạng SVG. |

Ba tài liệu riêng trên máy nằm tại `frontend/README.md`, `frontend/note/README.md` và `frontend/note/BAO_CAO_GIAO_DIEN_FRONTEND.md`. Tài liệu thứ nhất hướng dẫn chạy dự án, hai tài liệu còn lại là mục lục và báo cáo xây dựng giao diện.

### Lần theo số dư

Để tự đọc mã, hãy lần theo một giá trị duy nhất là **số dư**. Bắt đầu ở `api/types.ts` với trường `AccountInfo.balance`, sang `Dashboard.tsx` tìm `api.account()`, tiếp đến `OverviewPage.tsx` tìm `<BalanceAmount balance={account.balance} />`, rồi mở `BalanceAmount.tsx` để xem nút ẩn/hiện. Chuỗi bốn file này cho thấy trọn đường đi từ dữ liệu API đến con số người dùng nhìn thấy.
