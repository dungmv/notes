# Icon Notes cho macOS

## Phạm vi

Dùng [icon Notes gốc](../../../assets/notes-icon.png) cho target macOS. Khai báo `AppIcon` làm icon chính của cả bản Debug lẫn Release.

## Phụ thuộc

[Icon Notes](task-002-windows-notes-app-icon.md), [dự án Xcode](../../../clients/macos/Notes.xcodeproj/project.pbxproj) và máy Apple Silicon có Xcode để kiểm tra `Notes.app`.

## Tiêu chí nghiệm thu

- [x] Catalog `AppIcon` có đủ mười ảnh macOS từ 16 × 16 đến 512 × 512 point ở 1× và 2×, đúng kích thước pixel và giữ nền trong suốt.
- [x] Target Notes đưa catalog vào Resources và chọn `AppIcon` trong cả Debug lẫn Release.
- [ ] Build `Notes.app` bằng Xcode và kiểm tra icon trong Finder và Dock. Workspace Windows hiện chỉ kiểm chứng được tài nguyên và cấu hình dự án.

[Đặc tả · AC-01](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
