# Windows — Lưu thao tác xóa dòng trống

- Phạm vi gồm Backspace, Delete và xóa vùng dòng trống trong trình soạn thảo WinUI.
- Phụ thuộc vào canvas Rich Edit và lệnh `remove_empty_paragraph` của Rust qua notes-ffi.
- Nghiệm thu bằng `--verify-native-library-canvas` trên kho riêng. Kiểm tra hoàn tác, giữ dòng ngoài vùng chọn, xóa liên tiếp rồi mở lại ghi chú. Hai đoạn có chữ phải giữ nguyên nội dung và thứ tự.

[Đặc tả · AC-21](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
