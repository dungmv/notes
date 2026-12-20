# 004 · Kế hoạch lưu ngoại tuyến và khôi phục dữ liệu

[Đặc tả](spec.md) · [Danh mục](../README.md)

Lưu khi mất mạng, mở lại sau khi thoát, xử lý lỗi ghi và chuyển dữ liệu giữa các phiên bản. Khi khởi động lại sau khi nhận xác nhận lưu, đối chiếu văn bản và ảnh với trạng thái đã lưu cuối cùng.

## Task theo tính năng

Đối chiếu từng mã với [tiêu chí nghiệm thu](spec.md#tiêu-chí-nghiệm-thu). Phạm vi, phụ thuộc, cách kiểm tra và kết quả nằm trong từng task.
- AC-01 · [M1.1 · Dữ liệu cục bộ và migration SQLite](task-001-local-storage-and-migrations.md)
- AC-02 · [M1.2 · CRDT và lưu editor bền vững](task-002-persistent-crdt-editor.md)
- AC-03 · [M1.8 · Nghiệm thu MVP macOS và bàn giao M2](task-003-macos-offline-acceptance.md)
- AC-04 · [M1 Windows · MVP offline](task-004-m1-windows-offline.md)
- AC-05 · [M2.1 · Build Windows và FFI offline](task-005-windows-build-and-offline-ffi.md)
- AC-06 · [M2.5 · Fixture chung và tương thích hai chiều](task-006-desktop-fixtures-and-compatibility.md)
- AC-07 · [M2.6 · Lưu bền vững và phục hồi desktop](task-007-desktop-durability-and-recovery.md)
- AC-08 · [M2.7 · Đo hiệu năng và nghiệm thu desktop](task-008-desktop-performance-and-acceptance.md)
- AC-09 · [MAC.1 — Client offline và editor](task-009-macos-desktop-offline.md)

## Lịch sử triển khai

Các mốc trước đây có thể bao gồm nhiều tính năng. Trạng thái và kết quả dưới đây được ghi nhận tại thời điểm thực hiện.

## M1 · MVP macOS offline

### Mục tiêu

Phát hành bản macOS dùng được hằng ngày khi tắt mạng. Người dùng có thể tạo, sửa, di chuyển, xóa và khôi phục ghi chú từ giao diện ba cột, soạn rich text cơ bản, đánh dấu checklist, dán ảnh, liên kết ghi chú và tìm tiếng Việt có dấu hoặc không dấu. App chỉ báo **Đã lưu** sau khi Rust core xác nhận commit.

M1 cung cấp Rust core, API offline, phiên bản dữ liệu và bộ ca tham chiếu cho [M2](#m2--windows-offline-và-nghiệm-thu-desktop-chung). Roadmap xếp đồng bộ E2EE ở M3 và khóa ghi chú, bảng đầy đủ, tag, Smart Folders, Gallery, Quick Note và import/export ở M4. Bảng mẫu M0 được giữ trong ca hồi quy của adapter và định dạng tài liệu.

[Roadmap M1](../../roadmap.md#m1--mvp-macos-offline) · [Lưu trữ](../../architecture/storage.md#02-mô-hình-dữ-liệu--lưu-trữ) · [Ca nghiệm thu editor](../002-note-editing/spec.md#hành-vi-tham-chiếu-và-nghiệm-thu)

Tiêu chí và bằng chứng cần bổ sung trên ứng viên TextKit 1 hiện hành được theo dõi trong [kế hoạch đóng M1.8 và M2](#đóng-m18-và-nghiệm-thu-m2-hai-chiều).

### Điểm xuất phát và phụ thuộc

- Tái sử dụng editor và fixture M0, Swift bindings UniFFI, gói NotesCore và dự án Xcode hiện có với deployment target macOS 14. Dùng `NSTextView` với TextKit 2 theo hướng M0. Chốt adapter sau khi chạy native trên macOS có Xcode và bộ gõ tiếng Việt.
- Có thể bắt đầu storage, tìm kiếm, fixture và chuẩn bị build từ hợp đồng M0 hiện có. Kết quả M0.3 và M0.6 là đầu vào để chốt adapter, hành vi editor và chính sách commit trước khi nghiệm thu M1.
- Rust giữ dữ liệu chuẩn và áp thao tác editor theo thứ tự. UI cập nhật ngay, phân biệt phần chờ lưu với phần đã ACK, yêu cầu flush khi chuyển ghi chú hoặc thoát bình thường, và giữ phần chưa ACK trong phiên để thử lại. Bắt đầu với commit theo thao tác đã hoàn tất như kết quả M0, giữ hỗ trợ batch nguyên tử và đo lại bằng đường lưu thật trên macOS.

[Kết quả M0](../002-note-editing/m0-editor-prototype-results.md) · [Nghiệm thu M0.6](../002-note-editing/task-006-editor-prototype-acceptance.md) · [Hướng dẫn build macOS](../../../readme.md#macos)

### Trình tự triển khai

| Task | Kết quả | Phụ thuộc chính |
| --- | --- | --- |
| [M1.1 · Dữ liệu cục bộ và migration](task-001-local-storage-and-migrations.md) | SQLite, thư mục và vòng đời ghi chú | Đặc tả dữ liệu |
| [M1.2 · CRDT và lưu editor bền vững](task-002-persistent-crdt-editor.md) | Trạng thái CRDT, patch, undo/redo và ACK sau commit | M0.2, M1.1 |
| [M1.3 · Tìm kiếm tiếng Việt](../001-note-library-and-search/task-001-vietnamese-search.md) | FTS5 và kết quả nhất quán với lần lưu | M1.1, bản chiếu văn bản M1.2 |
| [M1.4 · UniFFI và giao diện macOS ba cột](../001-note-library-and-search/task-002-macos-ffi-and-navigation.md) | Build native, phiên offline, thư mục/danh sách và tìm kiếm | M1.1–M1.3 cho luồng tích hợp |
| [M1.5 · Editor TextKit 2 và checklist](../002-note-editing/task-034-macos-rich-text-and-checklists.md) | Soạn thảo native, IME, checklist và trạng thái lưu | M0.3, M1.2, M1.4 |
| [M1.6 · Ảnh và blob store](../003-attachments-links-and-import-export/task-001-image-attachments.md) | Dán ảnh tại caret và mở lại ảnh đã lưu | M1.1, M1.2, M1.4–M1.5 |
| [M1.7 · Liên kết ghi chú](../003-attachments-links-and-import-export/task-002-note-links.md) | Gợi ý, chèn và mở liên kết theo ID | M1.2–M1.5 |
| [M1.8 · Nghiệm thu và bàn giao M2](task-003-macos-offline-acceptance.md) | Bằng chứng offline, phục hồi và bộ tham chiếu cho desktop | M0.6, M1.1–M1.7 |

Có thể chuẩn bị build và lớp Swift gọi core trong khi triển khai lưu trữ. Sau khi chốt mô hình thao tác editor, phần ảnh và liên kết có thể triển khai song song.

### Điều kiện đóng mốc

- Các luồng M1 đạt trên bản build macOS chạy native với mạng tắt. Bộ ca kiểm tra phím tắt và focus, Telex, emoji, undo/redo, checklist, ảnh tại caret, tìm kiếm và cập nhật nhãn khi đổi tên ghi chú đích.
- Sau mỗi ca dừng cưỡng bức ngay sau ACK, mở lại vẫn đọc được ghi chú và ảnh đã lưu. Ca rollback, thử lại, flush và migration chạy trên đường lưu thật, có fixture và bằng chứng tái hiện.
- Bàn giao hợp đồng offline và lỗi FFI, quy tắc ACK/flush/retry, schema và phiên bản tài liệu, fixture SQLite kèm blob, thao tác kỳ vọng và cách chạy lại cho M2. Ghi môi trường, bản build, số đo và giới hạn đã quan sát.
- Cập nhật [sổ nợ kỹ thuật](../../technical-debt.md) theo bằng chứng M1. TD-010 tiếp tục theo dõi phần kiểm chứng trên Windows ở M2 nếu còn mở.

## M1 · MVP offline trên Windows

Đưa các luồng offline của [M1 macOS](#m1--mvp-macos-offline) lên WinUI 3. Dùng chung Rust core, SQLite và fixture M0. Phần WinUI triển khai theo các task Windows M2 liên quan.

1. Triển khai lưu trữ, editor bền vững, tìm kiếm, ảnh và liên kết trong Rust core theo M1.1–M1.3 và phần dùng chung của M1.6–M1.7.
2. Tích hợp C ABI và adapter RichEditBox vào ứng dụng Windows. Giữ đường chạy fixture M0 để kiểm tra hồi quy.
3. Chạy kiểm thử trên DB thật, build WinUI và xác minh các luồng Windows. Ghi lại bằng chứng và cập nhật sổ nợ kỹ thuật.

[Task triển khai Windows](task-004-m1-windows-offline.md) · [Kế hoạch M2](#m2--windows-offline-và-nghiệm-thu-desktop-chung)

## M2 · Windows offline và nghiệm thu desktop chung

### Mục tiêu

WinUI 3 cung cấp các luồng offline đã nghiệm thu ở M1 trên macOS. Cả hai client dùng chung Rust core, định dạng tài liệu, SQLite, blob store và logic tìm kiếm FTS5. Cách điều hướng, focus, phím tắt và tích hợp clipboard theo quy ước từng hệ điều hành.

Phạm vi gồm thư mục, danh sách ghi chú, tạo, sửa, di chuyển, xóa và khôi phục ghi chú, rich text cơ bản, checklist, dán ảnh, liên kết ghi chú và tìm kiếm tiếng Việt. Roadmap xếp đồng bộ E2EE ở M3, khóa ghi chú, chức năng bảng đầy đủ, import/export và nghiệm thu bản cài phát hành ở M4. M2 kiểm tra cả bảng mẫu M0 để xác nhận adapter giữ được nội dung và định dạng khi mở và chỉnh sửa.

[Roadmap M2](../../roadmap.md#m2--windows-và-bộ-kiểm-thử-desktop-chung) · [Đặc tả client và kiểm thử](../007-installation-and-updates/spec.md#yêu-cầu-ứng-dụng-và-nghiệm-thu-bản-phát-hành) · [Ca nghiệm thu editor](../002-note-editing/spec.md#hành-vi-tham-chiếu-và-nghiệm-thu)

### Điểm xuất phát và phụ thuộc

- Windows dùng dự án WinUI 3 hiện có và quyết định M0.4 về `RichEditBox` với C ABI. M0.6 còn chờ chạy native macOS. Có thể chuẩn bị build Windows và bộ ca chung từ kết quả hiện có.
- Tích hợp Windows dựa trên API offline và schema M1, gồm vòng đời phiên, thao tác ghi chú/thư mục, editor, attachment, tìm kiếm, migration và ACK sau commit. Chốt tập thao tác và phiên bản dữ liệu tham chiếu từ M1 trước khi chạy nghiệm thu desktop.
- Đóng M2 sau khi M0.6 và M1 đạt nghiệm thu, có Windows và macOS với bộ gõ tiếng Việt để chạy native. Ghi rõ bản OS, kiến trúc và bản build cho mỗi lượt.

[Kết quả M0](../002-note-editing/m0-editor-prototype-results.md) · [Nghiệm thu M0.6](../002-note-editing/task-006-editor-prototype-acceptance.md) · [Kế hoạch M1](#m1--mvp-macos-offline) · [Bàn giao M1 cho M2](task-003-macos-offline-acceptance.md)

### Trình tự triển khai

| Task | Kết quả | Phụ thuộc chính |
| --- | --- | --- |
| [M2.1 · Build Windows và FFI offline](task-005-windows-build-and-offline-ffi.md) | Build lặp lại được, C# gọi hợp đồng offline và quản lý vòng đời FFI | WinUI hiện có, M0.4, API offline M1 cho phần tích hợp |
| [M2.2 · Điều hướng, tổ chức và tìm kiếm](../001-note-library-and-search/task-003-windows-navigation-and-search.md) | WinUI ba cột, vòng đời ghi chú và tìm kiếm tiếng Việt | M2.1 |
| [M2.3 · Editor WinUI](../002-note-editing/task-025-windows-editor.md) | Rich text, IME, undo/redo, checklist và bảng mẫu | M2.1, M2.2 cho luồng chuyển ghi chú |
| [M2.4 · Ảnh và liên kết ghi chú](../003-attachments-links-and-import-export/task-003-windows-attachments-and-links.md) | Dán ảnh tại caret, gợi ý và mở liên kết trong app | M2.2, M2.3, API ảnh và liên kết M1 |
| [M2.5 · Fixture và kiểm thử tương thích](task-006-desktop-fixtures-and-compatibility.md) | Cùng fixture, kiểm thử Swift/C# và vòng đọc–sửa hai chiều | M0 fixture để bắt đầu, M0.6, M1 và M2.1–M2.4 để chạy đủ |
| [M2.6 · Lưu bền vững và phục hồi](task-007-desktop-durability-and-recovery.md) | Kiểm tra ACK, dừng tiến trình, lỗi ghi, retry và migration trên hai OS | M1, M2.1–M2.4, fixture từ M2.5 |
| [M2.7 · Hiệu năng và nghiệm thu](task-008-desktop-performance-and-acceptance.md) | Baseline hiệu năng và biên bản đóng mốc | M0.6, M1, M2.5 và M2.6 |

M2.5 có thể chuẩn bị fixture và ma trận ca thử song song với tích hợp Windows. M2.5 và M2.6 dùng cùng phiên bản bộ dữ liệu khi chạy trên hai client.

### Điều kiện đóng mốc

- macOS và Windows đạt cùng ma trận ca M0 và M1 áp dụng cho Phase 2 khi tắt mạng. Ma trận ghi kết quả quan sát được, bản build, môi trường và cách chạy lại. Mỗi ca bắt buộc đều có bằng chứng native trên cả hai OS.
- Swift và C# vượt bộ kiểm thử FFI. Cả hai chiều macOS → Windows và Windows → macOS mở và sửa cùng dữ liệu mẫu bằng đường lưu thực. Đối chiếu nội dung, định dạng, checklist, ảnh và liên kết sau khi mở lại.
- Ghi chú và ảnh đã ACK còn nguyên sau khi dừng tiến trình. Luồng báo lỗi, thử lại và migration đạt trên cả hai nền tảng.
- Có số đo cold start đến khi gõ được, độ trễ gõ và thời gian từ thao tác đến ACK lưu. Lưu cách đo, số mẫu, p50/p95, cấu hình máy, phiên bản OS, bản build và phiên bản fixture. Dùng số đo M0 làm tham chiếu ở các phép đo cùng định nghĩa.
- Cập nhật các mục liên quan trong [sổ nợ kỹ thuật](../../technical-debt.md) theo bằng chứng M2. Ghi nhận giới hạn còn lại và liên kết biên bản nghiệm thu.

### Theo dõi nghiệm thu

Sau khi M1.8 đạt, dùng [kế hoạch đóng M1.8 và M2](#đóng-m18-và-nghiệm-thu-m2-hai-chiều) cho lượt nghiệm thu chung. Kế hoạch ghi các ca cần chạy lại trên Windows, điều kiện chuyển DB SQLCipher giữa hai client và tiêu chí kết luận M2.

[Biên bản M2 Windows](m2-windows-acceptance.md) đối chiếu kết quả M1 với phần triển khai và bằng chứng M2. [Fixture desktop v1](../../../fixtures/m2/README.md) quy định bộ dữ liệu, ma trận và cách chuyển DB cùng blob giữa hai client. M0.6, M1.8 và lượt chạy hai chiều vẫn là điều kiện để đóng mốc.

## Đóng M1.8 và nghiệm thu M2 hai chiều

### Mục tiêu và phạm vi

Đóng M1.8 trên macOS trước. Sau khi có biên bản đạt và fixture bàn giao, chạy nghiệm thu offline cùng phiên bản dữ liệu trên hai client, kiểm chứng vòng đọc–sửa–lưu theo cả hai hướng và đóng M2. Dùng editor mặc định của bản ứng viên trên mỗi OS. Đồng bộ E2EE, canvas Windows đang thử nghiệm và bản cài phát hành thuộc các mốc sau.

### Đầu vào

- Điểm xuất phát `b7d3cf8`. macOS Release đã kiểm chứng Swift/UniFFI, mở lại ảnh và migration SQLCipher, có số đo TextKit 1. M1.8 còn thiếu một lượt native đầy đủ khi tắt mạng, gồm dừng tiến trình ngay sau ACK văn bản và ảnh. [Kết quả macOS](task-009-macos-desktop-offline.md) · [Nghiệm thu TextKit 1](../002-note-editing/task-015-macos-single-canvas-acceptance.md)
- WinUI x64 Debug self-contained đạt 10/12 ca M2 trong lượt 01/12/2026 với công cụ fixture cùng nguồn. `image` và `retry` đều dừng tại WinRT `StorageFile.GetFileFromPathAsync` với `Access is denied`. Nhánh retry văn bản đi qua marker trước bước ảnh. Kiểm thử marker và lỗi ghi thực trong SQLCipher cần bằng chứng riêng. [Baseline Windows](m2-windows-acceptance.md) · [TD-010](../../technical-debt.md#active-technical-debt)
- Máy Apple Silicon có Xcode, Rust và Vietnamese Telex, cùng desktop Windows x64 tương tác hoặc Sandbox có thể chạy offline. Chuẩn bị build và cache trước khi ngắt mạng. Ghi commit, cấu hình, bản OS, SHA-256 binary và phiên bản công cụ fixture của từng lượt. Dùng kho thử mới cho từng ca. [Hướng dẫn build](../../../readme.md) · [Fixture desktop v1](../../../fixtures/m2/README.md)
- Hai client đặt khóa SQLCipher cục bộ trong Keychain hoặc DPAPI. Quy trình chép cây thư mục trong hướng dẫn fixture cần bổ sung bước chuyển bản sao mã hóa. `prepare-v1` cung cấp đầu vào plaintext schema 1 để kiểm tra migration. Đọc và ghi phiên bản schema thực tế từ fixture và bản ứng viên khi chạy. [Keychain macOS](../../../clients/macos/Notes/LibraryCore.swift) · [Kho khóa Windows](../../../clients/windows/Notes/LocalDbKeyStore.cs) · [Công cụ fixture](../../../core/notes-app/examples/desktop_fixture.rs)

### Đầu ra và tiêu chí nghiệm thu

Lưu biên bản M1.8 tại `docs/m1-macos-acceptance.md` và biên bản hai nền tảng tại `docs/m2-desktop-acceptance.md`. Mỗi ca ghi lệnh hoặc thao tác, kết quả mong đợi, kết quả quan sát, bản build và đường dẫn bằng chứng. Giữ log và snapshot thô trong thư mục kết quả của lượt chạy.

- [ ] **Biên bản M1.8.** Trên macOS, chạy toàn bộ ma trận M1 và hồi quy M0 áp dụng cho TextKit 1. Đối chiếu các ca M0.6 và biên bản quyết định adapter. Ghi kết quả Telex native, phím tắt và focus, UTF-16, undo/redo, checklist, dán ảnh tại con trỏ, hai kiểu nhãn liên kết, tìm kiếm và thao tác thư mục. `--verify-desktop` bổ sung bằng chứng Swift/Rust và snapshot.
- [ ] **Lưu bền và bàn giao M1.8.** Chạy hai lượt riêng để dừng chính tiến trình macOS ngay sau ACK văn bản hoặc ảnh, rồi mở app trên cùng kho thử. Đối chiếu revision, nội dung, checklist, FTS, vị trí và SHA-256 ảnh. Kiểm chứng flush, retry do lỗi ghi qua FFI và migration schema 1 kèm blob. Đo từ thao tác hoàn tất đến ACK, lưu mẫu và p50/p95 trên fixture ngắn và tài liệu dài. Bàn giao API, lỗi, quy tắc ACK/flush/retry, schema, fixture và kỳ vọng. Chỉ bắt đầu nghiệm thu M2 sau khi M1.8 có bằng chứng đạt.
- [ ] **Tương thích hai chiều M2.** Từ cùng một bản gốc fixture, tạo hai bản sao độc lập. Chạy macOS → Windows → macOS và Windows → macOS → Windows. Ở mỗi vòng, A sửa ô bảng và lưu, B mở và xác minh rồi sửa ô khác và lưu, A đọc lại cả hai sửa đổi. Chuyển bản sao DB nhất quán sau khi đóng mọi phiên, cùng `blobs/` và manifest đối chiếu. Dùng quy trình chuyển riêng cho dữ liệu thử, mã hóa lại DB cho kho khóa đích và xác minh app native mở qua đường mặc định. Chạy kiểm thử hợp đồng Swift/C# gọi Rust thật. Đối chiếu revision, ID, bố cục block, định dạng, checklist, ảnh và hai kiểu nhãn liên kết ở từng lần mở.
- [ ] **Lưu bền hai OS và biên bản M2.** Chạy lại bộ Windows bằng app và `desktop_fixture` cùng commit trên desktop offline. Xác nhận đường dán ảnh native, ca dừng tiến trình sau ACK ảnh và ca lỗi ghi/rollback/retry qua SQLCipher. Chạy cùng ma trận trên macOS hoặc tái sử dụng bằng chứng M1.8 khi đúng build, fixture và tiêu chí. Đo cold start đến lần gõ đầu, input/commit IME đến khi áp xong cập nhật UI và thao tác đến ACK. Lưu mẫu thô, p50/p95, phiên bản build, OS, cấu hình máy và khác biệt workload với baseline. Đóng M2 khi toàn bộ ca bắt buộc có bằng chứng đạt và sổ nợ kỹ thuật đã cập nhật.

Dùng lệnh build và `--verify-desktop` từ [readme](../../../readme.md) để đối chiếu Swift/Rust. Với Windows, build lại `desktop_fixture`, dùng `verify-windows-m2.ps1 -RequireOffline` và thư mục `-Results` mới theo [hướng dẫn fixture](../../../fixtures/m2/README.md). Chốt bằng chứng dừng cưỡng bức bằng tiến trình kiểm thử quan sát ACK của app, dừng đúng PID rồi mở lại cùng kho thử.

### Các task triển khai

| Task | Đầu ra | Phụ thuộc |
| --- | --- | --- |
| [M1.8 · Nghiệm thu macOS offline](task-003-macos-offline-acceptance.md) | Biên bản M1, bằng chứng crash/reopen và bộ bàn giao | M0.6, M1.1–M1.7, môi trường Apple Silicon |
| [M2.5 · Fixture và tương thích hai chiều](task-006-desktop-fixtures-and-compatibility.md) | Quy trình chuyển fixture mã hóa và hai vòng kiểm chứng native | M1.8 đạt, M2.1–M2.4, hai desktop offline |
| [M2.6 · Lưu bền và phục hồi](task-007-desktop-durability-and-recovery.md) | Bằng chứng lưu ảnh và văn bản, lỗi ghi, retry và migration trên hai OS | M1.8 đạt, phiên bản fixture từ M2.5 |
| [M2.7 · Hiệu năng và biên bản M2](task-008-desktop-performance-and-acceptance.md) | Ma trận đạt và số đo hai OS, quyết định đóng M2 | M1.8, M2.5 và M2.6 đạt |

Sau khi M1.8 đạt và đã thống nhất phiên bản fixture, có thể chạy ca phục hồi M2.6 trong lúc hoàn thiện hai vòng tương thích M2.5.

### Trạng thái và tiến độ

Cập nhật 01/12/2026 · **Đang thực hiện** · 0/4 task đạt toàn bộ tiêu chí. Bảng ghi nhận bằng chứng từ các lượt đã chạy trước khi lập kế hoạch.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| M1.8 | Đang thực hiện | Release macOS đã mở lại dữ liệu và qua migration. Còn biên bản offline đầy đủ, dừng ngay sau ACK và bàn giao. | Chốt build macOS, đối chiếu M0.6 và chạy ca ACK văn bản, ảnh trên kho thử. |
| M2.5 | Bị chặn | Fixture v1 và C ABI có bằng chứng. Còn vòng Swift/C# đầy đủ và chuyển DB đã mã hóa giữa hai kho khóa. | Nhận bàn giao M1.8 rồi kiểm chứng cách chuyển DB/blob và chạy cả hai vòng. |
| M2.6 | Bị chặn | Dừng sau ACK văn bản và mở lại trên Windows đạt. WinRT chưa mở được ảnh mẫu trong lượt mới, và marker chỉ kiểm thử lớp UI. | Sau M1.8, chạy lại đường ảnh trên desktop offline và tái tạo lỗi transaction SQLCipher qua FFI. |
| M2.7 | Bị chặn | Đã có baseline WinUI và số đo đường sửa đoạn thường trên macOS. | Khi hai task M2.5 và M2.6 đạt, đối chiếu số đo cùng định nghĩa và chốt biên bản M2. |
