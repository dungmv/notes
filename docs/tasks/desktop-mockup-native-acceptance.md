# UI.4 · Nghiệm thu giao diện native

[Kế hoạch hoàn thiện giao diện desktop](../plans/20261202154010-desktop-mockup-parity.md)

Ma trận WinUI và bằng chứng Windows được theo dõi tại [UI.W.4](./windows-mockup-native-verification.md).

## Phạm vi

Nghiệm thu ma trận giao diện trên hai app native và liên kết kết quả với từng mốc phát hành.

## Phụ thuộc

[UI.1 · Thư viện và cửa sổ hẹp macOS](./desktop-mockup-macos-library-and-compact.md) · [UI.2 · Màn hình chính và Cài đặt Windows](./desktop-mockup-windows-shell-and-settings.md) · [UI.3 · Ghi chú khóa và Quick Note](./desktop-mockup-locked-note-and-quick-note.md) · [UX.5](./desktop-ux-5-acceptance.md) · [M4-W.10.5](./m4-windows-10-5-windows-acceptance.md). Cần Apple Silicon có Xcode, phiên Windows tương tác, cấu hình Touch ID/Windows Hello cho ca sinh trắc học và môi trường sync M3 cho các ca đồng bộ.

## Tiêu chí nghiệm thu

- [ ] Chụp màn hình chính sáng/tối, cửa sổ hẹp, màn hình khóa và Quick Note trên mỗi OS. Với ảnh theme tối, chụp menu bảng theo ngữ cảnh trên macOS và flyout Cài đặt trên Windows. Gắn ảnh với từng mockup, commit ứng viên, OS, kích thước, tỷ lệ hiển thị và fixture.
- [ ] Chạy thao tác chuột và bàn phím cho sidebar, tìm kiếm, toolbar và menu. Kiểm tra focus khi mở/đóng menu, tên đọc bằng VoiceOver và Narrator, tương phản chữ/chỉ báo và điều hướng trong cửa sổ hẹp.
- [ ] Chạy ca ghi chú hỗn hợp bằng Telex cạnh emoji trong đoạn và ô bảng, chuyển Title sang Body, kiểm tra danh sách, thêm hàng/cột từ ô giữa và cuối, undo/redo rồi lưu và mở lại. So sánh nhịp dòng, lề, đệm và viền ô với [quy tắc typography và bảng](../ui-ux/README.md#4-quy-tắc-typography-nhịp-dòng--bảng-chung-cho-cả-2-nền-tảng).
- [ ] Ghi kết quả hồi quy offline theo thứ tự M1.8 rồi M2, kết quả trạng thái sync ở M3 và kết quả khóa/Quick Note trên bản cài ứng viên M4. Cập nhật task tương ứng và sổ nợ kỹ thuật khi có lỗi còn mở.

## Tiến độ ngày 02/12/2026

**Chưa bắt đầu.** UX.5 và Windows UI polish có bằng chứng riêng cho editor và một số kích thước WinUI. Ma trận đủ mockup trên hai app native chưa có kết quả.
