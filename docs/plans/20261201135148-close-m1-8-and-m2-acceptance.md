# Đóng M1.8 và nghiệm thu M2 hai chiều

## Mục tiêu và phạm vi

Đóng M1.8 trên macOS trước. Sau khi có biên bản đạt và fixture bàn giao, chạy nghiệm thu offline cùng phiên bản dữ liệu trên hai client, kiểm chứng vòng đọc–sửa–lưu theo cả hai hướng và đóng M2. Dùng editor mặc định của bản ứng viên trên mỗi OS. Đồng bộ E2EE, canvas Windows đang thử nghiệm và bản cài phát hành thuộc các mốc sau.

## Đầu vào

- Điểm xuất phát `b7d3cf8`. macOS Release đã kiểm chứng Swift/UniFFI, mở lại ảnh và migration SQLCipher, có số đo TextKit 1. M1.8 còn thiếu một lượt native đầy đủ khi tắt mạng, gồm dừng tiến trình ngay sau ACK văn bản và ảnh. [Kết quả macOS](../tasks/macos-desktop-offline.md) · [Nghiệm thu TextKit 1](../tasks/macos-single-canvas-acceptance.md)
- WinUI x64 Debug self-contained đạt 10/12 ca M2 trong lượt 01/12/2026 với công cụ fixture cùng nguồn. `image` và `retry` đều dừng tại WinRT `StorageFile.GetFileFromPathAsync` với `Access is denied`. Nhánh retry văn bản đi qua marker trước bước ảnh. Kiểm thử marker và lỗi ghi thực trong SQLCipher cần bằng chứng riêng. [Baseline Windows](../m2-windows-acceptance.md) · [TD-010](../technical-debt.md#active-technical-debt)
- Máy Apple Silicon có Xcode, Rust và Vietnamese Telex, cùng desktop Windows x64 tương tác hoặc Sandbox có thể chạy offline. Chuẩn bị build và cache trước khi ngắt mạng. Ghi commit, cấu hình, bản OS, SHA-256 binary và phiên bản công cụ fixture của từng lượt. Dùng kho thử mới cho từng ca. [Hướng dẫn build](../../readme.md) · [Fixture desktop v1](../../fixtures/m2/README.md)
- Hai client đặt khóa SQLCipher cục bộ trong Keychain hoặc DPAPI. Quy trình chép cây thư mục trong hướng dẫn fixture cần bổ sung bước chuyển bản sao mã hóa. `prepare-v1` cung cấp đầu vào plaintext schema 1 để kiểm tra migration. Đọc và ghi phiên bản schema thực tế từ fixture và bản ứng viên khi chạy. [Keychain macOS](../../clients/macos/Notes/LibraryCore.swift) · [Kho khóa Windows](../../clients/windows/Notes/LocalDbKeyStore.cs) · [Công cụ fixture](../../core/notes-app/examples/desktop_fixture.rs)

## Đầu ra và tiêu chí nghiệm thu

Lưu biên bản M1.8 tại `docs/m1-macos-acceptance.md` và biên bản hai nền tảng tại `docs/m2-desktop-acceptance.md`. Mỗi ca ghi lệnh hoặc thao tác, kết quả mong đợi, kết quả quan sát, bản build và đường dẫn bằng chứng. Giữ log và snapshot thô trong thư mục kết quả của lượt chạy.

- [ ] **Biên bản M1.8.** Trên macOS, chạy toàn bộ ma trận M1 và hồi quy M0 áp dụng cho TextKit 1. Đối chiếu các ca M0.6 và biên bản quyết định adapter. Ghi kết quả Telex native, phím tắt và focus, UTF-16, undo/redo, checklist, dán ảnh tại con trỏ, hai kiểu nhãn liên kết, tìm kiếm và thao tác thư mục. `--verify-desktop` bổ sung bằng chứng Swift/Rust và snapshot.
- [ ] **Lưu bền và bàn giao M1.8.** Chạy hai lượt riêng để dừng chính tiến trình macOS ngay sau ACK văn bản hoặc ảnh, rồi mở app trên cùng kho thử. Đối chiếu revision, nội dung, checklist, FTS, vị trí và SHA-256 ảnh. Kiểm chứng flush, retry do lỗi ghi qua FFI và migration schema 1 kèm blob. Đo từ thao tác hoàn tất đến ACK, lưu mẫu và p50/p95 trên fixture ngắn và tài liệu dài. Bàn giao API, lỗi, quy tắc ACK/flush/retry, schema, fixture và kỳ vọng. Chỉ bắt đầu nghiệm thu M2 sau khi M1.8 có bằng chứng đạt.
- [ ] **Tương thích hai chiều M2.** Từ cùng một bản gốc fixture, tạo hai bản sao độc lập. Chạy macOS → Windows → macOS và Windows → macOS → Windows. Ở mỗi vòng, A sửa ô bảng và lưu, B mở và xác minh rồi sửa ô khác và lưu, A đọc lại cả hai sửa đổi. Chuyển bản sao DB nhất quán sau khi đóng mọi phiên, cùng `blobs/` và manifest đối chiếu. Dùng quy trình chuyển riêng cho dữ liệu thử, mã hóa lại DB cho kho khóa đích và xác minh app native mở qua đường mặc định. Chạy kiểm thử hợp đồng Swift/C# gọi Rust thật. Đối chiếu revision, ID, bố cục block, định dạng, checklist, ảnh và hai kiểu nhãn liên kết ở từng lần mở.
- [ ] **Lưu bền hai OS và biên bản M2.** Chạy lại bộ Windows bằng app và `desktop_fixture` cùng commit trên desktop offline. Xác nhận đường dán ảnh native, ca dừng tiến trình sau ACK ảnh và ca lỗi ghi/rollback/retry qua SQLCipher. Chạy cùng ma trận trên macOS hoặc tái sử dụng bằng chứng M1.8 khi đúng build, fixture và tiêu chí. Đo cold start đến lần gõ đầu, input/commit IME đến khi áp xong cập nhật UI và thao tác đến ACK. Lưu mẫu thô, p50/p95, phiên bản build, OS, cấu hình máy và khác biệt workload với baseline. Đóng M2 khi toàn bộ ca bắt buộc có bằng chứng đạt và sổ nợ kỹ thuật đã cập nhật.

Dùng lệnh build và `--verify-desktop` từ [readme](../../readme.md) để đối chiếu Swift/Rust. Với Windows, build lại `desktop_fixture`, dùng `verify-windows-m2.ps1 -RequireOffline` và thư mục `-Results` mới theo [hướng dẫn fixture](../../fixtures/m2/README.md). Chốt bằng chứng dừng cưỡng bức bằng tiến trình kiểm thử quan sát ACK của app, dừng đúng PID rồi mở lại cùng kho thử.

## Các task triển khai

| Task | Đầu ra | Phụ thuộc |
| --- | --- | --- |
| [M1.8 · Nghiệm thu macOS offline](../tasks/m1-8-macos-offline-acceptance.md) | Biên bản M1, bằng chứng crash/reopen và bộ bàn giao | M0.6, M1.1–M1.7, môi trường Apple Silicon |
| [M2.5 · Fixture và tương thích hai chiều](../tasks/m2-5-desktop-fixtures-and-compatibility.md) | Quy trình chuyển fixture mã hóa và hai vòng kiểm chứng native | M1.8 đạt, M2.1–M2.4, hai desktop offline |
| [M2.6 · Lưu bền và phục hồi](../tasks/m2-6-desktop-durability-and-recovery.md) | Bằng chứng lưu ảnh và văn bản, lỗi ghi, retry và migration trên hai OS | M1.8 đạt, phiên bản fixture từ M2.5 |
| [M2.7 · Hiệu năng và biên bản M2](../tasks/m2-7-desktop-performance-and-acceptance.md) | Ma trận đạt và số đo hai OS, quyết định đóng M2 | M1.8, M2.5 và M2.6 đạt |

Sau khi M1.8 đạt và đã thống nhất phiên bản fixture, có thể chạy ca phục hồi M2.6 trong lúc hoàn thiện hai vòng tương thích M2.5.

## Trạng thái và tiến độ

Cập nhật 01/12/2026 · **Đang thực hiện** · 0/4 task đạt toàn bộ tiêu chí. Bảng ghi nhận bằng chứng từ các lượt đã chạy trước khi lập kế hoạch.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| M1.8 | Đang thực hiện | Release macOS đã mở lại dữ liệu và qua migration. Còn biên bản offline đầy đủ, dừng ngay sau ACK và bàn giao. | Chốt build macOS, đối chiếu M0.6 và chạy ca ACK văn bản, ảnh trên kho thử. |
| M2.5 | Bị chặn | Fixture v1 và C ABI có bằng chứng. Còn vòng Swift/C# đầy đủ và chuyển DB đã mã hóa giữa hai kho khóa. | Nhận bàn giao M1.8 rồi kiểm chứng cách chuyển DB/blob và chạy cả hai vòng. |
| M2.6 | Bị chặn | Dừng sau ACK văn bản và mở lại trên Windows đạt. WinRT chưa mở được ảnh mẫu trong lượt mới, và marker chỉ kiểm thử lớp UI. | Sau M1.8, chạy lại đường ảnh trên desktop offline và tái tạo lỗi transaction SQLCipher qua FFI. |
| M2.7 | Bị chặn | Đã có baseline WinUI và số đo đường sửa đoạn thường trên macOS. | Khi hai task M2.5 và M2.6 đạt, đối chiếu số đo cùng định nghĩa và chốt biên bản M2. |
