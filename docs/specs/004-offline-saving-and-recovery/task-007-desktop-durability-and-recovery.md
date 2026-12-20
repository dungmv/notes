# M2.6 · Lưu bền vững và phục hồi desktop

**Phụ thuộc** — [M1.8](task-003-macos-offline-acceptance.md) đạt, luồng Windows từ [M2.1](task-005-windows-build-and-offline-ffi.md) đến [M2.4](../003-attachments-links-and-import-export/task-003-windows-attachments-and-links.md), phiên bản fixture từ [M2.5](task-006-desktop-fixtures-and-compatibility.md).

## Phạm vi

Kiểm tra luồng ghi thật qua FFI trên cả hai OS với mạng tắt. Xác minh ACK, flush khi đổi vòng đời, lỗi ghi và thử lại, tính nhất quán của nội dung, chỉ mục tìm kiếm và blob, cùng migration từ phiên bản SQLite cũ được M1 hỗ trợ.

## Tiêu chí nghiệm thu

- [ ] Sau khi app báo **Đã lưu** cho lần sửa văn bản và dán ảnh, dừng cưỡng bức tiến trình ngay sau ACK. Mở lại và đối chiếu nội dung, định dạng, trạng thái checklist, ảnh và kết quả tìm kiếm đã commit.
- [ ] Khi ghi thất bại trước commit, lần sửa chưa ACK không được báo **Đã lưu**. Tái tạo lỗi ghi trong transaction SQLCipher từ client qua FFI và kiểm tra revision, snapshot, FTS trước retry. Sau rollback, thử lại trong phiên commit đúng thứ tự, ảnh xuất hiện một lần tại vị trí mong đợi và chỉ mục khớp nội dung.
- [ ] Chuyển ghi chú hoặc đóng app bình thường yêu cầu flush. Nếu flush lỗi, UI báo trạng thái lưu theo hợp đồng M1 và giữ phần chờ lưu để thử lại trong phiên.
- [ ] Migration chạy trên bản sao SQLite cũ cùng blob tương ứng. Sau khi mở và ghi lại, ghi chú, liên kết, FTS và ảnh còn nhất quán. Lưu kết quả từng ca trên cả hai OS và cập nhật TD-010.

## Tiến độ 01/12/2026

**Bị chặn đến khi M1.8 đạt.** Baseline Windows từng đạt cả hai ca dừng sau ACK và retry bằng trigger trên kho trước SQLCipher. Lượt mới đạt dừng sau ACK văn bản. Ca `image` và `retry` dừng khi WinRT mở ảnh mẫu. Retry văn bản đã đi qua marker Debug trước bước ảnh. Cần chạy lại trên desktop offline với app và công cụ fixture cùng commit, đồng thời bổ sung bằng chứng lỗi SQLCipher trên đường lưu thật. [Biên bản M2 Windows](m2-windows-acceptance.md) · [TD-010](../../technical-debt.md#active-technical-debt)

[Kế hoạch đóng M1.8 và M2](plan.md#đóng-m18-và-nghiệm-thu-m2-hai-chiều) · [Kế hoạch M2](plan.md#m2--windows-offline-và-nghiệm-thu-desktop-chung) · [Hợp đồng lưu và phục hồi](../../architecture/storage.md#31-lưu-bền-vững-và-khôi-phục) · [Sổ nợ kỹ thuật](../../technical-debt.md)

[Đặc tả · AC-07](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
