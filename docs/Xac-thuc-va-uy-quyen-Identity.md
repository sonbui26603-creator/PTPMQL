# Xác thực, phân quyền và email với ASP.NET Core Identity

## Chức năng

- Đăng ký tài khoản với email duy nhất; tài khoản chỉ đăng nhập được sau khi xác thực email.
- Đăng nhập có khóa tạm thời sau 5 lần nhập sai liên tiếp; đăng xuất dùng POST và antiforgery token.
- Gửi lại email xác thực, yêu cầu đặt lại mật khẩu và đổi mật khẩu bằng token Identity.
- Người dùng đã đăng nhập được xem danh sách Sản phẩm/Sinh viên. Chỉ role `Admin` được tạo, sửa và xóa.
- Role `Admin` và `User` được khởi tạo khi ứng dụng chạy. Admin mặc định được tạo từ cấu hình ngoài source code, không có mật khẩu mẫu trong repository.

## Cập nhật cơ sở dữ liệu

Sau khi khôi phục package, tạo và áp dụng migration từ thư mục chứa `DemoMVC.csproj`:

```powershell
dotnet restore
dotnet tool install --global dotnet-ef --version 10.0.0
dotnet ef migrations add AddIdentityAuthentication
dotnet ef database update
```

Chỉ cài `dotnet-ef` nếu công cụ chưa có trên máy.

Sau khi database đã cập nhật, khởi động ứng dụng để khởi tạo roles và tài khoản Admin mặc định.

## Cấu hình tài khoản Admin và SMTP

Trong môi trường phát triển, khởi tạo User Secrets và đặt cấu hình riêng trên máy:

```powershell
dotnet user-secrets init
dotnet user-secrets set "Identity:AdminEmail" "admin@example.com"
dotnet user-secrets set "Identity:AdminPassword" "<mật-khẩu-mạnh-do-bạn-tạo>"
dotnet user-secrets set "Smtp:Host" "<smtp-host>"
dotnet user-secrets set "Smtp:Port" "587"
dotnet user-secrets set "Smtp:Username" "<smtp-username>"
dotnet user-secrets set "Smtp:Password" "<smtp-password>"
dotnet user-secrets set "Smtp:FromEmail" "<email-người-gửi>"
dotnet user-secrets set "Smtp:FromName" "DemoMVC"
dotnet user-secrets set "Smtp:EnableSsl" "true"
```

Mật khẩu Admin cần đáp ứng chính sách Identity: ít nhất 12 ký tự, có chữ hoa, chữ thường, chữ số và ký tự đặc biệt. Nếu chưa đặt `Identity:AdminEmail` hoặc `Identity:AdminPassword`, ứng dụng ghi cảnh báo và không tạo Admin; không đặt giá trị dự phòng yếu trong mã nguồn. Nếu đã tồn tại Admin, khởi động lại không đổi mật khẩu hiện tại.

Trên production, đặt các khóa tương đương dưới dạng biến môi trường với dấu gạch dưới kép, ví dụ:

```text
Identity__AdminEmail
Identity__AdminPassword
Smtp__Host
Smtp__Port
Smtp__Username
Smtp__Password
Smtp__FromEmail
Smtp__FromName
Smtp__EnableSsl
```

Không commit mật khẩu, thông tin SMTP hoặc connection string thật. Dùng SMTP relay hỗ trợ TLS; tài khoản SMTP có thể để trống nếu máy chủ được cấu hình cho phép gửi không xác thực.

## Đường dẫn tài khoản

- `/Account/Register`: đăng ký.
- `/Account/Login`: đăng nhập.
- `/Account/ResendConfirmation`: gửi lại email xác thực.
- `/Account/ForgotPassword`: yêu cầu đặt lại mật khẩu.

Email chứa liên kết đầy đủ theo scheme/host của request hiện tại. Khi chạy sau reverse proxy, cần cấu hình forwarded headers đúng để liên kết email dùng HTTPS và hostname công khai chính xác.
