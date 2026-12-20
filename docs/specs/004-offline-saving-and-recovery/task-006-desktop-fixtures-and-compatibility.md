# M2.5 · Fixture chung và tương thích hai chiều

**Phụ thuộc** — [Fixture M0](../../../fixtures/m0/README.md) để chuẩn bị. Chạy đủ sau [M0.6](../002-note-editing/task-006-editor-prototype-acceptance.md), M1 và [M2.1](task-005-windows-build-and-offline-ffi.md), [M2.2](../001-note-library-and-search/task-003-windows-navigation-and-search.md), [M2.3](../002-note-editing/task-025-windows-editor.md), [M2.4](../003-attachments-links-and-import-export/task-003-windows-attachments-and-links.md).

## Phạm vi

Phiên bản hóa fixture desktop có kết quả kỳ vọng, gồm dữ liệu thư mục/ghi chú, tiếng Việt, emoji, vùng chọn, rich text, checklist, bảng mẫu, ảnh và liên kết. Dùng cùng dữ liệu và kết quả kỳ vọng cho kiểm thử hợp đồng FFI và ca nghiệm thu native. Ghi thao tác riêng cho phím tắt và điều hướng mỗi OS.

## Tiêu chí nghiệm thu

- [x] Fixture, lệnh chuẩn bị và ma trận ca có thể chạy lại từ trạng thái dữ liệu sạch. Ma trận bao phủ ca editor M0 và luồng M1, gồm thư mục, xóa/khôi phục, tìm kiếm tiếng Việt, phím tắt và focus.
- [ ] Kiểm thử Swift và C# gọi vào Rust thật. Cả hai kiểm tra UTF-16 và range lỗi, round-trip tài liệu, commit/ACK, callback bất đồng bộ và vòng đời tài nguyên qua các lượt mở/đóng lặp lại.
- [ ] Từ bản sao cùng fixture, A sửa và lưu offline, đóng phiên rồi chuyển dữ liệu bằng quy trình fixture nhất quán, gồm cả blob. B mở, kiểm tra, sửa và lưu. A đọc lại kết quả. Chạy quy trình với cả macOS và Windows ở vai trò A.
- [ ] Ghi lại cách chuyển bản sao DB SQLCipher đã chốt và blob cho fixture tổng hợp. Kiểm chứng kho đích mở bản sao đã mã hóa bằng Keychain hoặc DPAPI như thông thường. Quy trình thử thực hiện trên kho riêng và giữ nguyên chính sách khóa của bản app thông thường.
- [ ] Đối chiếu nội dung, định dạng, checklist, bảng mẫu, vị trí và hash ảnh, ID đích và kiểu nhãn liên kết sau mỗi lần mở. Lưu log và kết quả cho từng chiều cùng phiên bản fixture.

## Tiến độ 01/12/2026

**Bị chặn đến khi M1.8 đạt.** Windows đã chạy với fixture desktop v1. macOS Release đã mở và sửa fixture schema 1 qua Swift/UniFFI. Còn chạy đủ bộ hợp đồng Swift/C# và hai vòng chuyển DB sau khi cả hai app đã ghi vào kho SQLCipher. [Fixture desktop v1](../../../fixtures/m2/README.md) · [Biên bản M2 Windows](m2-windows-acceptance.md) · [Kết quả macOS](task-009-macos-desktop-offline.md)

[Kế hoạch đóng M1.8 và M2](plan.md#đóng-m18-và-nghiệm-thu-m2-hai-chiều) · [Kế hoạch M2](plan.md#m2--windows-offline-và-nghiệm-thu-desktop-chung) · [Chiến lược kiểm thử](../007-installation-and-updates/spec.md#chiến-lược-kiểm-thử-testing-strategy)

[Đặc tả · AC-06](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
