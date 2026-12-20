# Đặc tả chức năng Notes

[Kiến trúc hệ thống](../architecture/README.md) · [Quy trình SDD](../../AGENTS.md)

## 1. Tầm nhìn & Mục tiêu

- **Trải nghiệm tham chiếu**. Apple Notes trên macOS là chuẩn hành vi cho các luồng ghi, tổ chức và tìm lại ghi chú. Client dùng UI native và quy ước của hệ điều hành. Các hành vi chung và ngoại lệ được mô tả trong [spec editor](002-note-editing/spec.md#hành-vi-soạn-thảo).
- **Nghiên cứu công nghệ**. Dự án dùng prototype và ca kiểm thử để đánh giá native editor qua FFI, hội tụ và bảo toàn ý định khi sửa offline, cùng vòng đời khóa E2EE. Tiến độ được đánh giá theo kết quả kiểm chứng và chất lượng trải nghiệm. Phân phối qua store và mở rộng hạ tầng theo sau nhu cầu sử dụng hoặc câu hỏi nghiên cứu cụ thể.
- **Offline-first và sync đa thiết bị**. Có thể ghi và tìm kiếm khi mất mạng. Thay đổi đã xác nhận lưu tồn tại sau khi khởi động lại. Thiết bị hội tụ khi kết nối lại theo [hợp đồng sync](../architecture/sync.md#04-đồng-bộ-hóa--bảo-mật).

## 2. Tra cứu theo tính năng

[Thứ tự triển khai P0–P3 cho đồng bộ, editor và tìm kiếm](006-device-sync/plan.md#thứ-tự-triển-khai)

Mỗi mã xác định một tính năng xuyên suốt các nền tảng. Mở đặc tả để xem hành vi và tiêu chí nghiệm thu, hoặc mở kế hoạch để tra task và các mốc đã triển khai.

| Mã | Tính năng | Phạm vi | Triển khai | Task |
| --- | --- | --- | --- | ---: |
| 001 | [Tổ chức và tìm kiếm ghi chú](001-note-library-and-search/spec.md) | Tạo ghi chú nhanh, quản lý thư mục và thẻ, ghim, lọc và tìm kiếm trong thư viện. | [Kế hoạch](001-note-library-and-search/plan.md) | 26 |
| 002 | [Soạn thảo ghi chú](002-note-editing/spec.md) | Nhập văn bản, định dạng, chọn nội dung, sửa bảng, checklist và danh sách trong một vùng soạn thảo. | [Kế hoạch](002-note-editing/plan.md) | 44 |
| 003 | [Đính kèm, liên kết và nhập xuất ghi chú](003-attachments-links-and-import-export/spec.md) | Chèn ảnh, liên kết tới ghi chú khác và chuyển nội dung giữa Notes với các định dạng tệp. | [Kế hoạch](003-attachments-links-and-import-export/plan.md) | 4 |
| 004 | [Lưu ngoại tuyến và khôi phục dữ liệu](004-offline-saving-and-recovery/spec.md) | Lưu khi mất mạng, mở lại sau khi thoát, xử lý lỗi ghi và chuyển dữ liệu giữa các phiên bản. | [Kế hoạch](004-offline-saving-and-recovery/plan.md) | 9 |
| 005 | [Khóa và mở khóa ghi chú](005-note-lock/spec.md) | Bảo vệ từng ghi chú bằng mật khẩu hoặc xác thực hệ thống và kiểm soát nội dung hiển thị khi khóa. | [Kế hoạch](005-note-lock/plan.md) | 4 |
| 006 | [Đồng bộ giữa các thiết bị](006-device-sync/spec.md) | Đăng nhập, khôi phục tài khoản, quản lý thiết bị và đồng bộ thay đổi cùng tệp đính kèm qua API. | [Kế hoạch](006-device-sync/plan.md) | 16 |
| 007 | [Cài đặt, khởi chạy và cập nhật](007-installation-and-updates/spec.md) | Chuẩn bị gói ứng dụng, cài đặt, khởi chạy và nâng cấp trên máy người dùng. | [Kế hoạch](007-installation-and-updates/plan.md) | 15 |

[Mockup macOS và Windows](../ui-ux/README.md) · [Lộ trình](../roadmap.md) · [Nợ kỹ thuật](../technical-debt.md)
