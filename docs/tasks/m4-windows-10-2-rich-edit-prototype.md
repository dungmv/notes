# M4-W.10.2 · Kiểm chứng bộ máy Rich Edit native

[Kế hoạch M4-W.10](../plans/20261201010453-windows-single-canvas-and-note-list.md)

**Trạng thái** — Bị chặn

## Phạm vi

Dùng một `RichEditBox` để kiểm chứng khả năng biểu diễn và sửa bảng ngay trong tài liệu Rich Edit. Nếu giới hạn của lớp WinUI cản ca bắt buộc, ghi phiên bản và ca tái hiện rồi kiểm chứng host Rich Edit native phù hợp với WinUI/MSIX. Đối chiếu [spec §2.3 và §3](../specs/03-features-and-editor.md) và [ca prototype macOS](./macos-textkit1-single-canvas-prototype.md) trên dữ liệu tương đương.

## Phụ thuộc

Môi trường WinUI/Windows App SDK, `notes_ffi.dll` đúng kiến trúc và tài liệu thử gồm đoạn trước/sau bảng 2×2, ô có marks, checklist, ảnh, thẻ liên kết, tiếng Việt và emoji. Dùng hợp đồng và fixture editor chung của [M0](../../fixtures/m0/README.md) làm điểm xuất phát.

## Tiêu chí nghiệm thu

- [ ] Cây UI/focus và API editor thể hiện một vùng nhập/tài liệu. Gõ Telex và sửa cạnh emoji trong ô, di chuyển con trỏ từ văn bản vào ô và từ ô ra đoạn sau; thao tác giữ cùng vùng nhập.
- [ ] Kéo chuột và dùng Shift+mũi tên theo cả hai hướng qua ranh giới ô/đoạn. Đọc được hai đầu vùng chọn, ID block, tọa độ ô và offset UTF-16, kể cả tại ngắt đoạn và dấu phân cách của bảng.
- [ ] Kiểm chứng ảnh và thẻ liên kết chọn/xóa được theo khối, các phần chữ trong vùng chọn vẫn định dạng được. Diễn tập xóa/gõ đè qua bảng, chuyển thành một batch Rust và undo một lần để xác nhận khôi phục cấu trúc, marks và vùng chọn. Xác nhận sửa ô đi qua `EditorOp`/patch và mở lại đúng ô.
- [x] Ghi mã thử, cấu hình, kết quả từng ca và giới hạn của hai host đã thử.

## Kết quả ngày 01/12/2026

Chạy x64 Debug trên Windows `10.0.26300.0`, Windows App SDK `2.7.0`. Chạy `Notes.exe --rich-edit-prototype` và chọn **Thử sửa và hoàn tác**. Cùng fixture được nạp vào `RichEditBox` của WinUI (RTF báo `Riched20 12.7.0000`) và `RICHEDIT50W` (`msftedit.dll 10.0.26100.8117`) qua `EM_STREAMIN`. [Mã thử WinUI](../../clients/windows/Notes/Testing/RichEditPrototype.cs) · [Mã thử Win32](../../clients/windows/Notes/Testing/NativeRichEditProbe.cs) · [Log](../../target/w10-evidence/rich-edit-prototype.txt)

| Ca thử | Yêu cầu | RichEditBox TOM | Win32 EM_EXSETSEL/EM_EXGETSEL |
| --- | --- | --- | --- |
| Đoạn trước → giữa ô đầu | 2–15 | 2–35 | 2–35 |
| Giữa ô đầu → đoạn sau | 15–47 | 11–47 | 11–47 |
| Trong cùng ô | 14–15 | 14–15 | 14–15 |

- UI Automation nhận một `Edit` và bảng 2×2. RTF giữ tiếng Việt, emoji, chữ in đậm, ảnh và hyperlink trong cùng tài liệu. Sửa cạnh emoji tại offset UTF-16 16, lưu qua FFI rồi mở lại đúng ô `(0,0)`.
- Thay vùng chọn bao hết bảng qua một batch Rust đưa revision 2 lên 3. Undo lên revision 4 và patch phục hồi bảng, nội dung ô và mark in đậm. Prototype nạp lại RTF và phục hồi vùng chọn bao hết bảng. Giao dịch app tự suy từ vùng kéo chọn và thao tác ảnh/liên kết như một khối vẫn cần kiểm chứng.
- Cả hai host tự mở rộng vùng chọn về ranh giới hàng khi đầu còn lại ở ngoài bảng. Điều kiện chốt host còn thiếu là giữ đúng hai đầu vùng chọn xuyên ô, sau đó kiểm chứng kéo chuột, Shift+mũi tên và Telex thật. [TD-026](../technical-debt.md)

## Kiểm chứng tiếp theo ngày 01/12/2026

Trên cùng Windows x64, thử TOM/TOM2 bằng probe C++ và WinUI Debug. Dùng RTF của fixture trước đó, có đoạn trước/sau bảng 2×2, ảnh và liên kết. [Probe Win32](../../clients/windows/Notes/Testing/NativeRichEditSelectionProbe.cpp) · [Log Win32](../../target/w10-selection/native-tom.txt) · [Log WinUI](../../target/w10-selection/app/rich-edit-prototype.txt)

| Cách thử | Kết quả |
| --- | --- |
| `Document.Range`, WinUI `GetRange` | Range độc lập giữ đúng 2–15. `Range.Select` và `Selection.SetRange` mở rộng vùng đang hiển thị thành 2–35. Kéo chuột bằng thông điệp Win32 gốc mở rộng giống nhau theo cả hai chiều. |
| `SetActiveSubrange`, `AddSubrange` với một range cắt ranh giới | `SetActiveSubrange` trả `E_NOTIMPL`. `AddSubrange` trả thành công nhưng để selection ở caret. Tạo nhiều span trên range độc lập rồi gọi `Select` chỉ chiếu span đang hoạt động. |
| Giữ anchor/active riêng, chiếu theo từng đoạn hoặc ô bằng `AddSubrange` | Bộ định tuyến trong probe nhận thông điệp kéo và giữ đúng cả bốn hướng 2→15, 15→2, 15→47 và 47→15. Logic dùng cho Shift+Trái/Phải cũng đạt bốn hướng khi gọi trực tiếp, kể cả bước qua emoji. |
| Thao tác native với hai span | In nghiêng áp vào cả hai span. `WM_CLEAR` xóa cả 10 đơn vị UTF-16 được chọn và một lượt undo trả lại cả hai span. `WM_CHAR` chỉ thay chữ trong span đang hoạt động và undo gõ đè chỉ khôi phục span đó. `Selection.GetText` cũng chỉ trả văn bản của span đang hoạt động. |
| Ứng dụng định tuyến gõ đè thường | Probe nhóm xóa hai span và chèn ký tự tại đầu vùng chọn trong một edit collection. Undo một lần trả lại đúng văn bản và probe chiếu lại cả hai span. Ca này dùng `WM_CHAR` với ký tự thường. |
| Thao tác qua Rust với hai đầu chính xác | WinUI lấy offset đoạn 2 và ô `(0,0)` offset 2 từ range độc lập. Một batch gõ đè sửa đúng hai phần văn bản, giữ cấu trúc bảng và các ô khác. Undo một lần phục hồi văn bản và mark in đậm. |

## Kiểm chứng lưu và undo trên cùng host ngày 01/12/2026

- Host `RICHEDIT50W` giữ anchor/active từ TOM2 và gọi C ABI `notes_ffi.dll` trong cùng tiến trình. Với vùng 2→15, một ký tự đi qua handler `WM_CHAR`, tạo batch sửa đoạn trước bảng và ô đầu. Rust trả revision 2. Một phiên mở lại độc lập đọc `TrX` và đúng phần còn lại của ô. Undo qua Rust trả revision 3, mark in đậm và vùng chọn có hướng 2→15. [Mã Win32](../../clients/windows/Notes/Testing/NativeRichEditSelectionProbe.cpp) · [Adapter Rust](../../clients/windows/Notes/Testing/NativeRichEditRustProbe.h) · [Log](../../target/w10-selection/same-host-rust.txt)
- Probe giữ văn bản đang composition trong control và chỉ gửi batch sau khi có tín hiệu kết thúc. Replay dùng thông báo bắt đầu/kết thúc và chèn sẵn `tiếng` vào vị trí thử, tạo revision 4. Undo trả revision 5. Replay hủy với vùng chọn ngược 15→2 giữ revision 5, nội dung đã lưu và hai đầu vùng chọn. [Thông báo kết thúc composition của Rich Edit](https://learn.microsoft.com/en-us/windows/win32/controls/en-endcomposition)
- UI Automation nhận một Rich Edit document và bảng 2×2. WinApp CLI nhiều lần từ chối gửi phím vì cửa sổ mất foreground. Lượt công cụ báo đã gửi phím cũng chưa có `WM_KEYDOWN` hoặc thông báo composition tương ứng trong probe. Ca Shift+mũi tên thật và Telex commit/hủy vẫn mở. [Log gửi phím](../../target/w10-selection/desktop-key-attempt.txt) · [Log host desktop](../../target/w10-selection/same-host-desktop.txt)

### Lặp lại trên desktop Windows

1. Chạy **Thử sửa và hoàn tác** trong WinUI prototype và lưu phần từ `{\rtf1` của báo cáo vào `fixture.rtf`. Build Windows core để lấy đúng DLL x64.
2. Biên dịch trong x64 Native Tools với `cl /D_RICHEDIT_VER=0x0800 /EHsc /W4 /utf-8 /std:c++20 NativeRichEditSelectionProbe.cpp /link user32.lib oleaut32.lib ole32.lib comctl32.lib imm32.lib windowsapp.lib`.
3. Chạy `NativeRichEditSelectionProbe.exe fixture.rtf <notes_ffi.dll> <kho-thử-riêng>` để chạy replay. Thêm `--interactive` để mở cửa sổ kiểm tra phím.
4. Từ caret khởi tạo, giữ Shift và bấm Phải đến ô A1, rồi bấm Trái để thử chiều ngược. `F5` đặt lại vùng 2→15. Chọn bộ gõ Vietnamese Telex đang cài hoặc dùng `F6` để thử kích hoạt profile trong tiến trình. `F2` chuẩn bị ca Telex, sau đó gõ `tieengs` bằng bàn phím. `F3` yêu cầu bộ gõ hoàn tất và `F4` yêu cầu hủy. Giữ cửa sổ có focus và đọc log để xác nhận sự kiện IME, revision và vùng chọn. [Vietnamese Telex trên Windows](https://learn.microsoft.com/en-us/globalization/input/vietnamese-ime)

Chưa chốt host. Adapter thử chỉ ánh xạ đoạn trước bảng và ô đầu trong fixture. Cần xác nhận phím và Telex thật, cùng chỉnh sửa nguyên khối ảnh/liên kết theo tiêu chí nghiệm thu, trước khi thay editor chính. [TD-026](../technical-debt.md)

## Chạy lại trên desktop tương tác ngày 01/12/2026

- Đã mở bản x64 trong chế độ `--interactive` với kho thử mới. Cây trợ năng báo focus ở `RichEdit Control`. Khi công cụ gửi Shift+Phải, tiêu đề vẫn ở trạng thái `Ready`. Log native ghi các lần lấy/mất focus mà chưa ghi `WM_KEYDOWN` hay thông báo IME. Ca bàn phím và Telex chờ thao tác trực tiếp khi cửa sổ giữ foreground. [Log desktop](../../target/w10-selection/focused-desktop.txt)
- Chạy đối chứng cùng executable với kho thử riêng. Lưu, mở lại và undo vẫn đạt. Replay commit tạo revision 4 và hủy giữ revision 5 sau undo. [Log đối chứng](../../target/w10-selection/focused-control.txt)
- Khi thao tác trực tiếp, host ghi nhận `WM_KEYDOWN` với Shift giữ ở trạng thái down và vùng chọn từ ô hiện tại qua hàng kế tiếp (32→37). Lượt này cũng làm lộ lỗi của probe. Các chỉnh sửa ngoài ca thử có thể làm lệch offset fixture trước khi chạy Telex. Đã chặn đường nhập ngoài ca thử, thêm `F7` để đặt lại caret về offset 2 và kiểm tra văn bản gốc trước batch Rust. [Log lượt đầu](../../target/w10-selection/focused-desktop.txt)
- Bản đã sửa vẫn qua lưu, mở lại, undo và replay commit/hủy trên kho mới. [Log đối chứng sau sửa](../../target/w10-selection/focused-fixed-control.txt)
- Bản đã sửa nhận `WM_KEYDOWN` Shift+Phải thật và chiếu đúng vùng 2→15 thành hai span 2–10 và 13–15. Lượt này diễn ra khi probe còn ở chế độ thử composition. Ca độc lập sau `F7` vẫn còn mở.
- Sau `F6`, profile Windows Vietnamese Telex trả `0x80004005` và `Telex active=0`. Danh sách bộ gõ của tài khoản xác nhận chỉ có `en-US` với `0409:00000409`. Hai lượt gõ trực tiếp vào control ghi phím, nhưng thiếu thông báo IME. Sau `F3`, probe giữ revision 1 và khôi phục vùng 2→15. [Log desktop sau sửa](../../target/w10-selection/focused-retry.txt)

Để gỡ vướng, cần một phiên có Vietnamese Telex của Windows đang hoạt động. Dùng `F4` để thoát ca composition đang mở trước khi dùng `F7` chạy riêng ca Shift+Phải. Sau đó xác nhận cả commit và hủy có thông báo composition thật. Cấu hình bộ gõ của tài khoản hiện giữ nguyên.
