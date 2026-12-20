# UI.4 · Nghiệm thu giao diện native

[Kế hoạch hoàn thiện giao diện desktop](plan.md#hoàn-thiện-giao-diện-desktop-theo-mockup)

Ma trận WinUI và bằng chứng Windows được theo dõi tại [UI.W.4](task-025-windows-mockup-native-verification.md).

## Phạm vi

Nghiệm thu ma trận giao diện trên hai app native và liên kết kết quả với từng mốc phát hành.

## Phụ thuộc

[UI.1 · Thư viện và cửa sổ hẹp macOS](task-014-desktop-mockup-macos-library-and-compact.md) · [UI.2 · Màn hình chính và Cài đặt Windows](task-015-desktop-mockup-windows-shell-and-settings.md) · [UI.3 · Ghi chú khóa và Quick Note](../005-note-lock/task-001-desktop-mockup-locked-note-and-quick-note.md) · [UX.5](task-022-acceptance.md) · [M4-W.10.5](../002-note-editing/task-012-windows-acceptance.md). Cần Apple Silicon có Xcode, phiên Windows tương tác, cấu hình Touch ID/Windows Hello cho ca sinh trắc học và môi trường sync M3 cho các ca đồng bộ.

## Tiêu chí nghiệm thu

- [ ] Chụp màn hình chính sáng/tối, cửa sổ hẹp, màn hình khóa và Quick Note trên mỗi OS. Với ảnh theme tối, chụp menu bảng theo ngữ cảnh trên macOS và flyout Cài đặt trên Windows. Gắn ảnh với từng mockup, commit ứng viên, OS, kích thước, tỷ lệ hiển thị và fixture.
- [ ] Chạy thao tác chuột và bàn phím cho sidebar, tìm kiếm, toolbar và menu. Kiểm tra focus khi mở/đóng menu, tên đọc bằng VoiceOver và Narrator, tương phản chữ/chỉ báo và điều hướng trong cửa sổ hẹp.
- [ ] Chạy ca ghi chú hỗn hợp bằng Telex cạnh emoji trong đoạn và ô bảng, chuyển Title sang Body, kiểm tra danh sách, thêm hàng/cột từ ô giữa và cuối, undo/redo rồi lưu và mở lại. So sánh nhịp dòng, lề, đệm và viền ô với [quy tắc typography và bảng](../../ui-ux/README.md#4-quy-tắc-typography-nhịp-dòng--bảng-chung-cho-cả-2-nền-tảng).
- [ ] Ghi kết quả hồi quy offline theo thứ tự M1.8 rồi M2, kết quả trạng thái sync ở M3 và kết quả khóa/Quick Note trên bản cài ứng viên M4. Cập nhật task tương ứng và sổ nợ kỹ thuật khi có lỗi còn mở.

## Tiến độ ngày 03/12/2026

**Đang thực hiện.** Đã đối chiếu cửa sổ sáng, cửa sổ hẹp và Quick Note của bản Release arm64 từ cây thay đổi UI macOS trên nền `ba5c8c1`, chạy trên macOS 27.2.1 (26B131). Fixture biệt lập gồm kho trống và ghi chú có Title, nội dung tiếng Việt và tag. Cửa sổ chính 1.100 × 700 pt và 757 × 949 pt ở 2×. Bài kiểm tra native `--verify-desktop fixtures/m1/pixel.png` đạt với fixture hỗn hợp, SQLCipher, khóa/mật khẩu, Quick Note và thao tác bảng. [Chi tiết UI.1](task-014-desktop-mockup-macos-library-and-compact.md) · [Chi tiết UI.3](../005-note-lock/task-001-desktop-mockup-locked-note-and-quick-note.md)

Bản thử Release đặt `darkAqua` riêng trong tiến trình cho thấy màu tối của ba cột, hàng đang chọn, tag, checklist tròn và bảng. Menu Bảng hiện đủ lệnh theo vị trí con trỏ. Đã nhấn Esc rồi nhập tiếp vào ô đang mở.

Ma trận còn chờ bộ ảnh lưu cùng bản ứng viên, màn hình khóa có gợi ý, các ca VoiceOver/Telex bằng bàn phím, phím Quick Note toàn cục trong phiên không có bản Notes khác cạnh tranh, Touch ID trên bản ký phát hành và trạng thái đồng bộ M3 hai thiết bị. [TD-023, TD-025 và TD-036](../../technical-debt.md#active-technical-debt)

[Đặc tả · AC-24](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
