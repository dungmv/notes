# M4-W.10.2 · Kiểm chứng bộ máy Rich Edit native

[Kế hoạch M4-W.10](plan.md#windows--danh-sách-ghi-chú-và-canvas-theo-đặc-tả-mới)

**Trạng thái** — Hoàn thành

## Phạm vi

Dùng một `RichEditBox` để kiểm chứng khả năng biểu diễn và sửa bảng ngay trong tài liệu Rich Edit. Nếu giới hạn của lớp WinUI cản ca bắt buộc, ghi phiên bản và ca tái hiện rồi kiểm chứng host Rich Edit native phù hợp với WinUI/MSIX. Đối chiếu [spec §2.3 và §3](spec.md#hành-vi-soạn-thảo) và [ca prototype macOS](task-013-macos-textkit1-single-canvas-prototype.md) trên dữ liệu tương đương.

## Phụ thuộc

Môi trường WinUI/Windows App SDK, `notes_ffi.dll` đúng kiến trúc và tài liệu thử gồm đoạn trước/sau bảng 2×2, ô có marks, checklist, ảnh, thẻ liên kết, tiếng Việt và emoji. Dùng hợp đồng và fixture editor chung của [M0](../../../fixtures/m0/README.md) làm điểm xuất phát.

## Tiêu chí nghiệm thu

- [x] Cây UI/focus và API editor thể hiện một vùng nhập/tài liệu. Gõ Telex và sửa cạnh emoji trong ô, di chuyển con trỏ từ văn bản vào ô và từ ô ra đoạn sau; thao tác giữ cùng vùng nhập.
- [x] Kéo chuột và dùng Shift+mũi tên theo cả hai hướng qua ranh giới ô/đoạn. Đọc được hai đầu vùng chọn, ID block, tọa độ ô và offset UTF-16, kể cả tại ngắt đoạn và dấu phân cách của bảng.
- [x] Kiểm chứng ảnh và thẻ liên kết chọn/xóa được theo khối, các phần chữ trong vùng chọn vẫn định dạng được. Diễn tập xóa/gõ đè qua bảng, chuyển thành một batch Rust và undo một lần để xác nhận khôi phục cấu trúc, marks và vùng chọn. Xác nhận sửa ô đi qua `EditorOp`/patch và mở lại đúng ô.
- [x] Ghi mã thử, cấu hình, kết quả từng ca và giới hạn của hai host đã thử.

## Kết quả ngày 01/12/2026

Lượt thử dùng x64 Debug trên Windows `10.0.26300.0`, Windows App SDK `2.7.0` và cờ `--rich-edit-prototype`. Cùng fixture được nạp vào `RichEditBox` của WinUI (RTF báo `Riched20 12.7.0000`) và `RICHEDIT50W` (`msftedit.dll 10.0.26100.8117`) qua `EM_STREAMIN`. Sau khi tích hợp editor native, các cửa sổ thử này đã được gỡ. [Log](../../../target/w10-evidence/rich-edit-prototype.txt) · [Nghiệm thu editor thư viện](task-011-single-canvas-integration.md)

| Ca thử | Yêu cầu | RichEditBox TOM | Win32 EM_EXSETSEL/EM_EXGETSEL |
| --- | --- | --- | --- |
| Đoạn trước → giữa ô đầu | 2–15 | 2–35 | 2–35 |
| Giữa ô đầu → đoạn sau | 15–47 | 11–47 | 11–47 |
| Trong cùng ô | 14–15 | 14–15 | 14–15 |

- UI Automation nhận một `Edit` và bảng 2×2. RTF giữ tiếng Việt, emoji, chữ in đậm, ảnh và hyperlink trong cùng tài liệu. Sửa cạnh emoji tại offset UTF-16 16, lưu qua FFI rồi mở lại đúng ô `(0,0)`.
- Thay vùng chọn bao hết bảng qua một batch Rust đưa revision 2 lên 3. Undo lên revision 4 và patch phục hồi bảng, nội dung ô và mark in đậm. Prototype nạp lại RTF và phục hồi vùng chọn bao hết bảng. Giao dịch app tự suy từ vùng kéo chọn và thao tác ảnh/liên kết như một khối vẫn cần kiểm chứng.
- Cả hai host tự mở rộng vùng chọn về ranh giới hàng khi đầu còn lại ở ngoài bảng. Điều kiện chốt host còn thiếu là giữ đúng hai đầu vùng chọn xuyên ô, sau đó kiểm chứng kéo chuột, Shift+mũi tên và Telex thật. [TD-026](../../technical-debt.md)

## Kiểm chứng tiếp theo ngày 01/12/2026

Trên cùng Windows x64, thử TOM/TOM2 bằng probe C++ và WinUI Debug. Dùng RTF của fixture trước đó, có đoạn trước/sau bảng 2×2, ảnh và liên kết. [Probe Win32](../../../clients/windows/Notes/Testing/NativeRichEditSelectionProbe.cpp) · [Log Win32](../../../target/w10-selection/native-tom.txt) · [Log WinUI](../../../target/w10-selection/app/rich-edit-prototype.txt)

| Cách thử | Kết quả |
| --- | --- |
| `Document.Range`, WinUI `GetRange` | Range độc lập giữ đúng 2–15. `Range.Select` và `Selection.SetRange` mở rộng vùng đang hiển thị thành 2–35. Kéo chuột bằng thông điệp Win32 gốc mở rộng giống nhau theo cả hai chiều. |
| `SetActiveSubrange`, `AddSubrange` với một range cắt ranh giới | `SetActiveSubrange` trả `E_NOTIMPL`. `AddSubrange` trả thành công nhưng để selection ở caret. Tạo nhiều span trên range độc lập rồi gọi `Select` chỉ chiếu span đang hoạt động. |
| Giữ anchor/active riêng, chiếu theo từng đoạn hoặc ô bằng `AddSubrange` | Bộ định tuyến trong probe nhận thông điệp kéo và giữ đúng cả bốn hướng 2→15, 15→2, 15→47 và 47→15. Logic dùng cho Shift+Trái/Phải cũng đạt bốn hướng khi gọi trực tiếp, kể cả bước qua emoji. |
| Thao tác native với hai span | In nghiêng áp vào cả hai span. `WM_CLEAR` xóa cả 10 đơn vị UTF-16 được chọn và một lượt undo trả lại cả hai span. `WM_CHAR` chỉ thay chữ trong span đang hoạt động và undo gõ đè chỉ khôi phục span đó. `Selection.GetText` cũng chỉ trả văn bản của span đang hoạt động. |
| Ứng dụng định tuyến gõ đè thường | Probe nhóm xóa hai span và chèn ký tự tại đầu vùng chọn trong một edit collection. Undo một lần trả lại đúng văn bản và probe chiếu lại cả hai span. Ca này dùng `WM_CHAR` với ký tự thường. |
| Thao tác qua Rust với hai đầu chính xác | WinUI lấy offset đoạn 2 và ô `(0,0)` offset 2 từ range độc lập. Một batch gõ đè sửa đúng hai phần văn bản, giữ cấu trúc bảng và các ô khác. Undo một lần phục hồi văn bản và mark in đậm. |

## Kiểm chứng lưu và undo trên cùng host ngày 01/12/2026

- Host `RICHEDIT50W` giữ anchor/active từ TOM2 và gọi C ABI `notes_ffi.dll` trong cùng tiến trình. Với vùng 2→15, một ký tự đi qua handler `WM_CHAR`, tạo batch sửa đoạn trước bảng và ô đầu. Rust trả revision 2. Một phiên mở lại độc lập đọc `TrX` và đúng phần còn lại của ô. Undo qua Rust trả revision 3, mark in đậm và vùng chọn có hướng 2→15. [Mã Win32](../../../clients/windows/Notes/Testing/NativeRichEditSelectionProbe.cpp) · [Adapter Rust](../../../clients/windows/Notes/Testing/NativeRichEditRustProbe.h) · [Log](../../../target/w10-selection/same-host-rust.txt)
- Probe giữ văn bản đang composition trong control và chỉ gửi batch sau khi có tín hiệu kết thúc. Replay dùng thông báo bắt đầu/kết thúc và chèn sẵn `tiếng` vào vị trí thử, tạo revision 4. Undo trả revision 5. Replay hủy với vùng chọn ngược 15→2 giữ revision 5, nội dung đã lưu và hai đầu vùng chọn. [Thông báo kết thúc composition của Rich Edit](https://learn.microsoft.com/en-us/windows/win32/controls/en-endcomposition)
- UI Automation nhận một Rich Edit document và bảng 2×2. WinApp CLI nhiều lần từ chối gửi phím vì cửa sổ mất foreground. Lượt công cụ báo đã gửi phím cũng chưa có `WM_KEYDOWN` hoặc thông báo composition tương ứng trong probe. Ca Shift+mũi tên thật và Telex commit/hủy vẫn mở. [Log gửi phím](../../../target/w10-selection/desktop-key-attempt.txt) · [Log host desktop](../../../target/w10-selection/same-host-desktop.txt)

### Lặp lại trên desktop Windows

1. Chạy **Thử sửa và hoàn tác** trong WinUI prototype và lưu phần từ `{\rtf1` của báo cáo vào `fixture.rtf`. Build Windows core để lấy đúng DLL x64.
2. Biên dịch trong x64 Native Tools với `cl /D_RICHEDIT_VER=0x0800 /EHsc /W4 /utf-8 /std:c++20 NativeRichEditSelectionProbe.cpp /link user32.lib oleaut32.lib ole32.lib comctl32.lib imm32.lib windowsapp.lib`.
3. Chạy `NativeRichEditSelectionProbe.exe fixture.rtf <notes_ffi.dll> <kho-thử-riêng>` để chạy replay. Thêm `--interactive` để mở cửa sổ kiểm tra phím.
4. Bấm `F7`, giữ Shift và bấm Phải đến ô A1, rồi bấm Trái để thu vùng chọn. `F5` đặt vùng 2→15. `F8` đặt caret sau emoji trong A1 để thử riêng chữ trong ô. Dùng `F6` để kích hoạt Vietnamese Telex, `F2` để chuẩn bị ca, rồi gõ `tieengs`. `F3` yêu cầu hoàn tất composition và `F4` yêu cầu hủy. Đối chiếu log IME, revision và vùng chọn khi cửa sổ có focus. [Vietnamese Telex trên Windows](https://learn.microsoft.com/en-us/globalization/input/vietnamese-ime)

Trong lượt nối Rust đầu tiên, adapter thử ánh xạ đoạn trước bảng và ô đầu trong fixture. Các lượt desktop bên dưới kiểm chứng tiếp đường nhập và chỉnh sửa. [TD-026](../../technical-debt.md)

## Chạy lại trên desktop tương tác ngày 01/12/2026

- Đã mở bản x64 trong chế độ `--interactive` với kho thử mới. Cây trợ năng báo focus ở `RichEdit Control`. Khi công cụ gửi Shift+Phải, tiêu đề vẫn ở trạng thái `Ready`. Log native ghi các lần lấy/mất focus mà chưa ghi `WM_KEYDOWN` hay thông báo IME. Ca bàn phím và Telex chờ thao tác trực tiếp khi cửa sổ giữ foreground. [Log desktop](../../../target/w10-selection/focused-desktop.txt)
- Chạy đối chứng cùng executable với kho thử riêng. Lưu, mở lại và undo vẫn đạt. Replay commit tạo revision 4 và hủy giữ revision 5 sau undo. [Log đối chứng](../../../target/w10-selection/focused-control.txt)
- Khi thao tác trực tiếp, host ghi nhận `WM_KEYDOWN` với Shift giữ ở trạng thái down và vùng chọn từ ô hiện tại qua hàng kế tiếp (32→37). Lượt này cũng làm lộ lỗi của probe. Các chỉnh sửa ngoài ca thử có thể làm lệch offset fixture trước khi chạy Telex. Đã chặn đường nhập ngoài ca thử, thêm `F7` để đặt lại caret về offset 2 và kiểm tra văn bản gốc trước batch Rust. [Log lượt đầu](../../../target/w10-selection/focused-desktop.txt)
- Bản đã sửa vẫn qua lưu, mở lại, undo và replay commit/hủy trên kho mới. [Log đối chứng sau sửa](../../../target/w10-selection/focused-fixed-control.txt)
- Bản đã sửa nhận `WM_KEYDOWN` Shift+Phải thật và chiếu đúng vùng 2→15 thành hai span 2–10 và 13–15. Lượt này diễn ra khi probe còn ở chế độ thử composition. Ca độc lập sau `F7` vẫn còn mở.
- Sau `F6`, profile Windows Vietnamese Telex trả `0x80004005` và `Telex active=0`. Danh sách bộ gõ của tài khoản xác nhận chỉ có `en-US` với `0409:00000409`. Hai lượt gõ trực tiếp vào control ghi phím, nhưng thiếu thông báo IME. Sau `F3`, probe giữ revision 1 và khôi phục vùng 2→15. [Log desktop sau sửa](../../../target/w10-selection/focused-retry.txt)

## Kiểm chứng sau khi thêm Vietnamese Telex ngày 01/12/2026

- Đã thêm profile Vietnamese Telex vào tài khoản Windows. Đọc lại cấu hình thấy cả TIP Telex và bộ gõ US hiện có. [Cấu hình đã xác minh](../../../target/w10-selection/telex-profile.json) · [Mã profile của Microsoft](https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/default-input-locales-for-windows-language-packs?view=windows-11)
- **Ca Shift+Phải độc lập đạt.** Sau `F7`, host nhận các `WM_KEYDOWN` thật và tăng điểm cuối từ 2 qua 10, 13, 14 đến 15. TOM2 chiếu đúng hai span 2–10 và 13–15. Ba lần Shift+Trái thu vùng chọn về 2→10. [Log Shift+mũi tên](../../../target/w10-selection/telex-desktop.txt)
- Lượt gõ đầu sau khi thêm bộ gõ chưa phát sinh thông báo bắt đầu hoặc kết thúc composition. `F3` để lại revision 1 và khôi phục vùng chọn. Bản probe mới thử chuyển ngôn ngữ trước khi kích hoạt profile qua `F6` và đọc lại profile đang hoạt động khi bấm `F2`. Đối chứng lưu, mở lại, undo và replay commit/hủy vẫn đạt. [Log probe có kiểm tra profile](../../../target/w10-selection/telex-verified-desktop.txt) · [Log đối chứng](../../../target/w10-selection/telex-verified-control.txt)
- Sau khi chuyển ngôn ngữ qua `F6`, probe xác nhận `Telex active=1` và nhận sự kiện IME thật. Lượt đầu lưu sớm `tiê` khi Telex kết thúc một đoạn composition giữa chuỗi `tieengs`. Đã sửa để probe chỉ ghi Rust sau `F3` và nhận cả thông báo có đồng thời cờ kết thúc và văn bản mới. [Log phát hiện lưu sớm](../../../target/w10-selection/telex-verified-desktop.txt)
- Ca hủy trên desktop đã nhận `EN_STARTCOMPOSITION` và `EN_ENDCOMPOSITION`, sau đó `F4` khôi phục vùng 2→15 ở revision 1. Lượt commit từ trạng thái sạch cần chứng minh lưu trọn `tiếng`. [Log ca hủy](../../../target/w10-selection/telex-commit-desktop.txt)
- Sau khi sửa lỗi lưu sớm, thử từ trạng thái sạch với `Telex active=1`. `F3` rồi dấu cách tạo `EN_ENDCOMPOSITION` và một batch, nhưng Rust nhận `tieengs` nguyên dạng. Điều kiện lưu đúng `tiếng` chưa đạt. [Log commit thật](../../../target/w10-selection/telex-final-desktop.txt)
- Probe tạo ranh giới từ ở hai bên caret trong phần gõ tạm. Hai dấu cách tạm được bỏ trước batch. Lượt desktop xác nhận `Telex active=1`, bắt đầu và kết thúc composition thật, rồi lưu đúng `tiếng` trong một batch ở revision 2. `Ctrl+Z` phục hồi vùng 2→15 ở revision 3. Ca hủy tiếp theo dùng `F4`, phục hồi cả hai đầu vùng chọn, giữ revision 3 và không gửi ACK lưu. [Log desktop](../../../target/w10-selection/telex-bounded-desktop.txt) · [Log đối chứng](../../../target/w10-selection/telex-bounded-control.txt)
- Ca gõ cạnh emoji trong A1 nhận composition thật, lưu `tiếng` ở revision 2 bằng đúng một phép sửa ô và hoàn tác về caret UTF-16 29 ở revision 3. [Log desktop trong ô](../../../target/w10-selection/telex-cell-desktop.txt) · [Log đối chứng trong ô](../../../target/w10-selection/telex-cell-control.txt)
- Probe Win32 đã kiểm tra ảnh và trường hyperlink chọn/xóa được nguyên khối, văn bản kề giữ nguyên và native undo phục hồi mỗi đối tượng. Còn xác nhận phép xóa vùng chọn có hai đối tượng này qua mô hình block Rust. [Log ảnh và liên kết](../../../target/w10-selection/telex-atoms.txt)
- Trong cùng cửa sổ WinUI Debug, `RichEditBox` trả `E_NOINTERFACE` cho `ITextDocument2` và `ITextRange2`, còn HWND con `RICHEDIT50W` dựng bằng `WS_CHILD` trả `S_OK` cho `ITextDocument2`. Ca này tạo và hủy HWND trên luồng UI để xác nhận API. Còn kiểm tra lifecycle và focus của vùng nhập nhúng, các hướng kéo chọn trực tiếp bằng chuột/phím và đường Rust cho block nhúng. [Log WinUI và HWND con](../../../target/w10-selection/winui-child/rich-edit-prototype.txt)

## Host WinUI nhúng và giao dịch block ngày 01/12/2026

- Cửa sổ thử `--embedded-rich-edit-prototype` dùng một HWND con `RICHEDIT50W` trong WinUI Debug. HWND thường bị XAML che khi chụp cửa sổ, kể cả sau khi đưa lên đầu Z-order. Thêm `WS_EX_LAYERED` với alpha 255, canvas hiện đủ bảng, ảnh và liên kết. UI Automation đọc được một tài liệu Rich Edit, bảng 2×2, ảnh và hyperlink. [Host trong editor thư viện](../../../clients/windows/Notes/NativeRichEditHost.cs)
- Kéo chuột trên desktop giữ đúng các cặp anchor→active `2→15`, `15→2`, `15→47` và `47→15`. Cả bốn ca báo `exact=1` và `focus=1`. Click vào TextBox WinUI làm Rich Edit mất focus. Nút Focus native canvas đưa focus trở lại. [Log kéo và focus](../../../target/w10-embedded-layered/embedded-probe.txt)
- Sample PNG được thêm qua `paste_image` và thẻ trỏ đến một ghi chú thử có thật. Probe đọc hai subrange TOM2 và ánh xạ chúng thành hai `remove_embed` trong một batch revision 2→3. Phiên Rust khác mở lại xác nhận chỉ mất đúng hai block. Một lần undo 3→4 trả hai patch `upsert`, đúng ID, vị trí, nội dung, tệp PNG và vùng chọn trong native sau khi nạp lại fixture. [Log Rust trên host nhúng](../../../target/w10-embedded-layered/embedded-probe.txt)
- Trên cùng host nhúng, Shift+Phải đi qua ngắt đoạn `2→10→13→15` và Shift+Trái đi ngược `15→13→10→9`. Telex thật qua một ACK lưu `tiếng`, rồi undo trả `2→15`. Ca hủy giữ revision 3. Commit cạnh emoji trong A1 lên revision 4, undo lên 5 và trả caret về 29. [Log bàn phím và Telex nhúng](../../../target/w10-embedded-final/embedded-probe.txt) · [Replay standalone sau sửa](../../../target/w10-embedded-standalone/rust.txt)
- Lặp lại bằng .NET Debug x64 với `notes_ffi.dll` và `M1/pixel.png`. Trong x64 Native Tools, biên dịch `cl /LD /MT /DNOTES_EMBEDDED_PROBE /D_RICHEDIT_VER=0x0800 /EHsc /W4 /utf-8 /std:c++20 NativeRichEditSelectionProbe.cpp /Fe:NotesRichEditProbe.dll /link user32.lib oleaut32.lib ole32.lib comctl32.lib imm32.lib windowsapp.lib` và đặt DLL cạnh `Notes.exe`. Mỗi lượt mở dùng kho thử riêng cạnh executable.
- Đã lặp ca Telex cạnh emoji trên snapshot thật của editor thư viện. Dùng Enter để commit và Escape để hủy. Undo qua Rust khôi phục vùng chọn ngược `18→16` trong A1. [Kết quả tích hợp](task-011-single-canvas-integration.md)

[Đặc tả · AC-10](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
