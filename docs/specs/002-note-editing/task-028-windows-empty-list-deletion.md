# Windows — Xóa mục danh sách trống

- Phạm vi gồm Backspace, Delete và xóa vùng chỉ gồm mục trống trên canvas WinUI.
- Phụ thuộc vào lệnh remove_empty_paragraph của notes-app qua notes-ffi. Lệnh từ chối xóa đoạn còn chữ hoặc block duy nhất.
- Nghiệm thu bằng --verify-native-library-canvas trên dữ liệu riêng. Xóa từng dòng, hoàn tác, chọn ba mục trống trước checklist rồi xóa và mở lại. Giữ nguyên nội dung và trạng thái tích hai bên vùng chọn.

[Đặc tả · AC-28](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
