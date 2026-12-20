# UX.2 · Bảng trong canvas và thêm hàng, cột

[Kế hoạch UI/UX desktop](../001-note-library-and-search/plan.md#cải-thiện-thanh-công-cụ-và-canvas-trên-desktop)

## Phạm vi

Hiển thị và sửa bảng tại vị trí của nó trong canvas. Dùng ô đang chọn làm ngữ cảnh cho thao tác thêm hàng hoặc cột trên macOS và Windows.

## Phụ thuộc

[UX.1](../001-note-library-and-search/task-021-baseline-and-design.md), quy tắc lệnh [UX.3](task-024-editor-and-toolbar.md), thao tác Rust và adapter chỉnh bảng hiện có.

## Tiêu chí nghiệm thu

- [ ] Fixture với bảng giữa hai đoạn có đường kẻ, đệm ô và căn lề nhất quán. Văn bản tiếng Việt dài và emoji xuống dòng, hàng giãn đủ cao, ô đang sửa có chỉ báo. Thu hẹp cửa sổ vẫn tiếp cận mọi ô theo hành vi đã chốt.
- [ ] Ở ô giữa và ô cuối, **Thêm hàng sau** chèn dưới và đưa con trỏ vào cùng cột trong hàng mới. **Thêm cột sau** chèn bên phải và đưa con trỏ vào cùng hàng trong cột mới. Gọi được lệnh bằng chuột và bàn phím. Kiểm tra trường hợp mở menu rồi hủy.
- [ ] Thêm hàng/cột giữ nội dung, định dạng và vị trí tương đối các ô cũ. Gõ vào ô mới, undo/redo từng thao tác và mở lại sau ACK. Đối chiếu kích thước, dữ liệu và vị trí bảng trong ghi chú.

## Tiến độ 01/12/2026

WinUI gom ô vào lưới có đường kẻ, đệm và cuộn ngang khi cần. WinUI harness đã thêm hàng dưới ô gốc, thêm cột ở cạnh cuối, đưa con trỏ tới ô mới, undo/redo và mở lại bảng 3 × 3 có nội dung Unicode nguyên vẹn. macOS có lệnh thêm hàng/cột dùng chung giữa toolbar và menu chuột phải, đệm ô rộng hơn và viền chỉ báo ô đang gõ. Còn kiểm tra hiển thị và thao tác macOS bằng app native.

[Đặc tả · AC-38](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
