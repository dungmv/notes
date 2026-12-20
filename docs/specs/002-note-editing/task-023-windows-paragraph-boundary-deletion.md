# TD-043 — Xóa dấu xuống đoạn trên Windows

- Phạm vi gồm Backspace đầu đoạn và Delete cuối đoạn giữa hai đoạn có chữ, sau đoạn chỉ chứa dấu cách và sau tiêu đề rỗng.
- Phụ thuộc vào Rich Edit, lệnh `merge_previous` của Rust và lịch sử thao tác qua notes-ffi.
- Nghiệm thu bằng `--verify-native-library-canvas` trên kho riêng. Hai phím phải nối đúng đoạn, giữ dấu cách, kiểu đoạn trước và chữ nghiêng, đặt con trỏ tại điểm nối kể cả sau emoji. Kiểm tra hoàn tác, làm lại và mở lại cho cả sáu ca.

[Đặc tả · AC-23](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
