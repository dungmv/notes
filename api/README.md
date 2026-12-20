# Gọi API Notes bằng Zest

Mở thư mục `api/` trong [Zest Desktop](https://zest-desktop.vercel.app). [Workspace](workspace.yaml) dùng Bearer `access_token` cho các request cần đăng nhập. Đặt giá trị bí mật trong Zest trên máy cá nhân. Không đưa token, khóa hay phản hồi chứa dữ liệu thật vào Git.

## Bắt đầu

Chạy dịch vụ theo [hướng dẫn backend](../readme.md#backend). Chọn [Local](environments/local.yaml), kiểm tra `base_url` và gửi [Health Check](collections/system/health-check.yaml). Nếu dịch vụ đang hoạt động, phản hồi có `"status":"UP"`.

## Chọn collection

| Collection | Dùng khi |
| --- | --- |
| [System](collections/system/) | Kiểm tra trạng thái dịch vụ trước khi đăng nhập. |
| [Authentication](collections/auth/) | Đăng ký, đăng nhập, làm mới phiên hoặc khôi phục tài khoản. |
| [Devices](collections/devices/) | Liệt kê thiết bị và thu hồi quyền truy cập của thiết bị đã chọn. |
| [Keys](collections/keys/) | Đọc bộ khóa hoặc xoay khóa cho tài khoản thử nghiệm. |
| [Sync](collections/sync/) | Gửi thay đổi và đọc các trang thay đổi theo cursor. |
| [Blobs](collections/blobs/) | Xin URL tải lên, xác nhận tải lên hoặc xin URL tải xuống. |

## Dùng dữ liệu từ phản hồi

1. Điền `email`, `device_id` và khóa xác thực do client Notes tạo. Sau **Log In**, **Register** hoặc **Recover Account**, sao chép `access_token`, `refresh_token` và `device_id` từ phản hồi sang môi trường. Cập nhật cả hai token sau **Refresh Session**.
2. Điền dữ liệu tương ứng trước khi gửi request. **Revoke Device** dùng `target_device_id` từ **List Devices**. **Push Deltas** cần ID, phiên bản khóa và ciphertext tương ứng. **Rotate Key** dùng `expected_key_version` từ **Get Key Bundle**. Các giá trị số trong JSON là mẫu để chỉnh theo dữ liệu thực tế.
3. Khi cấu hình recovery, thay `null` trong các trường recovery tùy chọn bằng tham chiếu đến biến bí mật đã khai báo, ví dụ `"{{recovery_wrapped_amk_b64}}"`. Với **Presign Upload**, điền kích thước và checksum của ciphertext. Khi phản hồi trả về `exists: false`, tải ciphertext lên `upload_url` rồi điền `upload_token` cho **Complete Upload**.

Xem [hợp đồng API](../docs/architecture/backend.md#4-api-endpoints--giao-thức-đồng-bộ) để đối chiếu dữ liệu gửi và nhận.
