# UX.3 · Thanh công cụ soạn thảo

[Kế hoạch UI/UX desktop](../001-note-library-and-search/plan.md#cải-thiện-thanh-công-cụ-và-canvas-trên-desktop)

## Phạm vi

Sắp xếp lệnh soạn thảo và lệnh ngữ cảnh của bảng trên editor mặc định macOS và Windows.

## Phụ thuộc

[UX.1](../001-note-library-and-search/task-021-baseline-and-design.md) và [spec editor](spec.md#hành-vi-soạn-thảo).

## Tiêu chí nghiệm thu

- [ ] Thấy các nhóm **Kiểu đoạn**, **Danh sách**, **Checklist** và **Bảng**. Nút có nhãn truy cập được và thể hiện kiểu hiện hành khi con trỏ ở đoạn thường, Title hoặc mục danh sách.
- [ ] Có một đường gọi rõ ràng đến **Thêm hàng sau** và **Thêm cột sau** khi con trỏ ở ô hợp lệ. Thao tác bằng menu hoặc bàn phím xác định đúng ô đích. Ở cửa sổ hẹp, lệnh chính vẫn truy cập được và vùng soạn thảo còn dùng được.
- [ ] Mở menu, chọn lệnh định dạng hoặc hủy trả focus và vùng chọn đúng về canvas. Dùng các lệnh trên văn bản có tiếng Việt và emoji rồi undo/redo để đối chiếu.

## Tiến độ 01/12/2026

Đã tách nhóm lệnh trên SwiftUI và WinUI. Windows dùng menu thả xuống thay hộp thoại đổi kiểu đoạn. WinApp CLI mở menu Bảng và gọi được **Chèn bảng**, **Thêm hàng sau** và **Thêm cột sau**. Cả bốn nhóm soạn thảo vẫn hiện ở cửa sổ rộng 820 px. Còn kiểm tra phím thật và macOS native. [Ảnh Windows cửa sổ hẹp](../../../target/editor-ux-visual-final/editor-narrow.png)

[Đặc tả · AC-24](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
