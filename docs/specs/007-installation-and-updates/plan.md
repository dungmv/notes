# 007 · Kế hoạch cài đặt, khởi chạy và cập nhật

[Đặc tả](spec.md) · [Danh mục](../README.md)

Chuẩn bị gói ứng dụng, cài đặt, khởi chạy và nâng cấp trên máy người dùng. Kiểm tra bản cài mới trên máy sạch và đối chiếu dữ liệu người dùng trước và sau nâng cấp.

## Task theo tính năng

Đối chiếu từng mã với [tiêu chí nghiệm thu](spec.md#tiêu-chí-nghiệm-thu). Phạm vi, phụ thuộc, cách kiểm tra và kết quả nằm trong từng task.
- AC-01 · [Icon Notes cho macOS](task-001-macos-notes-app-icon.md)
- AC-02 · [Icon Notes cho Windows](task-002-windows-notes-app-icon.md)
- AC-03 · [Tạo dự án WinUI 3](task-003-create-winui-project.md)
- AC-04 · [MAC.3 — Đóng gói và nghiệm thu](task-004-macos-desktop-release.md)
- AC-05 · [RUN.MACOS — Launcher macOS](task-005-run-macos.md)
- AC-06 · [M4-W.6 · Bản cài Windows MSIX, cài mới và nâng cấp](task-006-windows-installer-and-upgrade.md)
- AC-07 · [M4-W.8 · Nghiệm thu Desktop 1.0 phần Windows](task-007-desktop-acceptance.md)
- AC-08 · [Chạy Notes trên Windows với một lệnh](task-008-windows-run-script.md)
- AC-09 · [Giảm cảnh báo khi chạy Notes trên Windows](task-009-windows-run-build-warnings.md)
- AC-10 · [Build và mở bản Notes standalone trên Windows](task-010-windows-standalone-build-and-run.md)
- AC-11 · [Windows — Build bản Release standalone](task-011-windows-standalone-release.md)
- AC-12 · [Windows — Release standalone Native AOT](task-012-windows-native-aot.md)
- AC-13 · [Windows — Giảm dung lượng bản Native AOT](task-013-windows-release-size.md)
- AC-14 · [Windows — Ghi đè bản Release](task-014-windows-release-in-place.md)
- AC-15 · [Windows — Giữ gói mặc định và chỉ loại PDB](task-015-windows-release-default-packages.md)

## Lịch sử triển khai

Các mốc trước đây có thể bao gồm nhiều tính năng. Trạng thái và kết quả dưới đây được ghi nhận tại thời điểm thực hiện.

## Tạo dự án WinUI 3

- Dùng WinApp CLI với template `winui` để tạo dự án `Notes` trong `clients/windows/Notes`.
- Build cấu hình Debug cho kiến trúc của máy và kiểm tra các tệp được tạo.

[Task tạo dự án WinUI 3](task-003-create-winui-project.md)

## Notes Desktop trên macOS

### Mục tiêu và đầu vào

Đưa client SwiftUI/AppKit từ prototype M0 đến phạm vi Desktop 1.0 của Windows. Dùng lại kho lưu trữ, mô hình CRDT, đồng bộ và quy tắc Locked Notes của Rust core. Mục tiêu triển khai là macOS 14 trở lên trên Apple Silicon (arm64). Máy kiểm thử hiện có Xcode và Apple Silicon.

- [Kế hoạch offline macOS](../004-offline-saving-and-recovery/plan.md#m1--mvp-macos-offline)
- [Kế hoạch đồng bộ Windows](../006-device-sync/plan.md#m3--đồng-bộ-e2ee-trên-nền-tảng-windows)
- [Kế hoạch Desktop 1.0 Windows](#m4--desktop-10--phần-windows)
- [Kế hoạch canvas Windows](../002-note-editing/plan.md#editor-canvas-liền-mạch--windows-m4-w9)

### Tiêu chí nghiệm thu

- [x] Bản app native chạy các luồng offline, đọc được dữ liệu Rust dùng chung và giữ dữ liệu đã xác nhận lưu sau khi mở lại.
- [ ] Đồng bộ E2EE hội tụ với client Windows qua backend thật. Kiểm tra khôi phục tài khoản và thu hồi thiết bị.
- [ ] Tính năng tổ chức, import/export và khóa ghi chú chạy trên bản app macOS. Kiểm tra Touch ID và khóa lại khi khóa màn hình hoặc ngủ máy.
- [ ] Có DMG và bằng chứng cài mới, nâng cấp, mở trên Apple Silicon, thao tác bàn phím và VoiceOver.

### Tiến độ ngày 30/11/2026

**1/3 task đạt toàn bộ tiêu chí.** Bản cài local dùng arm64 trên Apple Silicon, với deployment target 14.0. Đã kiểm tra checksum, mount DMG chỉ đọc, chép app ra thư mục thử và chạy bộ kiểm tra tích hợp trên macOS 27.2.1.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| [MAC.1 — Client offline và editor](../004-offline-saving-and-recovery/task-009-macos-desktop-offline.md) | Hoàn thành | Native app tạo checklist và tìm tiếng Việt không dấu. Bản Release mở fixture schema 1, hiển thị ảnh, bảng và hai loại nhãn link. Kiểm thử Swift/UniFFI qua các ca lưu, mở lại, UTF-16, tìm kiếm và undo. | Ca Telex, lỗi ghi và hiệu năng nằm trong TD-010 và TD-021. |
| [MAC.2 — Đồng bộ, bảo mật và tính năng desktop](../006-device-sync/task-008-macos-desktop-features.md) | Bị chặn | Bản Release qua LOCK/UNLOCK, sửa trong phiên mở khóa, SQLCipher, tag, Smart Folder và import/export. Core qua hội tụ với transport thử. Chưa có backend thử đang chạy, client Windows thử cùng bản và lượt Touch ID. | Nghiệm thu với backend, hai nền tảng và máy có Touch ID. |
| [MAC.3 — Đóng gói và nghiệm thu](task-004-macos-desktop-release.md) | Bị chặn | XCFramework, bundle và DMG chỉ có arm64. Bản chép từ DMG qua kiểm tra chữ ký và kiểm tra tích hợp. Máy hiện tại thiếu chứng chỉ phân phối. | Nghiệm thu macOS 14, VoiceOver và bản Developer ID đã notarize. |

[Kết quả và giới hạn còn mở](../../technical-debt.md)

## M4 · Desktop 1.0 — phần Windows

### Mục tiêu

Hoàn thiện Desktop 1.0 trên Windows và hạ tầng self-host với Locked Notes cục bộ, Windows Hello, bảng, tag, Smart Folders, Quick Note, import/export và bản cài MSIX có luồng nâng cấp dữ liệu. Nghiệm thu cả danh sách và canvas theo đặc tả mới tại [M4-W.10](../002-note-editing/plan.md#windows--danh-sách-ghi-chú-và-canvas-theo-đặc-tả-mới), cùng diễn tập sao lưu/khôi phục backend và quyết định compaction dựa trên số đo (`TD-002`).

[Roadmap M4](../../roadmap.md#m4--desktop-10) · [Spec tính năng & editor](../002-note-editing/spec.md#hành-vi-soạn-thảo) · [Chính sách Locked Notes](../../architecture/storage.md#34-chính-sách-lưu-trữ-locked-notes) · [Bảo mật cục bộ](../../architecture/security.md#71-mã-hóa-cơ-sở-dữ-liệu-cục-bộ)

### Phạm vi và phụ thuộc nền tảng

- Kế hoạch này bao phần Windows, Rust core và backend — phần thực thi được trong môi trường hiện tại (M0–M3 đã chạy trên Windows; client macOS vẫn ở mức prototype M0, `TD-001`).
- Các hạng mục M4 phía macOS (Keychain/Touch ID, XCFramework Apple Silicon `TD-006`, DMG, nghiệm thu macOS) **nằm ngoài kế hoạch này** và sẽ có kế hoạch riêng sau khi macOS đạt nền M1–M3 theo [kế hoạch M1 macOS](../004-offline-saving-and-recovery/plan.md#m1--mvp-macos-offline). Điều kiện đóng M4 đầy đủ theo roadmap — "Hai client đạt ca nghiệm thu desktop" — chỉ chốt khi phần macOS hoàn tất.
- Đồng bộ Locked Notes hoãn sang mốc riêng sau khi kiểm chứng đổi khóa, lịch sử dữ liệu và thiết bị offline (`TD-003`). Trong M4, Locked Notes chỉ mở cho thư viện local-only: thư viện đã bật sync phải **chặn** khóa ghi chú, và thư viện có ghi chú khóa phải **chặn** bật sync.

### Điểm xuất phát và phụ thuộc

- **Từ M2/M3 Windows**: Ứng dụng WinUI 3 có đầy đủ luồng offline ([biên bản M2](../004-offline-saving-and-recovery/m2-windows-acceptance.md)) và đồng bộ E2EE hai thiết bị; `notes-crypto` đã có Argon2id, HKDF, XChaCha20-Poly1305, STREAM AEAD, zeroize; `notes-sync` có outbox, push/pull, retry và blob presign.
- **Core**: `editor.rs` đã có block Table cơ bản qua đường lưu thật (`TD-009` ghi nhận còn staging toàn tài liệu); SQLite dùng `rusqlite` bundled, **chưa có SQLCipher** — bắt buộc thêm trước khi bật Locked Notes theo [chính sách lưu trữ](../../architecture/storage.md#34-chính-sách-lưu-trữ-locked-notes).
- **Backend**: một node self-host Spring Boot + PostgreSQL + MinIO đang chạy Phase 3 append-only log; chưa có runbook sao lưu/khôi phục và chưa có compaction ([06 §4.3](../../architecture/backend.md#43-compaction)).
- Nợ kỹ thuật liên quan trực tiếp: `TD-002`, `TD-003`, `TD-006`, `TD-008`, `TD-009`, `TD-012`, `TD-014`.

[Kế hoạch M2](../004-offline-saving-and-recovery/plan.md#m2--windows-offline-và-nghiệm-thu-desktop-chung) · [Kế hoạch M3 Windows](../006-device-sync/plan.md#m3--đồng-bộ-e2ee-trên-nền-tảng-windows) · [Sổ nợ kỹ thuật](../../technical-debt.md)

### Trình tự triển khai

| Task | Kết quả | Phụ thuộc chính |
| --- | --- | --- |
| [M4-W.1 · Locked Notes core và SQLCipher](../005-note-lock/task-003-locked-notes-core-and-sqlcipher.md) | NLK, khóa/mở khóa, chuyển dữ liệu dẫn xuất theo chính sách, SQLCipher + chuyển kho cũ, auto-lock | `notes-crypto` (M3) |
| [M4-W.2 · Locked Notes UI và Windows Hello](../005-note-lock/task-004-locked-notes-ui-windows-hello.md) | UI khóa/mở khóa, Windows Hello, kho khóa DPAPI/PasswordVault, auto-lock phía Windows | M4-W.1 |
| [M4-W.3 · Core bảng, tag và Smart Folders](../001-note-library-and-search/task-004-tables-tags-smart-folders-core.md) | Bảng đầy đủ (hàng/cột), tag inline → `note_tags`, DSL Smart Folders, thư mục con | Editor M2/M3 |
| [M4-W.4 · UI tổ chức, Gallery và Quick Note](../001-note-library-and-search/task-011-organization-ui-gallery-quick-note.md) | UI bảng, Tag Browser (AND), Smart Folders, Gallery View, Quick Note `Win+Alt+N`, filter chips | M4-W.3 |
| [M4-W.5 · Import/Export và ma trận giữ trường](../003-attachments-links-and-import-export/task-004-import-export.md) | Export MD/HTML/PDF, import Markdown folder + Apple Notes HTML, fixture dùng chung và ma trận trường | M4-W.3 |
| [M4-W.6 · Bản cài Windows, cài mới và nâng cấp](task-006-windows-installer-and-upgrade.md) | MSIX, cài mới, nâng cấp giữ dữ liệu, phím tắt/focus/Narrator ở luồng chính | M4-W.2, M4-W.4, M4-W.5 |
| [M4-W.7 · Sao lưu/khôi phục backend và quyết định compaction](../006-device-sync/task-009-backend-backup-restore-and-compaction-decision.md) | Runbook khôi phục PostgreSQL + MinIO, client đồng bộ tiếp sau phục hồi, số đo và quyết định `TD-002` | Backend M3 |
| [M4-W.9.1 · Projection canvas và ánh xạ TOM ↔ block](../002-note-editing/task-007-canvas-projection-mapping.md) | Editor canvas liền mạch: một `RichEditBox` cho chuỗi paragraph liên tiếp, không viền, style đoạn, Enter/Backspace, ánh xạ offset tiếng Việt/emoji | Editor M2.3 |
| [M4-W.9.2 · Checklist trong canvas](../002-note-editing/task-026-canvas-checklists.md) | Checkbox glyph bấm được trong canvas, `[] `, Tab/Shift+Tab, tự sắp khi bật | M4-W.9.1 |
| [M4-W.9.3 · Chỉnh sửa xuyên khối và chuyển vùng](../002-note-editing/task-008-canvas-cross-block-editing.md) | Chọn/xóa/định dạng xuyên đoạn, con trỏ qua bảng/ảnh/thẻ liên kết, reload sau sync giữ vùng chọn | M4-W.9.1 |
| [M4-W.9.4 · Nghiệm thu canvas và cập nhật nợ](../002-note-editing/task-009-canvas-acceptance.md) | Toàn bộ ca editor đạt lại, UniKey/Telex, hiệu năng, cập nhật nợ kỹ thuật | M4-W.9.1 – W.9.3 |
| [M4-W.10 · Danh sách và canvas theo spec mới](../002-note-editing/plan.md#windows--danh-sách-ghi-chú-và-canvas-theo-đặc-tả-mới) | List View duy nhất, một vùng nhập cho toàn ghi chú, nhịp dòng và kiểm chứng MSIX | Baseline M4-W.9, bản cài từ M4-W.6 |
| [M4-W.8 · Nghiệm thu Desktop 1.0 phần Windows](task-007-desktop-acceptance.md) | Biên bản nghiệm thu, ca liên tính năng (khóa × sync × import/export × nâng cấp × phục hồi), cập nhật nợ kỹ thuật | M4-W.1 – M4-W.7, M4-W.10.5 |

M4-W.1 và M4-W.3 độc lập ở đầu mốc. M4-W.7 có thể chạy sau khi backend M3 ổn định. Nhóm [M4-W.9](../002-note-editing/plan.md#editor-canvas-liền-mạch--windows-m4-w9) cung cấp baseline canvas phân khúc. [M4-W.10](../002-note-editing/plan.md#windows--danh-sách-ghi-chú-và-canvas-theo-đặc-tả-mới) tiếp tục các ca Windows còn mở và cung cấp kết quả trước khi chốt M4-W.8.

### Điều kiện đóng mốc (phần Windows)

- Locked Notes hoạt động cục bộ theo [chính sách lưu trữ](../../architecture/storage.md#34-chính-sách-lưu-trữ-locked-notes) và [spec E2EE §7.1](../../architecture/security.md#71-mã-hóa-cơ-sở-dữ-liệu-cục-bộ): kho dùng SQLCipher (kể cả WAL) trước khi bật tính năng; ghi chú tạo trước khi khóa, dữ liệu dẫn xuất trong FTS, thumbnail, tag và trạng thái sau khi khóa lại hoặc khởi động lại đều đúng chính sách; Windows Hello và auto-lock (Lock Now, hết hạn N phút, khóa màn hình/sleep) đạt.
- Ghi chú khóa không rò rỉ nội dung qua tìm kiếm, bộ lọc hoặc hàng ghi chú, kể cả thumbnail. Bật sync bị chặn khi thư viện có ghi chú khóa và thao tác khóa bị chặn trên thư viện đã sync (`TD-003` giữ trạng thái Open cho phần đồng bộ).
- Bảng, tag, Smart Folders, Quick Note và import/export đạt ca theo [hành vi tham chiếu Phase 4+](../002-note-editing/spec.md#hành-vi-tham-chiếu-và-nghiệm-thu). Ma trận giữ trường import/export có bằng chứng trên bộ fixture dùng chung cho từng định dạng.
- Danh sách ghi chú có một cột. Editor có một vùng nhập bao gồm nội dung từng ô bảng, chọn và chỉnh sửa xuyên khối, với nhịp dòng theo đặc tả. [M4-W.10.5](../002-note-editing/task-012-windows-acceptance.md)
- MSIX cài mới và nâng cấp từ bản trước giữ nguyên dữ liệu; phím tắt, focus bàn phím và Narrator đạt ở các luồng chính trên bản cài.
- Diễn tập khôi phục PostgreSQL + MinIO từ bản sao lưu thành công; client tiếp tục đồng bộ đúng sau phục hồi (không nhân bản delta nhờ `client_op_id`, cursor nhất quán). Có số đo log/chi phí bootstrap và quyết định ghi rõ cho `TD-002`.
- Cập nhật trạng thái các mục liên quan trong [sổ nợ kỹ thuật](../../technical-debt.md) và lập biên bản nghiệm thu M4 phần Windows.

## Build và phát hành Windows

Chuẩn bị bản chạy độc lập trên Windows, kiểm soát cấu hình Native AOT, nội dung và kích thước gói.

Các task dưới đây lưu phạm vi, phụ thuộc và kết quả kiểm tra ban đầu.
