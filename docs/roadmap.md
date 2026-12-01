# Roadmap phát triển Notes

*Cập nhật ngày 01/12/2026 theo kết quả đánh giá `b7d3cf8`.*

**MVP** là bản macOS dùng được hằng ngày khi offline. Người dùng có thể tạo, sửa, sắp xếp và tìm lại ghi chú tiếng Việt, với checklist, ảnh và liên kết giữa các ghi chú. **Desktop 1.0** hoàn thiện trải nghiệm trên macOS và Windows, đồng bộ mã hóa đầu cuối (E2EE), khóa ghi chú cục bộ và có quy trình nâng cấp, sao lưu, khôi phục đã được thử nghiệm.

Hai client native đã dùng chung Rust core cho lưu trữ SQLite/SQLCipher, editor CRDT, ảnh và tìm kiếm tiếng Việt. macOS đã có đủ chức năng MVP để thử nội bộ. Ưu tiên nghiệm thu là đóng **M1.8 trên macOS**, sau đó hoàn tất **M2 hai chiều macOS–Windows**. [Kế hoạch đóng M1.8 và M2](./plans/20261201135148-close-m1-8-and-m2-acceptance.md)

## Ưu tiên sản phẩm · Thanh công cụ và canvas

Đợt UI/UX này tập trung vào **thanh công cụ, bảng và cấu trúc văn bản trong canvas** trên macOS và Windows. [Kế hoạch UI/UX desktop](./plans/20261201140657-desktop-ui-ux.md)

| Thứ tự | Phạm vi | Kết quả để chuyển bước |
| --- | --- | --- |
| **1. Thanh công cụ** | Đưa **Kiểu đoạn**, **Danh sách**, **Checklist** và **Bảng** vào nhóm soạn thảo dễ tìm. Hiện kiểu hiện tại và lệnh bảng theo ô đang chọn. | Gọi được lệnh bằng chuột hoặc bàn phím và tiếp tục gõ tại đúng vị trí sau khi dùng menu. |
| **2. Bảng trong canvas** | Căn lề bảng và văn bản, chỉnh đường kẻ, khoảng đệm, xuống dòng và chỉ báo ô đang sửa. Đưa **Thêm hàng sau** và **Thêm cột sau** vào ngữ cảnh ô. | Thêm đúng vị trí từ ô giữa hoặc ô cuối, đặt con trỏ vào ô mới, giữ dữ liệu các ô cũ và mở lại đúng cấu trúc. |
| **3. Title, checklist và danh sách** | Dòng đầu ghi chú mới dùng **Title** trong canvas. Chuẩn hóa checkbox, danh sách đánh số và danh sách dấu đầu dòng. | Enter sau Title tạo đoạn Body. Checklist và danh sách tiếp tục hoặc kết thúc đúng khi nhấn Enter, có căn lề khi xuống dòng và giữ nội dung sau undo, lưu và mở lại. |
| **4. Nghiệm thu** | Chạy cùng ghi chú hỗn hợp trên hai OS, kiểm tra cửa sổ hẹp, Telex, bàn phím và lưu lại. | Có ảnh trước/sau và kết quả từng ca trên editor native. Các ca M1.8/M2 bị ảnh hưởng đã được chạy lại trên build ứng viên. |

Các cải tiến thư viện, tìm kiếm và trạng thái toàn app dành cho đợt UI/UX sau. Các lượt nghiệm thu offline vẫn theo thứ tự M1.8 rồi M2, với commit bản ứng viên được ghi rõ.

Các thay đổi editor đã có trong mã nguồn hai client. Windows đã qua bộ kiểm tra hồi quy và các ca thêm hàng/cột, Title, checklist và danh sách. Nghiệm thu macOS đang chờ môi trường chạy native. [Kết quả kiểm tra](./tasks/desktop-ux-5-acceptance.md)

## Các mốc phát hành

| Mốc | Kết quả người dùng nhận được | Điều kiện chuyển mốc |
| --- | --- | --- |
| M0 · Prototype (Phase 1) | Editor thử nghiệm trên macOS và Windows dùng chung tài liệu Rust | Chốt adapter từng nền tảng dựa trên kết quả kiểm thử thao tác và đo độ trễ. |
| M1 · MVP macOS (Phase 2) | Ghi chú offline, tìm kiếm tiếng Việt, checklist, ảnh và liên kết ghi chú | Toàn bộ luồng MVP chạy trên macOS. Ghi chú và ảnh đã báo lưu còn nguyên sau khi dừng tiến trình và mở lại. |
| M2 · Desktop offline (Phase 2) | Windows có cùng các luồng offline với macOS | Cả hai client đạt cùng bộ ca nghiệm thu và đọc, sửa được tài liệu mẫu dùng chung. |
| M3 · Beta đồng bộ E2EE (Phase 3) | Hai thiết bị đồng bộ qua backend self-host | Hai client hội tụ sau khi sửa offline, giữ được các thay đổi độc lập và vượt qua các ca thử phục hồi, thu hồi phiên và toàn vẹn dữ liệu. |
| M4 · Desktop 1.0 (Phase 4) | Bản desktop ổn định, có khóa ghi chú cục bộ, tính năng tổ chức nâng cao và import/export | Hai client đạt ca nghiệm thu desktop. Bản cài, nâng cấp dữ liệu và khôi phục từ bản sao lưu đã được kiểm chứng. |
| M5 · Mở rộng nền tảng (Phase 4+) | Linux, iOS/iPadOS hoặc Android theo nhu cầu đã xác định | Mỗi client đạt bộ ca tương thích tài liệu, đồng bộ và quản lý khóa trước khi phát hành. |

Thứ tự phát hành là macOS offline, Windows offline, beta đồng bộ rồi Desktop 1.0. Prototype Windows bắt đầu từ M0 để kiểm chứng định dạng tài liệu và hợp đồng FFI trước khi mở rộng editor macOS. Roadmap dùng tiêu chí nghiệm thu để xác định thời điểm phát hành. Công việc triển khai chi tiết cho từng mốc được lưu trong [docs/plans](./plans/) theo [quy ước dự án](../AGENTS.md). [Lộ trình trong đặc tả client](./specs/05-platform-clients-and-roadmap.md#5-lộ-trình-triển-khai-roadmap)

## M0 · Kiểm chứng editor và FFI

Hai nền tảng đã có bằng chứng editor native và FFI. Phiên bản macOS hiện dùng TextKit 1 với một vùng nhập. M0.6 cần tổng hợp lại các ca hồi quy và quyết định adapter cùng số đo trên ứng viên hiện hành. [Biên bản M0](./m0-editor-prototype-results.md) · [Kết quả TextKit 1](./tasks/macos-single-canvas-acceptance.md)

- Dựng editor thử nghiệm trên macOS và Windows với cùng tài liệu rich text và hợp đồng thao tác qua Rust. Thử gõ tiếng Việt bằng IME, sửa cạnh emoji, giữ vùng chọn, undo/redo và áp patch.
- Ghi lại hệ điều hành, tài liệu mẫu, ca đạt, ca lỗi và độ trễ gõ, áp patch, commit. Chốt adapter Windows và cách gom batch commit dựa trên kết quả (`TD-001`). [Kiến trúc FFI](./specs/01-architecture-and-ffi.md) · [Nghiệm thu editor](./specs/03-features-and-editor.md#0-hành-vi-tham-chiếu-và-nghiệm-thu)

## M1 · MVP macOS offline

[Kế hoạch triển khai và danh sách task M1](./plans/20261128101843-m1-macos-offline.md)

**Đủ chức năng MVP, đang nghiệm thu M1.8.** Bản Release Apple Silicon đã qua các ca Swift/UniFFI, mở lại ảnh đúng byte và chuyển kho SQLCipher. Cần chạy ma trận native khi ngắt mạng, nhất là hai lượt dừng cưỡng bức ngay sau khi báo **Đã lưu** cho văn bản và ảnh. Kết quả lưu bền và bộ bàn giao là điều kiện để bắt đầu nghiệm thu M2. [Bằng chứng macOS](./tasks/macos-desktop-offline.md) · [M1.8](./tasks/m1-8-macos-offline-acceptance.md)

- Hoàn thiện luồng từ Rust core đến SwiftUI/AppKit. Lưu thư mục, ghi chú và tài liệu rich text CRDT trong SQLite, lưu ảnh trong blob store và dùng FTS5 để tìm kiếm cục bộ. Trạng thái **Đã lưu** xuất hiện sau khi core xác nhận commit.
- Giao diện ba cột hỗ trợ tạo, sửa, di chuyển, xóa và khôi phục ghi chú. Editor có định dạng cơ bản, checklist, dán ảnh tại con trỏ và liên kết ghi chú bằng `>>`. Người dùng có thể tìm trong ghi chú hoặc tìm toàn bộ bằng tiếng Việt không dấu.
- Nghiệm thu trên macOS với mạng tắt. Kiểm tra mở lại sau khi dừng tiến trình ngay sau xác nhận lưu, lỗi ghi và thử lại, migration SQLite, phím tắt, checklist và nhãn liên kết khi đổi tên ghi chú đích. [Lưu trữ](./specs/02-data-model-and-storage.md) · [Tính năng editor](./specs/03-features-and-editor.md)

## M2 · Windows và bộ kiểm thử desktop chung

[Kế hoạch triển khai và danh sách task M2](./plans/20261128095337-m2-desktop-offline.md)

**Windows đã có luồng offline, nghiệm thu chung còn mở.** Lượt kiểm tra Windows x64 ngày 01/12 đạt 10/12 ca, gồm migration và mở lại sau dừng tiến trình ngay sau ACK văn bản. Hai ca `image` và `retry` dừng khi WinRT mở ảnh mẫu với lỗi `Access is denied`. Sau M1.8, chạy lại hai ca này và kiểm chứng lỗi ghi thật trong SQLCipher. [Baseline Windows](./m2-windows-acceptance.md) · [TD-010](./technical-debt.md#active-technical-debt)

- Dùng bản WinUI 3 với editor mặc định và cùng phiên bản Rust core, định dạng tài liệu, logic tìm kiếm và lưu trữ. Áp dụng quy ước bàn phím và điều hướng của Windows.
- Chạy cùng bộ dữ liệu và ca nghiệm thu trên macOS và Windows. Kiểm tra hợp đồng Swift/C# qua FFI, mở lại sau khi dừng tiến trình, phần soạn thảo rich text và tương thích tài liệu mẫu theo cả hai chiều.
- Ghi số đo cold start tới khi có thể gõ, độ trễ gõ và thời gian từ thao tác đến xác nhận lưu. Lưu kèm cấu hình thiết bị, phiên bản hệ điều hành và bộ dữ liệu để so sánh giữa các bản. [Đặc tả client và kiểm thử](./specs/05-platform-clients-and-roadmap.md)

## M3 · Beta đồng bộ E2EE

**Đã có triển khai và kết quả kiểm thử từng phần.** Rust đã qua ca hai thiết bị sửa offline, đồng bộ ảnh và phục hồi với transport thử. Có bằng chứng Windows đồng bộ qua HTTP với phiên Rust thứ hai. Cần nghiệm thu bằng hai app native macOS–Windows qua backend thật, đo độ trễ, kiểm tra vòng đời tài khoản và xác minh dữ liệu lưu trên máy chủ. [Tiêu chí nghiệm thu M3](./tasks/m3-windows-6-two-device-e2ee-acceptance.md)

- Triển khai bản self-host một node bằng Spring Boot, PostgreSQL và MinIO hoặc kho tương thích S3. Mã hóa delta và ảnh tại client. Khi bật đồng bộ lần đầu, đưa các ghi chú đủ điều kiện đã tạo offline vào outbox.
- Kiểm chứng retry sau mất phản hồi, push đồng thời, pull phân trang và tiến trình bị dừng giữa chừng. Đo độ trễ giữa hai thiết bị khi app đang mở hoặc vừa mở lại, rồi dùng số liệu để điều chỉnh polling (`TD-004`). Kiểm tra nút **Đồng bộ ngay** và các lần kích hoạt đồng bộ trùng nhau.
- Kiểm tra riêng hai kết quả sau khi hai máy sửa offline. Cả hai phải thấy cùng nội dung, định dạng, checklist và ảnh. Các chỉnh sửa độc lập ở những vùng khác nhau phải được giữ.
- Nghiệm thu thêm thiết bị, đổi mật khẩu, phục hồi tài khoản (`TD-005`) và thu hồi quyền truy cập API của thiết bị. Chạy bộ kiểm thử mật mã trong CI và kiểm tra dữ liệu máy chủ, log và backup theo ranh giới tin cậy. [Giao thức đồng bộ](./specs/04-sync-and-security.md) · [Backend](./specs/06-backend-spring-boot.md) · [Kiểm thử E2EE](./specs/07-e2ee-cryptography.md#10-kiểm-thử--tiêu-chuẩn-nghiệm-thu-bảo-mật-security-verification)

## M4 · Desktop 1.0

[Kế hoạch M4 Windows](./plans/20261128183931-m4-desktop-1.0-windows.md) · [Kế hoạch triển khai macOS](./plans/20261130084855-macos-desktop.md)

**Đã có một số tính năng Desktop 1.0 và bản cài thử macOS.** Windows qua 6/6 ca M4 Debug. Canvas native mới chỉ bật theo cờ Debug. macOS đã thử DMG arm64 ký ad hoc. Còn nghiệm thu bản cài, nâng cấp, trợ năng và xác minh client đồng bộ tiếp sau khi khôi phục cả PostgreSQL lẫn object storage trên môi trường sạch. [Nghiệm thu Windows](./tasks/m4-windows-8-desktop-acceptance.md) · [Đóng gói macOS](./tasks/macos-desktop-release.md) · [Diễn tập khôi phục](./tasks/m4-windows-7-backend-backup-restore-and-compaction-decision.md)

- Hoàn thiện Locked Notes cục bộ với Keychain/Touch ID và Windows Hello theo khả năng thiết bị. Kiểm tra ghi chú được tạo trước khi khóa, dữ liệu dẫn xuất trong FTS, thumbnail, tag và trạng thái sau khi khóa lại hoặc khởi động lại. Đồng bộ Locked Notes là một mốc riêng sau khi kiểm chứng đổi khóa, lịch sử dữ liệu và thiết bị offline (`TD-003`).
- Hoàn thiện bảng, tag, Smart Folders, Quick Note và import/export. Dùng bộ dữ liệu mẫu để xác định và kiểm thử trường được giữ khi import/export, gồm nội dung, định dạng và ảnh theo phạm vi từng định dạng. [M4-W.10](./plans/20261201010453-windows-single-canvas-and-note-list.md) cập nhật danh sách một cột và canvas Windows theo đặc tả mới.
- Tạo bản cài macOS và Windows. Với macOS, kiểm chứng XCFramework trên Apple Silicon (`TD-006`). Thử cài mới và nâng cấp từ bản trước, kiểm tra phím tắt, focus bàn phím và trình đọc màn hình ở các luồng chính.
- Diễn tập sao lưu và khôi phục PostgreSQL cùng object storage, rồi kiểm tra client đồng bộ tiếp sau khi phục hồi. Dựa vào số liệu beta để quyết định ưu tiên snapshot/compaction (`TD-002`), kể cả thử thiết bị offline lâu và retry qua ranh giới snapshot khi có thay đổi. [Spec editor](./specs/03-features-and-editor.md) · [Vận hành backend](./specs/06-backend-spring-boot.md#5-vận-hành-bảo-mật--mở-rộng)

## M5 · Sau Desktop 1.0

Linux, iOS/iPadOS và Android đang ở giai đoạn định hướng.

- Xếp thứ tự Linux, iOS/iPadOS và Android theo nhu cầu sử dụng. Mỗi client cần mở, sửa và đồng bộ tài liệu chung qua Rust core, xử lý offline đúng và tích hợp kho khóa của hệ điều hành.
- Xem xét phân phối qua store, kiểm thử tải lớn và HA dựa trên nhu cầu phát hành và số liệu self-host. Theo dõi các hạng mục, trạng thái và bằng chứng xử lý trong [sổ nợ kỹ thuật](./technical-debt.md). [Định hướng nền tảng](./specs/05-platform-clients-and-roadmap.md#3-kế-hoạch-mở-rộng-tương-lai)
