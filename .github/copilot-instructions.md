# Quy tắc dự án HUMG

## Công nghệ và cấu trúc
- Dùng ASP.NET Core MVC, .NET 10, C# nullable reference types và Entity Framework Core Code First với SQLite.
- Quản lý thay đổi schema bằng EF Core migrations; ứng dụng áp dụng migration trước khi seed dữ liệu.
- Dùng ASP.NET Core Identity cho người dùng, mật khẩu, cookie, role, token xác nhận email và đặt lại mật khẩu; không tự xây cơ chế xác thực thay thế.
- Đăng ký entity nghiệp vụ trong `Data/ApplicationDbContext.cs`; giữ cấu hình quan hệ, khóa duy nhất và chính sách xóa rõ ràng.
- Khởi tạo role, tài khoản quản trị cấu hình ngoài mã nguồn và dữ liệu demo idempotently trong `Data/DbInitializer.cs`.
- Cấu hình SMTP qua `SmtpSettings` từ .NET user-secrets; dùng MailKit. Không đưa mật khẩu SMTP hay mật khẩu tài khoản vào mã nguồn, cấu hình đã commit, log hoặc thông báo cho người dùng.
- Dùng ClosedXML cho Excel `.xlsx`. Tác vụ nhập/xuất dữ liệu hàng loạt chỉ được đọc/ghi các bảng nghiệp vụ; tuyệt đối không nhập, xóa, cập nhật hay ghi đè các bảng `AspNet*` của Identity. Nhập cần có transaction, xác nhận rõ khi ghi đè, thống kê số bản ghi và lỗi theo dòng.
- Giao diện dùng Razor Views, Bootstrap 5, Bootstrap Icons, jQuery/Ajax và modal CRUD cho các danh mục nghiệp vụ. POST phải có antiforgery validation; kiểm tra dữ liệu ở server.
- Quyền nghiệp vụ được đánh giá động theo role/controller/action bởi `[CustomAuthorize]`; thay đổi role phải cập nhật security stamp.

## Tên miền
- Mô hình quản lý khóa học, khoa/ngành, chương trình đào tạo, chuẩn quy đổi chứng chỉ, sinh viên và kết quả ngoại ngữ.
- Trạng thái đạt chuẩn chỉ dựa trên kết quả đã duyệt và ngưỡng của chương trình; kết quả chờ duyệt phải được hiển thị riêng.
- Ngưỡng quy đổi sample chỉ là dữ liệu minh họa; không xem là quy định chính thức của HUMG.

## Quy tắc thay đổi
- Giữ mã rõ ràng, có kiểu dữ liệu an toàn, validate đầu vào và trả lỗi minh bạch; không nuốt lỗi hoặc ghi bí mật vào log.
- Dùng các route/controller/action và cơ chế ASP.NET Core hiện có; bổ sung kiểm thử tập trung cho hành vi mới.
- Trong các lần tinh chỉnh giao diện sau này, giữ nguyên các controller, action, route, thuộc tính `[CustomAuthorize]` và schema cơ sở dữ liệu hiện có, trừ khi yêu cầu nghiệp vụ nêu rõ thay đổi tương thích dữ liệu.
