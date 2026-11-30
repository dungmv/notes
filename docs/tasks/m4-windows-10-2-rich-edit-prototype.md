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
- [x] Ghi mã thử, cấu hình, kết quả từng ca và giới hạn của hai host đã thử. Để mở tích hợp, cần chứng minh vùng chọn giữ được điểm cuối trong ô khi bắt đầu hoặc kết thúc ngoài bảng.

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
