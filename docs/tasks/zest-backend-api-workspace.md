# Tạo workspace Zest cho Notes Backend

## Phạm vi

Tạo workspace [Notes Backend](../../api/workspace.yaml) trong `api/` với 20 request thuộc sáu nhóm Authentication, Keys, Devices, Sync, Blobs và System. Nhóm System gồm health, liveness, readiness và discovery của Spring Boot Actuator.

## Phụ thuộc

- [Các controller và DTO backend](../../backend/src/main/java/com/notes/backend/features), [cấu hình bảo mật](../../backend/src/main/java/com/notes/backend/common/config/SecurityConfig.java) và [cấu hình Actuator](../../backend/src/main/resources/application.yml).
- [Môi trường Local](../../api/environments/local.yaml) dùng `http://localhost:8080` theo [hướng dẫn chạy backend](../../readme.md#backend).

## Tiêu chí nghiệm thu

- Mỗi endpoint có một request YAML với đúng phương thức HTTP, đường dẫn, query parameter và cấu trúc JSON.
- Các request công khai tắt auth kế thừa. Các request cần đăng nhập dùng Bearer `access_token` của workspace.
- Mọi biến trong request được khai báo trong `Local`. Giá trị bí mật được nhập trong Zest và Git bỏ qua `.local/` cùng các tệp `*.loc`.

## Cách dùng

1. Mở thư mục `api/` trong Zest, chọn môi trường `Local` rồi chỉnh `base_url` nếu backend chạy ở địa chỉ khác. Dùng **Health Check** để kiểm tra kết nối.
2. Điền `email`, `device_id` và khóa xác thực do client Notes tạo. Sau **Log In**, **Register** hoặc **Recover Account**, sao chép `access_token`, `refresh_token` và `device_id` từ phản hồi sang môi trường. Cập nhật cả hai token sau **Refresh Session**.
3. Điền dữ liệu tương ứng trước khi gửi request. **Revoke Device** dùng `target_device_id` từ **List Devices**. **Push Deltas** cần ID, phiên bản khóa và ciphertext tương ứng. **Rotate Key** dùng `expected_key_version` từ **Get Key Bundle**. Các giá trị số trong JSON là mẫu để chỉnh theo dữ liệu thực tế.
4. Khi cấu hình recovery, thay `null` trong các trường recovery tùy chọn bằng tham chiếu đến biến bí mật đã khai báo, ví dụ `"{{recovery_wrapped_amk_b64}}"`. Với **Presign Upload**, điền kích thước và checksum của ciphertext. Khi phản hồi trả về `exists: false`, tải ciphertext lên `upload_url` rồi điền `upload_token` cho **Complete Upload**.
