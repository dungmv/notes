# M4-W.10.5 · Nghiệm thu danh sách và canvas Windows

[Kế hoạch M4-W.10](../plans/20261201010453-windows-single-canvas-and-note-list.md)

**Trạng thái** — Bị chặn

## Phạm vi

Chạy [spec editor §0–3](../specs/03-features-and-editor.md) trên bản WinUI thực và MSIX. Đối chiếu fixture chung và [baseline M2](../m2-windows-acceptance.md)/[M4-W.9](./m4-windows-9-4-canvas-acceptance.md). Tổng hợp các ca còn mở của W.9.4 vào [M4-W.8](./m4-windows-8-desktop-acceptance.md).

## Phụ thuộc

[M4-W.10.1](./m4-windows-10-1-note-list.md), [M4-W.10.3](./m4-windows-10-3-single-canvas-integration.md), [M4-W.10.4](./m4-windows-10-4-editor-line-spacing.md), MSIX từ [M4-W.6](./m4-windows-6-windows-installer-and-upgrade.md) và phiên Windows tương tác có Telex, UniKey đã đối chứng, Narrator và môi trường sync hai thiết bị.

## Tiêu chí nghiệm thu

- [ ] Chạy build WinUI, `--m0-verify`, `--verify-m1`, `--verify-m3`, `--verify-m4` và [verify-windows-m2.ps1](../../scripts/verify-windows-m2.ps1) với app và fixture tool đã build. Ghi riêng kết quả harness và ca UI trên MSIX cài thật, gồm lưu bền sau khi dừng app ngay sau ACK.
- [ ] Trên MSIX, chạy ba trạng thái danh sách, sửa ô, kéo chọn và Shift+mũi tên xuyên khối, xóa/gõ đè, undo/redo, tìm kiếm, checklist, dán ảnh/liên kết và đổi ghi chú. Rà lại khóa/auto-lock, Quick Note, import/export và nâng cấp dữ liệu. Hai thiết bị giữ các chỉnh sửa độc lập khi đồng bộ, kể cả khi một bên có composition đang diễn ra.
- [ ] Vietnamese Telex tích hợp và UniKey đã gõ được tiếng Việt trong ca đối chứng. Thử commit/hủy và patch đến trong lúc gõ ở đoạn văn và ô bảng, kể cả cạnh emoji. Kiểm tra Narrator nhận một vùng soạn thảo, đọc được ngữ cảnh ô, checkbox, liên kết và giữ điều hướng bàn phím.
- [ ] Đo p50/p95 trên fixture khoảng 130 KB theo cùng cách đo M2/M4-W.9, gồm 40 lần sửa ký tự và tách ACK khỏi edit-to-projection. Ghi thêm số đo sửa bảng và áp patch xuyên khối. Đối chiếu không thoái lui so với baseline cùng điều kiện, ghi cấu hình máy, bản build, dữ liệu và ca chưa đạt.
- [ ] Ghi kết quả vào nghiệm thu M4-W.8. Cập nhật TD-009, TD-011, TD-013, TD-014 và TD-026 theo bằng chứng, ghi mục mới nếu phát sinh. Chỉ đóng tiêu chí khi ca tương ứng đạt trên môi trường yêu cầu.

## Tiến độ ngày 01/12/2026

Build WinUI x64 self-contained Debug đạt. Replay M0 đạt ở revision 8. Harness M1 và M4 dev đạt 6/6 mỗi bộ. Bộ Rust offline đạt 7 ca, với benchmark có sẵn được đánh dấu bỏ qua mặc định. Đã chụp ba trạng thái danh sách trong kho thử. [Replay M0](../../target/w10-evidence/m0-replay-result.json) · [Bằng chứng M4-W.10.1](./m4-windows-10-1-note-list.md)

Ma trận canvas, nhịp dòng, IME, Narrator và MSIX chờ M4-W.10.2 đến M4-W.10.4. Bằng chứng hiện có áp dụng cho bản standalone Debug.

Lượt kiểm chứng tiếp theo build lại WinUI x64 và chạy các ca TOM2 trên fixture. Định tuyến kéo qua ô giữ đúng điểm cuối ở bốn hướng. Kiểm chứng Shift+mũi tên mới chạy logic trực tiếp trong probe. Gõ đè và undo còn phải xác minh cùng vùng chọn, phiên IME và host tích hợp. [Chi tiết prototype](./m4-windows-10-2-rich-edit-prototype.md)

Lượt nối Rust trên cùng host đã qua gõ đè, mở lại, undo và replay commit/hủy với vùng chọn TOM2. Desktop có cây UI Automation, nhưng log chưa ghi nhận phím thật do mất foreground. Giữ ma trận MSIX, phím thật và IME mở. [Log probe](../../target/w10-selection/same-host-rust.txt)

Lượt chạy lại xác nhận đối chứng Rust vẫn đạt. Ca trực tiếp có phím thật đến control. Windows Telex chưa hoạt động và không có thông báo composition để chốt commit/hủy. MSIX vẫn chờ nghiệm thu. [Log desktop sau sửa](../../target/w10-selection/focused-retry.txt) · [Log đối chứng](../../target/w10-selection/focused-fixed-control.txt)

Host standalone đã qua Shift+Phải độc lập, commit `tiếng` với một ACK, undo, hủy giữ revision và gõ cạnh emoji trong ô. Đây là bằng chứng trước tích hợp. Ma trận MSIX, UniKey, Narrator và sync khi composition vẫn mở. [Log Shift+mũi tên](../../target/w10-selection/telex-desktop.txt) · [Log commit và hủy](../../target/w10-selection/telex-bounded-desktop.txt) · [Log trong ô](../../target/w10-selection/telex-cell-desktop.txt)

Build WinUI Debug x64 và DLL thử thành công. Cửa sổ WinUI Debug đã qua focus, kéo chọn bốn hướng, xóa/undo ảnh và liên kết qua Rust, rồi mở lại kho độc lập. UI Automation nhận một tài liệu với bảng, ảnh và hyperlink. [Log host nhúng](../../target/w10-embedded-layered/embedded-probe.txt)

Nhánh Debug của editor thư viện đã qua mở ghi chú thật, sửa ô A1, xóa ảnh/liên kết trong một batch, undo và mở lại. Lượt desktop kiểm tra phím thật ghi ký tự và Ctrl+Z trong A1. Build Release x64 qua bước kiểm tra với `PublishReadyToRun=false` vì restore hiện có thiếu gói ReadyToRun. Bộ MSIX, nhịp dòng, Narrator, UniKey và sync vẫn chờ nghiệm thu. [Kết quả editor thư viện](../../target/w10-library-validated/acceptance/native-library-acceptance.txt)

Replay M0 đạt revision 8 trên cùng bản Debug, chạy bằng `--m0-replay --m0-verify`. [Log M0](../../target/w10-library-validated/m0-replay-result.json)

Windows Vietnamese Telex thật đã qua commit bằng Enter và dấu cách trong A1 cạnh emoji. Một lần undo qua Rust phục hồi đúng hướng chọn. Escape giữ nguyên revision sau khi đã nhập chữ tạm. Harness Debug qua bốn ca và M0 replay tiếp tục đạt revision 8. UniKey, MSIX, Narrator và patch đến trong lúc composition vẫn mở. [Log desktop Telex](../../target/w10-library-ime-final/desktop-store/native-library-telex.txt) · [Harness editor thư viện](../../target/w10-library-ime-final/desktop-store/native-library-acceptance.txt) · [Replay M0](../../target/w10-library-ime-final/m0-replay-result.json)
