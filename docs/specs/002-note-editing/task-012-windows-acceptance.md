# M4-W.10.5 · Nghiệm thu danh sách và canvas Windows

[Kế hoạch M4-W.10](plan.md#windows--danh-sách-ghi-chú-và-canvas-theo-đặc-tả-mới)

**Trạng thái** — Đang thực hiện

## Phạm vi

Chạy [spec editor §0–3](spec.md#hành-vi-soạn-thảo) trên bản WinUI thực và MSIX. Đối chiếu fixture chung và [baseline M2](../004-offline-saving-and-recovery/m2-windows-acceptance.md)/[M4-W.9](task-009-canvas-acceptance.md). Tổng hợp các ca còn mở của W.9.4 vào [M4-W.8](../007-installation-and-updates/task-007-desktop-acceptance.md).

## Phụ thuộc

[M4-W.10.1](../001-note-library-and-search/task-006-note-list.md), [M4-W.10.3](task-011-single-canvas-integration.md), [M4-W.10.4](task-020-editor-line-spacing.md), MSIX từ [M4-W.6](../007-installation-and-updates/task-006-windows-installer-and-upgrade.md) và phiên Windows tương tác có Telex, UniKey đã đối chứng, Narrator và môi trường sync hai thiết bị.

## Tiêu chí nghiệm thu

- [ ] Chạy build WinUI, `--m0-verify`, `--verify-m1`, `--verify-m3`, `--verify-m4` và [verify-windows-m2.ps1](../../../scripts/verify-windows-m2.ps1) với app và fixture tool đã build. Ghi riêng kết quả harness và ca UI trên MSIX cài thật, gồm lưu bền sau khi dừng app ngay sau ACK.
- [ ] Trên MSIX, chạy ba trạng thái danh sách, sửa ô, kéo chọn và Shift+mũi tên xuyên khối, xóa/gõ đè, undo/redo, tìm kiếm, checklist, dán ảnh/liên kết và đổi ghi chú. Rà lại khóa/auto-lock, Quick Note, import/export và nâng cấp dữ liệu. Hai thiết bị giữ các chỉnh sửa độc lập khi đồng bộ, kể cả khi một bên có composition đang diễn ra.
- [ ] Vietnamese Telex tích hợp và UniKey đã gõ được tiếng Việt trong ca đối chứng. Thử commit/hủy và patch đến trong lúc gõ ở đoạn văn và ô bảng, kể cả cạnh emoji. Kiểm tra Narrator nhận một vùng soạn thảo, đọc được ngữ cảnh ô, checkbox, liên kết và giữ điều hướng bàn phím.
- [ ] Đo p50/p95 trên fixture khoảng 130 KB theo cùng cách đo M2/M4-W.9, gồm 40 lần sửa ký tự và tách ACK khỏi edit-to-projection. Ghi thêm số đo sửa bảng và áp patch xuyên khối. Đối chiếu không thoái lui so với baseline cùng điều kiện, ghi cấu hình máy, bản build, dữ liệu và ca chưa đạt.
- [ ] Ghi kết quả vào nghiệm thu M4-W.8. Cập nhật TD-009, TD-011, TD-013, TD-014 và TD-026 theo bằng chứng, ghi mục mới nếu phát sinh. Chỉ đóng tiêu chí khi ca tương ứng đạt trên môi trường yêu cầu.

## Kết quả ngày 06/12/2026

- Đã build Release x64, ký bản sao bằng chứng chỉ phát triển và cài trong Windows Sandbox. Chứng chỉ chỉ được tin cậy tạm thời trong Sandbox. Đã kiểm tra DLL cầu nối trong gói đã cài.
- Trên bản cài đã kiểm tra `Ctrl+N`, `Ctrl+Shift+F`, chèn bảng 2×2 từ toolbar, nhập ô, chuyển ô bằng `Tab`, nhập đoạn sau bảng, kéo chọn xuyên bảng, sao chép Unicode, gõ đè và hoàn tác. [Vùng chọn trên MSIX](../../../target/windows-native-full/msix-cross-selection.png) · [Bảng sau hoàn tác](../../../target/windows-native-full/msix-after-undo.png)
- Đo Debug trên tài liệu một đoạn 130.000 byte UTF-8 và 40 ký tự nhập qua Rich Edit native. ACK p50/p95 15,692/20,540 ms. Từ nhập đến projection p50/p95 26,805/31,942 ms sau cập nhật gia tăng cho văn bản không định dạng. Khi dựng lại RTF mỗi lần, phép đo tương ứng là 128,909/140,344 ms. Chưa đo đầy đủ ô bảng và patch xuyên khối trên MSIX. [Đo trước](../../../target/windows-native-full/verify-528c41f1/native-library-acceptance.txt) · [Đo sau](../../../target/windows-native-full/verify-18bbd582/native-library-acceptance.txt)
- Telex tích hợp trên WinUI Debug đã gõ đè khi chọn bao trọn bảng hoặc kéo từ đoạn văn vào giữa ô theo cả hai chiều. Một lần undo khôi phục nội dung và hướng vùng chọn. Dán tiếng Việt cũng đạt. UI Automation nhận một tài liệu và ô bảng. Còn UniKey có đối chứng, lời đọc Narrator và kiểm chứng IME trên bản cài cuối. [Log chọn trọn bảng](../../../target/windows-native-full/verify-c6fb6ab7/native-library-telex.txt) · [Log chọn đến giữa ô](../../../target/windows-native-only/verification-372a76b2/verify-native-library-canvas/native-library-telex.txt) · [TD-026](../../technical-debt.md)
- Bản Debug x64 cấu hình chính đạt 17/17 ca editor native, M0 replay ở revision 8, M1 7/7, M3 7/7, M4 13/13 và M2 12/12. M4 có ca khóa, mở khóa và khóa lại. Các ca M2 dừng tiến trình sau ACK dùng bản Debug. [Kết quả editor và M1/M3/M4](../../../target/windows-native-only/verification-b4247c38) · [Kết quả M2](../../../target/windows-native-only/m2-clipboard)
- Bản MSIX đã cài để thử nghiệm mở editor native. Đã dừng tiến trình sau khi lưu, cài lại cùng phiên bản trong Sandbox và xác nhận ô bảng và đoạn sau bảng được đọc lại từ kho thử. Bản Release x64 sau khi gỡ chế độ legacy đã build và có DLL cầu nối trong gói. Cần chạy các ca còn lại trên bản cài của cấu hình cuối. [Bản cài mở lại ghi chú](../../../target/windows-native-full/msix-certified-reopened.png)
- M3 native đạt 7/7 với hai phiên dữ liệu và HTTP loopback. Bản vá E2EE từ phiên thứ hai chờ composition giả lập kết thúc. Sau đó Rich Edit hiển thị nội dung mới, bảng và vùng chọn ngược được giữ. Chưa đối chứng hai máy riêng khi bộ gõ thật đang nhập. [Log M3 native](../../../target/windows-native-full/native-m3-23d07b9a/m3-winui-acceptance.json)
- Bản MSIX cuối cũng đạt dán bitmap và hoàn tác, cùng ca Shift+Phải từ cuối đoạn văn chọn đúng ba ký tự đầu ô A1. [Ảnh bitmap đã dán](../../../target/windows-native-full/msix-image-paste.png)

## Tiến độ ngày 01/12/2026

Build WinUI x64 self-contained Debug đạt. Replay M0 đạt ở revision 8. Harness M1 và M4 dev đạt 6/6 mỗi bộ. Bộ Rust offline đạt 7 ca, với benchmark có sẵn được đánh dấu bỏ qua mặc định. Đã chụp ba trạng thái danh sách trong kho thử. [Replay M0](../../../target/w10-evidence/m0-replay-result.json) · [Bằng chứng M4-W.10.1](../001-note-library-and-search/task-006-note-list.md)

Ma trận canvas, nhịp dòng, IME, Narrator và MSIX chờ M4-W.10.2 đến M4-W.10.4. Bằng chứng hiện có áp dụng cho bản standalone Debug.

Lượt kiểm chứng tiếp theo build lại WinUI x64 và chạy các ca TOM2 trên fixture. Định tuyến kéo qua ô giữ đúng điểm cuối ở bốn hướng. Kiểm chứng Shift+mũi tên mới chạy logic trực tiếp trong probe. Gõ đè và undo còn phải xác minh cùng vùng chọn, phiên IME và host tích hợp. [Chi tiết prototype](task-010-rich-edit-prototype.md)

Lượt nối Rust trên cùng host đã qua gõ đè, mở lại, undo và replay commit/hủy với vùng chọn TOM2. Desktop có cây UI Automation, nhưng log chưa ghi nhận phím thật do mất foreground. Giữ ma trận MSIX, phím thật và IME mở. [Log probe](../../../target/w10-selection/same-host-rust.txt)

Lượt chạy lại xác nhận đối chứng Rust vẫn đạt. Ca trực tiếp có phím thật đến control. Windows Telex chưa hoạt động và không có thông báo composition để chốt commit/hủy. MSIX vẫn chờ nghiệm thu. [Log desktop sau sửa](../../../target/w10-selection/focused-retry.txt) · [Log đối chứng](../../../target/w10-selection/focused-fixed-control.txt)

Host standalone đã qua Shift+Phải độc lập, commit `tiếng` với một ACK, undo, hủy giữ revision và gõ cạnh emoji trong ô. Đây là bằng chứng trước tích hợp. Ma trận MSIX, UniKey, Narrator và sync khi composition vẫn mở. [Log Shift+mũi tên](../../../target/w10-selection/telex-desktop.txt) · [Log commit và hủy](../../../target/w10-selection/telex-bounded-desktop.txt) · [Log trong ô](../../../target/w10-selection/telex-cell-desktop.txt)

Build WinUI Debug x64 và DLL thử thành công. Cửa sổ WinUI Debug đã qua focus, kéo chọn bốn hướng, xóa/undo ảnh và liên kết qua Rust, rồi mở lại kho độc lập. UI Automation nhận một tài liệu với bảng, ảnh và hyperlink. [Log host nhúng](../../../target/w10-embedded-layered/embedded-probe.txt)

Nhánh Debug của editor thư viện đã qua mở ghi chú thật, sửa ô A1, xóa ảnh/liên kết trong một batch, undo và mở lại. Lượt desktop kiểm tra phím thật ghi ký tự và Ctrl+Z trong A1. Build Release x64 qua bước kiểm tra với `PublishReadyToRun=false` vì restore hiện có thiếu gói ReadyToRun. Bộ MSIX, nhịp dòng, Narrator, UniKey và sync vẫn chờ nghiệm thu. [Kết quả editor thư viện](../../../target/w10-library-validated/acceptance/native-library-acceptance.txt)

Replay M0 đạt revision 8 trên cùng bản Debug, chạy bằng `--m0-replay --m0-verify`. [Log M0](../../../target/w10-library-validated/m0-replay-result.json)

Windows Vietnamese Telex thật đã qua commit bằng Enter và dấu cách trong A1 cạnh emoji. Một lần undo qua Rust phục hồi đúng hướng chọn. Escape giữ nguyên revision sau khi đã nhập chữ tạm. Harness Debug qua bốn ca và M0 replay tiếp tục đạt revision 8. UniKey, MSIX, Narrator và patch đến trong lúc composition vẫn mở. [Log desktop Telex](../../../target/w10-library-ime-final/desktop-store/native-library-telex.txt) · [Harness editor thư viện](../../../target/w10-library-ime-final/desktop-store/native-library-acceptance.txt) · [Replay M0](../../../target/w10-library-ime-final/m0-replay-result.json)

[Đặc tả · AC-12](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
