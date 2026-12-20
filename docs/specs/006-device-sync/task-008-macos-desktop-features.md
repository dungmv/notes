# MAC.2 — Đồng bộ, bảo mật và tính năng desktop

[Kế hoạch Notes Desktop trên macOS](../007-installation-and-updates/plan.md#notes-desktop-trên-macos)

## Phạm vi

Đồng bộ E2EE, quản lý tài khoản và thiết bị, Keychain/Touch ID, Locked Notes, bảng, tag, Smart Folders, Quick Note và import/export.

## Phụ thuộc

MAC.1 và backend M3 cho ca đồng bộ thật.

## Tiêu chí nghiệm thu

- [x] Kiểm tra bảng, link, tag, Smart Folder, tạo/xóa/khôi phục, Locked Notes và xuất Markdown, HTML, PDF qua Swift/UniFFI.
- [x] Sau khi nhập lại Markdown, tìm bằng tiếng Việt không dấu trả về ghi chú đã nhập.
- [x] Kiểm tra mở khóa bằng mật khẩu, từ chối mật khẩu sai, lưu sửa đổi trong phiên đã mở khóa, đọc ảnh mã hóa và khóa lại.
- [ ] Kiểm chứng hội tụ với client Windows qua backend thật, khôi phục tài khoản và thu hồi thiết bị.
- [ ] Thử hạn phiên, khóa màn hình, ngủ máy và mở lại bằng Touch ID.

## Kết quả ngày 30/11/2026

Bản app lấy từ DMG qua các ca local trên máy Apple Silicon. Bộ kiểm thử Rust qua hội tụ E2EE với transport thử, gồm thao tác offline, blob và phục hồi. Ca backend live cần dịch vụ thử đang chạy và cặp client macOS–Windows. Máy build hiện chưa có danh tính Developer ID để xác minh Keychain bảo vệ bằng Touch ID trên bản phân phối.

[Đặc tả · AC-08](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
