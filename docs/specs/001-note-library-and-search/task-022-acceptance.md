# UX.5 · Nghiệm thu thanh công cụ và canvas

[Kế hoạch UI/UX desktop](plan.md#cải-thiện-thanh-công-cụ-và-canvas-trên-desktop)

## Phạm vi

So sánh trước/sau bằng kịch bản native và rà hồi quy trên cả hai nền tảng. Ghi biên bản và các giới hạn còn lại.

## Phụ thuộc

[UX.2](../002-note-editing/task-038-canvas-tables.md), [UX.3](../002-note-editing/task-024-editor-and-toolbar.md), [UX.4](../002-note-editing/task-029-title-checklist-and-lists.md), baseline [UX.1](task-021-baseline-and-design.md), hai app native và cùng phiên bản fixture.

## Tiêu chí nghiệm thu

- [ ] Trên cả hai OS, gõ Title và Enter sang Body, chọn các kiểu danh sách bằng thanh công cụ, tick checklist, chèn bảng rồi thêm hàng/cột. Đối chiếu con trỏ sau lệnh, định dạng, số thứ tự và dữ liệu sau undo/redo và mở lại.
- [ ] Lưu ảnh trước/sau ở cửa sổ rộng và hẹp, theme sáng/tối và mức scale dùng để thử. Kiểm tra dấu focus, cách gọi lệnh bằng bàn phím và nhãn điều khiển bằng VoiceOver/Narrator.
- [ ] Chạy hồi quy các ca editor M1.8/M2 bị ảnh hưởng trên build mới, gồm Telex cạnh emoji, vùng chọn, định dạng, checklist, ảnh, liên kết và lưu/mở lại. Ghi lỗi tái hiện được hoặc kết quả đạt cho từng ca trước khi kết luận.

## Kết quả 01/12/2026

- Windows 11 x64, WinUI Debug self-contained và DLL Rust Release. Replay M0 đạt. `--verify-m1` đạt 6/6 và `--verify-m4` đạt 8/8, gồm hai nhóm mới về Title, danh sách, checkbox, thêm hàng/cột, undo/redo và mở lại bảng. Bộ ảnh fixture nạp PNG vào `DataPackage` bằng stream bộ nhớ và vẫn chạy đường dán ảnh của app. [M0](../../../target/editor-ux-win-final/m0-replay-result.json) · [M1](../../../target/editor-ux-verified-m1/winui-acceptance.json) · [M4](../../../target/editor-ux-verified-m4/m4-dev-acceptance.json)
- `verify-windows-m2.ps1` đạt 12/12 trên Windows host, gồm dừng cưỡng bức sau ACK văn bản và ảnh, cùng 40 lần sửa ghi chú 130 KB. Ca retry dùng marker Debug chặn lời gọi Rust trước commit. Ca kiểm thử transaction SQLCipher thật và ma trận offline hai chiều vẫn theo M2.6 và TD-010. [Báo cáo M2](../../../target/editor-ux-accepted-m2/verify/m2-result.json) · [Task M2.6](../004-offline-saving-and-recovery/task-007-desktop-durability-and-recovery.md)
- WinApp CLI gọi thành công các lệnh trong menu Bảng khi chạy app. Windows theme tối hiển thị bốn nhóm lệnh chính và bảng có nội dung ở chiều rộng 1440 px và 820 px. Phiên kiểm tra từ xa không đưa được app lên foreground để gửi phím thật. Còn xác nhận Telex và điều hướng bàn phím trực tiếp. [Cửa sổ rộng](../../../target/editor-ux-visual-final/editor.png) · [Cửa sổ hẹp](../../../target/editor-ux-visual-final/editor-narrow.png)
- `cargo test --workspace --locked --offline --features notes-ffi/c-editor` đạt 43 ca. Ba ca được bỏ qua theo cấu hình gồm benchmark, test backend live và helper tiến trình con của ca dừng sau ACK.
- macOS có thêm bộ ca định dạng và bảng trong `--verify-desktop fixtures/m1/pixel.png`. Hiện chưa có môi trường macOS. Cần build và chạy trên Apple Silicon có Xcode, rồi kiểm tra hai theme, phím thật và VoiceOver. Tiến độ tiếp tục ở TD-025. [Sổ nợ kỹ thuật](../../technical-debt.md#active-technical-debt)

[Đặc tả · AC-22](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
