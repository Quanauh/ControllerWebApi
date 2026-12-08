# Báo cáo cấu trúc frontend HuanBank

Báo cáo lưu lại phần giải thích ngày 04-12-2026, khi thư mục `frontend/` có **35 file**. Khi lập báo cáo ngày 08-12-2026, thư mục có thêm [HomePage.tsx](../frontend/src/pages/HomePage.tsx), nâng tổng số lên **36 file**. Trang này ứng với URL `/Account/:accountNumber` và cung cấp lối vào thông tin tài khoản, lịch sử, chuyển, nạp và rút tiền. Các mục dưới đây mô tả phiên bản trong câu trả lời ban đầu để bạn có thể đọc lại theo đúng ngữ cảnh.

Frontend dùng **React** để hiển thị giao diện, **TypeScript** để mô tả và kiểm tra kiểu dữ liệu, **React Router** để chọn màn hình theo URL, và **Vite** để chạy và đóng gói ứng dụng.

Ba nơi nên đọc đầu tiên là `App.tsx`, `Dashboard.tsx` và `pages/`. **App** quyết định người dùng được vào màn hình nào. **Dashboard** quản lý dữ liệu dùng chung sau đăng nhập. **Các trang** hiển thị dữ liệu và nhận thao tác của người dùng. Ví dụ, khi bạn nhìn thấy số dư ở trang tổng quan, Dashboard tải thông tin tài khoản, OverviewPage chọn vị trí đặt số dư, còn BalanceAmount quyết định hiển thị số tiền hay dấu `*********`.

## 1. Ứng dụng khởi động như thế nào?

```text
index.html
└── src/main.tsx                  Gắn React vào trang và bật điều hướng theo URL
    └── src/App.tsx               Kiểm tra phiên đăng nhập và chọn màn hình
        ├── AuthPage.tsx          Đăng nhập hoặc đăng ký
        └── Dashboard.tsx         Khung chung sau đăng nhập, tải dữ liệu tài khoản
            └── <Outlet>          Vị trí hiển thị trang tương ứng với URL
                ├── OverviewPage.tsx
                ├── HistoryPage.tsx
                └── TransactionPage.tsx
```

Ví dụ, khi bạn mở `/Account/123/TransactionHistory`, App kiểm tra phiên đăng nhập và tài khoản được phép truy cập. Nếu hợp lệ, Dashboard hiển thị menu, tải dữ liệu rồi đặt HistoryPage vào vị trí `<Outlet>`. Khi chuyển từ tổng quan sang lịch sử của cùng tài khoản, hai trang dùng chung menu và dữ liệu.

## 2. Các file khởi động, điều hướng và giao diện chung

Các đường dẫn được tính từ thư mục `frontend/`. File `.tsx` chứa TypeScript và có thể viết giao diện bằng JSX, chẳng hạn `<button>Chuyển tiền</button>`. Trong dự án này, các file `.ts` chủ yếu chứa hàm xử lý, kiểu dữ liệu hoặc cấu hình.

| File | Công dụng trong HuanBank |
|---|---|
| [index.html](../frontend/index.html) | Trang HTML đầu tiên trình duyệt mở. Khai báo tiếng Việt, tiêu đề tab, tạo `<div id="root">` và nạp `src/main.tsx`. |
| [src/main.tsx](../frontend/src/main.tsx) | Tìm phần tử `root`, gắn ứng dụng React vào đó, nạp CSS toàn cục và bọc App trong `BrowserRouter` để ứng dụng đọc được URL. |
| [src/App.tsx](../frontend/src/App.tsx) | Khai báo màn hình ứng với từng đường dẫn, quản lý đăng nhập và đăng xuất. `AccountLayout` trong file này kiểm tra quyền khi URL trỏ tới tài khoản khác. Phiên được giữ bằng `useState`, nên nhấn F5 sẽ phải đăng nhập lại. |
| [src/routes.ts](../frontend/src/routes.ts) | Tập trung các mẫu URL, kiểu `Page`, kiểu `Session` và hàm `pagePath()`. Ví dụ, `pagePath('overview', '123')` tạo `/Account/123/AccountInfo`. Cả giao diện và lớp gọi API đều dùng các đường dẫn này. |
| [src/Dashboard.tsx](../frontend/src/Dashboard.tsx) | Tạo khung sau đăng nhập gồm menu, thanh trên và vùng nội dung. Tải thông tin tài khoản, tải lịch sử cho tài khoản của người đăng nhập, sắp xếp giao dịch mới nhất lên đầu và xử lý kết quả chuyển, nạp, rút tiền. Truyền dữ liệu và hàm xử lý cho các trang con qua `<Outlet context={...}>`. |
| [src/index.css](../frontend/src/index.css) | Đặt kiểu mặc định cho toàn ứng dụng, gồm phông chữ, màu nền, lề trang, nút, ô nhập và viền khi dùng bàn phím. |
| [src/App.css](../frontend/src/App.css) | Định dạng màn hình đăng nhập, menu bên, thẻ số dư, form giao dịch và danh sách lịch sử. Các quy tắc `@media` điều chỉnh bố cục trên màn hình nhỏ. |
| [src/formatMoney.ts](../frontend/src/formatMoney.ts) | Chứa hàm `formatMoney()` để hiển thị tiền theo định dạng Việt Nam, đơn vị VND, không có phần thập phân. Số dư và danh sách giao dịch cùng dùng hàm này. |

## 3. Các màn hình trong `src/pages/`

| File | Công dụng trong HuanBank |
|---|---|
| [AuthPage.tsx](../frontend/src/pages/AuthPage.tsx) | Dùng chung cho đăng nhập và đăng ký. Khi đăng nhập, trang gọi `api.login()` rồi chuyển phiên về App. Khi đăng ký, trang đổi ngày sinh từ `yyyy-MM-dd` sang `dd/MM/yyyy`, gọi API rồi đưa người dùng về màn hình đăng nhập với số tài khoản đã điền sẵn. |
| [OverviewPage.tsx](../frontend/src/pages/OverviewPage.tsx) | Trang tổng quan hiển thị thông tin chủ tài khoản, số dư, thao tác nhanh và giao dịch gần đây. Người có quyền xem tài khoản khác sẽ thấy thêm ô nhập số tài khoản cần xem. |
| [HistoryPage.tsx](../frontend/src/pages/HistoryPage.tsx) | Trang lịch sử lấy danh sách và hàm làm mới từ Dashboard, hiển thị tổng số giao dịch rồi giao phần vẽ từng dòng cho TransactionList. |
| [TransactionPage.tsx](../frontend/src/pages/TransactionPage.tsx) | Một form phục vụ chuyển, nạp và rút tiền. Giá trị `kind` do App truyền vào quyết định chế độ. Form kiểm tra số tiền nguyên dương, kiểm tra số dư khi chuyển hoặc rút, chặn chuyển cho chính mình rồi gọi `runTransaction()`. |
| [dashboardData.ts](../frontend/src/pages/dashboardData.ts) | Định nghĩa dữ liệu các trang con nhận từ Dashboard, gồm tài khoản, lịch sử, quyền, trạng thái làm mới và các hàm thao tác. Khi thấy `useDashboardData()` trong một trang, bạn có thể lần về Dashboard để biết dữ liệu đến từ đâu. |

## 4. Các phần giao diện dùng lại trong `src/components/`

| File | Công dụng trong HuanBank |
|---|---|
| [Brand.tsx](../frontend/src/components/Brand.tsx) | Hiển thị biểu tượng tòa nhà, chữ HuanBank và dòng “Ngân hàng số của bạn”. Màn hình đăng nhập và menu sau đăng nhập đều dùng component này. |
| [BalanceAmount.tsx](../frontend/src/components/BalanceAmount.tsx) | Nhận số dư qua tham số `balance`. Mặc định số dư được che. Khi bấm biểu tượng con mắt, component đổi trạng thái và dùng `formatMoney()` để hiện số tiền. |
| [AccountPicker.tsx](../frontend/src/components/AccountPicker.tsx) | Cho nhập số tài khoản rồi chuyển đến URL xem tổng quan hoặc nạp tiền cho tài khoản đó. Việc đổi URL khiến ứng dụng chọn đúng tài khoản để xử lý. |
| [TransactionList.tsx](../frontend/src/components/TransactionList.tsx) | Hiển thị tên giao dịch bằng tiếng Việt, ngày giờ, tài khoản đối ứng và số tiền có dấu cộng hoặc trừ. Trang tổng quan dùng chế độ `compact` để hiện tối đa 5 giao dịch. Trang lịch sử dùng danh sách đầy đủ. |

## 5. Frontend giao tiếp với backend qua `src/api/`

| File | Công dụng trong HuanBank |
|---|---|
| [client.ts](../frontend/src/api/client.ts) | Tập trung các lời gọi HTTP qua `fetch()`. Mọi yêu cầu dùng tiền tố `/api`. Hàm `request()` gắn `Authorization: Bearer …` khi có token, đọc JSON và chuyển lỗi HTTP thành `ApiError`. Các màn hình gọi những hàm có tên nghiệp vụ như `api.login()`, `api.history()` và `api.transfer()`. |
| [types.ts](../frontend/src/api/types.ts) | Mô tả hình dạng dữ liệu trao đổi với API. `AccountInfo` là thông tin tài khoản, `Transaction` là một giao dịch, `RegisterInput` là dữ liệu gửi khi đăng ký. Trường số dư có tên `balance` trong `AccountInfo`. |

### Khi người dùng bấm “Xác nhận chuyển tiền”

1. TransactionPage đọc số tài khoản nhận và số tiền, kiểm tra dữ liệu rồi gọi `runTransaction('transfer', ...)`.
2. Dashboard nhận lệnh và gọi `api.transfer()` với token của phiên đăng nhập.
3. `api/client.ts` gửi `POST /api/Transaction/TransferMoney`. Khi chạy phát triển, cấu hình Vite bỏ tiền tố `/api` và chuyển yêu cầu đến `http://localhost:5079/Transaction/TransferMoney`.
4. Khi API báo thành công, Dashboard đưa người dùng về tổng quan, tải lại thông tin tài khoản và lịch sử. Số dư trên màn hình lấy từ dữ liệu backend vừa trả về.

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

Trong phiên bản được giải thích, các icon như con mắt, ví và mũi tên được import từ `lucide-react`. Năm file hình ảnh dưới đây có trong thư mục frontend nhưng chưa thấy được tham chiếu trực tiếp trong HTML, CSS hoặc mã React của phiên bản đó.

| File | Công dụng hoặc ý nghĩa |
|---|---|
| [public/favicon.svg](../frontend/public/favicon.svg) | Ảnh SVG dành cho biểu tượng tab trình duyệt. Trong phiên bản này, index.html chưa khai báo liên kết tới file. |
| [public/icons.svg](../frontend/public/icons.svg) | Tập hợp nhiều biểu tượng SVG trong một file. Tài nguyên ở `public/` có thể được phục vụ trực tiếp theo tên, ví dụ `/icons.svg`. |
| [src/assets/hero.png](../frontend/src/assets/hero.png) | Ảnh minh họa PNG có sẵn trong mã nguồn. |
| [src/assets/react.svg](../frontend/src/assets/react.svg) | Logo React dạng SVG. |
| [src/assets/vite.svg](../frontend/src/assets/vite.svg) | Logo Vite dạng SVG. |
| [README.md](../frontend/README.md) | Tài liệu chính của frontend, hướng dẫn chạy trên máy, đọc cấu trúc mã và triển khai. |
| [note/README.md](../frontend/note/README.md) | Mục lục các báo cáo bên trong `frontend/note/`. |
| [note/BAO_CAO_GIAO_DIEN_FRONTEND.md](../frontend/note/BAO_CAO_GIAO_DIEN_FRONTEND.md) | Báo cáo quá trình xây dựng giao diện, liệt kê chức năng, API tương ứng và cách kiểm tra tại thời điểm viết. |

### Lần theo số dư từ API đến màn hình

Để tự đọc mã, hãy lần theo một giá trị duy nhất là **số dư**. Bắt đầu ở `api/types.ts` với trường `AccountInfo.balance`, sang `Dashboard.tsx` tìm `api.account()`, tiếp đến `OverviewPage.tsx` tìm `<BalanceAmount balance={account.balance} />`, rồi mở `BalanceAmount.tsx` để xem nút ẩn/hiện. Chuỗi bốn file này cho thấy trọn đường đi từ dữ liệu API đến con số người dùng nhìn thấy.
