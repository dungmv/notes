# 007 · Cài đặt, khởi chạy và cập nhật

Chuẩn bị gói ứng dụng, cài đặt, khởi chạy và nâng cấp trên máy người dùng.

[Danh mục](../README.md) · [Kế hoạch](plan.md) · [Tiêu chí nghiệm thu](#tiêu-chí-nghiệm-thu)

Kiểm tra bản cài mới trên máy sạch và đối chiếu dữ liệu người dùng trước và sau nâng cấp.

## Yêu cầu ứng dụng và nghiệm thu bản phát hành

[Kiến trúc client, tích hợp hệ điều hành và nền tảng dự kiến](../../architecture/clients.md)

### macOS Client (SwiftUI + AppKit)

- **Phiên bản tối thiểu**: macOS 14.0+ (Sonoma) / macOS 15.0+ (Sequoia) để sử dụng `NavigationSplitView`, SwiftUI và AppKit.
- **Tích hợp Native**:
  - **Layout**: `NavigationSplitView` 3 cột, hỗ trợ ẩn/hiện Sidebar, Toolbar chuẩn macOS.
  - **Danh sách ghi chú** luôn hiển thị một cột, với hàng được chọn theo giao diện hệ thống. Thanh tìm kiếm nằm cố định ở đầu cột và có thao tác xóa truy vấn. Trạng thái trống hoặc tìm kiếm không có kết quả hiển thị bên dưới thanh tìm kiếm.
  - **Phím tắt chuẩn Apple Notes**:
    - `Cmd+N`: Tạo ghi chú mới.
    - `Cmd+F` / `Cmd+Opt+F`: Tìm trong ghi chú / Tìm toàn bộ ghi chú.
    - `Cmd+Shift+L`: Tạo hoặc toggle Checklist.
    - `Cmd+Shift+T` / `H` / `B`: Title / Heading / Body.
    - `Cmd+K`: Chèn liên kết. Gõ `>>` trong editor để gợi ý ghi chú đích.

---

### Windows Client (WinUI 3 / Windows App SDK)

- **Phiên bản tối thiểu**: Windows 10 (1809+) / Windows 11 (khuyến nghị để có Mica/Fluent Design đầy đủ).
- **Thiết kế & UX (Fluent Design)**:
  - **Backdrop**: `MicaBackdrop` (chế độ tối/sáng tự động theo Windows Theme).
  - **Layout**: 3 cột sử dụng `NavigationView` (hoặc custom `Grid` + `SplitView` có thanh kéo chỉnh độ rộng cột). Cột ghi chú dùng List View theo [đặc tả chung](../001-note-library-and-search/spec.md#bố-cục-thư-viện).
  - **Phím tắt tương ứng**: `Ctrl+N`, `Ctrl+F`, `Ctrl+Shift+F`, `Ctrl+Shift+L`, `Ctrl+K`, v.v.

### Chiến lược Kiểm thử (Testing Strategy)

| Tầng | Loại Test | Mục tiêu |
| :--- | :--- | :--- |
| **Rust Core** | Unit & Property-based Tests (`proptest`) | Đảm bảo CRDT merge ngẫu nhiên luôn hội tụ (convergence), crypto encrypt/decrypt chuẩn xác, FTS5 tìm tiếng Việt đúng. |
| **Storage & Sync** | Integration Tests | Test SQLite migrations, rollback khi crash, sync 2 client giả lập (concurrent edits + offline conflicts). |
| **FFI Boundary** | Contract / Binding Tests | Chạy Swift test & C# xUnit test gọi trực tiếp vào `notes-ffi` để kiểm tra memory leak, UTF-16 offset, và async callbacks. |
| **UI Clients** | UI Automation Tests | XCUITest (macOS) và WinAppDriver / Appium (Windows) cho các luồng chính: tạo note, checklist, khóa note và tìm kiếm theo [các mốc nghiệm thu](../002-note-editing/spec.md#hành-vi-tham-chiếu-và-nghiệm-thu). |

---

### Lộ trình Triển khai (Roadmap)

| Mốc | Phạm vi | Điều kiện hoàn thành |
| :--- | :--- | :--- |
| **Phase 1 — Prototype editor và FFI** | Dựng một editor thử trên mỗi hệ điều hành, với Rust core và cùng tài liệu mẫu. | Chạy bộ ca editor, ghi lại hệ điều hành, adapter, ca đạt/chưa đạt và lý do chọn adapter. Đo độ trễ gõ và áp patch trên cùng bộ dữ liệu. |
| **Phase 2 — Ghi chú offline trên macOS và Windows** | Hoàn thiện một luồng tạo, sửa, tổ chức và tìm lại ghi chú bằng sidebar, danh sách và editor. Có checklist, ảnh dán, liên kết ghi chú và tìm kiếm tiếng Việt. | Các luồng Phase 1–2 trong spec editor đạt trên cả hai client. Kill tiến trình sau xác nhận đã lưu và mở lại vẫn đọc được nội dung cùng ảnh đã lưu. |
| **Phase 3 — Đồng bộ E2EE hai thiết bị** | Dùng một bản self-host đơn node gồm Spring Boot, PostgreSQL và object storage tương thích S3. Client dùng polling, đồng bộ ngay khi quay lại app hoặc có mạng trở lại, và có nút **Đồng bộ ngay**. | Hai client hội tụ khi sửa offline. Kiểm tra retry, commit đồng thời, phân trang, polling, nút thủ công và các trigger trùng nhau. Đo từ lúc A xác nhận đã lưu đến lúc B hiển thị bản sửa khi B đang mở và khi B vừa quay lại app. Kiểm tra thêm thiết bị, khôi phục tài khoản và thu hồi quyền truy cập API của thiết bị. |
| **Phase 4+ — Tính năng và nền tảng mở rộng** | Locked Notes cục bộ, bảng đầy đủ, Smart Folders, Quick Note, import/export và Linux/iOS/Android đi theo kết quả thử nghiệm. | Tính năng mới có ca nghiệm thu theo hành vi tham chiếu. Client mới đọc và sửa được tài liệu chung. Locked Notes phải đạt tiêu chí lưu trữ cục bộ và vòng đời khóa trước khi bật đồng bộ. |

Mỗi thử nghiệm ghi câu hỏi, dữ liệu mẫu, môi trường, tiêu chí đạt, kết quả và quyết định kỹ thuật. Với Phase 3, ghi riêng kết quả hội tụ của tài liệu và kết quả giữ các thay đổi độc lập. Compaction, HA, kiểm thử tải quy mô lớn và phân phối qua store có thể được triển khai theo nhu cầu của các mốc sau.

## Tiêu chí nghiệm thu

Mỗi mã áp dụng cho toàn bộ điều kiện nghiệm thu của task tương ứng.
- **AC-01** — [Icon Notes cho macOS](task-001-macos-notes-app-icon.md#tiêu-chí-nghiệm-thu)
- **AC-02** — [Icon Notes cho Windows](task-002-windows-notes-app-icon.md#tiêu-chí-nghiệm-thu)
- **AC-03** — [Tạo dự án WinUI 3](task-003-create-winui-project.md#tiêu-chí-nghiệm-thu)
- **AC-04** — [MAC.3 — Đóng gói và nghiệm thu](task-004-macos-desktop-release.md#tiêu-chí-nghiệm-thu)
- **AC-05** — [RUN.MACOS — Launcher macOS](task-005-run-macos.md#tiêu-chí-nghiệm-thu)
- **AC-06** — [M4-W.6 · Bản cài Windows MSIX, cài mới và nâng cấp](task-006-windows-installer-and-upgrade.md#tiêu-chí-nghiệm-thu)
- **AC-07** — [M4-W.8 · Nghiệm thu Desktop 1.0 phần Windows](task-007-desktop-acceptance.md#tiêu-chí-nghiệm-thu)
- **AC-08** — [Chạy Notes trên Windows với một lệnh](task-008-windows-run-script.md#tiêu-chí-nghiệm-thu)
- **AC-09** — [Giảm cảnh báo khi chạy Notes trên Windows](task-009-windows-run-build-warnings.md#tiêu-chí-nghiệm-thu)
- **AC-10** — [Build và mở bản Notes standalone trên Windows](task-010-windows-standalone-build-and-run.md#tiêu-chí-nghiệm-thu)
- **AC-11** — [Windows — Build bản Release standalone](task-011-windows-standalone-release.md#tiêu-chí-nghiệm-thu)
- **AC-12** — [Windows — Release standalone Native AOT](task-012-windows-native-aot.md#tiêu-chí-nghiệm-thu)
- **AC-13** — [Windows — Giảm dung lượng bản Native AOT](task-013-windows-release-size.md)
- **AC-14** — [Windows — Ghi đè bản Release](task-014-windows-release-in-place.md#tiêu-chí-nghiệm-thu)
- **AC-15** — [Windows — Giữ gói mặc định và chỉ loại PDB](task-015-windows-release-default-packages.md#tiêu-chí-nghiệm-thu)
