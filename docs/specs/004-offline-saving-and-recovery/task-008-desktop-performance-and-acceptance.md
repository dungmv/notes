# M2.7 · Đo hiệu năng và nghiệm thu desktop

**Phụ thuộc** — [M0.6](../002-note-editing/task-006-editor-prototype-acceptance.md) và M1 đạt nghiệm thu, [M2.5](task-006-desktop-fixtures-and-compatibility.md), [M2.6](task-007-desktop-durability-and-recovery.md).

## Phạm vi

Đo trên bản build ứng viên M2 của hai client, với fixture có phiên bản và kịch bản gồm tài liệu dài, gõ liên tiếp và IME. Tổng hợp kết quả native, tương thích, phục hồi và hiệu năng để quyết định đóng mốc.

## Tiêu chí nghiệm thu

- [ ] Đo cold start từ yêu cầu khởi chạy đến khi editor có focus và nhận ký tự đầu tiên, độ trễ từ input hoặc commit IME đến khi UI áp cập nhật, và thời gian từ thao tác hoàn tất đến ACK lưu. Ghi cách đặt mốc, cách chạy lại, số mẫu, p50/p95, cấu hình máy/ổ đĩa, OS, bản build và phiên bản fixture.
- [ ] Đối chiếu số đo có cùng định nghĩa với baseline trước đó, ghi sai khác về workload hoặc cấu hình và kết luận về chính sách commit trên tài liệu thực. Lưu kết quả để dùng làm baseline cho các bản tiếp theo.
- [ ] Biên bản ghi kết quả và bằng chứng từng ca trên cả hai OS, gồm FFI, tương thích hai chiều, offline và mở lại sau dừng cưỡng bức. Các ca bắt buộc đều đạt trước khi đóng M2.
- [ ] Cập nhật trạng thái nợ kỹ thuật liên quan theo bằng chứng. Mục đã xử lý có ngày hoàn thành, mục còn mở có giới hạn và hướng xử lý.

## Tiến độ 01/12/2026

**Bị chặn đến khi M1.8, M2.5 và M2.6 đạt.** Đã ghi baseline WinUI cho tám lượt khởi động tiến trình và 40 lần sửa tài liệu 130.000 byte. Hiện có số đo sửa đoạn thường ở macOS TextKit 1. Cần đo lại trên ứng viên cùng fixture và cùng điểm bắt đầu, kết thúc cho input, IME và ACK trước khi so sánh hai OS. [Biên bản M2 Windows](m2-windows-acceptance.md) · [Số đo TextKit 1](../002-note-editing/task-015-macos-single-canvas-acceptance.md)

[Kế hoạch đóng M1.8 và M2](plan.md#đóng-m18-và-nghiệm-thu-m2-hai-chiều) · [Kế hoạch M2](plan.md#m2--windows-offline-và-nghiệm-thu-desktop-chung) · [Số đo M0](../002-note-editing/m0-editor-prototype-results.md) · [Sổ nợ kỹ thuật](../../technical-debt.md)

[Đặc tả · AC-08](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
