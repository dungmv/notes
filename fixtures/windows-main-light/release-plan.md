# Kế hoạch phát hành Notes Desktop

Tập trung tối ưu trải nghiệm soạn thảo mượt mà, đồng bộ E2EE và tận dụng tối đa không gian hiển thị nội dung #ux cho phiên bản chính thức trên Windows.

- [x] ~~Hoàn thiện thanh công cụ định dạng một hàng và bỏ viền card thừa~~
- [x] Chuyển thao tác tạo, đổi tên và xóa thư mục vào menu chuột phải
- [ ] Kiểm tra phím tắt, bảng tràn ngang và cửa sổ hẹp 814px

| **Thành phần** | **macOS** | **Windows** |
| --- | --- | --- |
| Editor | TextKit 1 ✅ | RichEdit ✅ |
| Bảo mật | Touch ID | Windows Hello |

- Kiểm tra độ tương phản Light Mode và nội dung tràn khung theo Fluent Design 2

1. Đóng gói bản dựng WinUI 3 (.NET / Windows App SDK)
2. Phát hành thử nghiệm nội bộ và đối chiếu E2EE trên macOS & Windows
