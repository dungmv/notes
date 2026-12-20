# UX.1 · Khảo sát và thiết kế desktop

[Kế hoạch UI/UX desktop](plan.md#cải-thiện-thanh-công-cụ-và-canvas-trên-desktop)

## Phạm vi

Đối chiếu thanh công cụ và canvas trên macOS và Windows bằng cùng một ghi chú có Title, bảng giữa hai đoạn, checklist và danh sách đánh số, dấu đầu dòng. Chốt thiết kế ở cửa sổ rộng và hẹp.

## Phụ thuộc

Hai app native, phiên desktop tương tác, kho thử và [spec editor](../002-note-editing/spec.md#hành-vi-soạn-thảo).

## Tiêu chí nghiệm thu

- [ ] Ghi build, OS, kích thước và ảnh khi con trỏ ở đoạn thường, ô bảng và mục danh sách. Chạy thử lệnh thêm hàng/cột và ghi vị trí chèn, con trỏ, số thao tác và lỗi quan sát được.
- [ ] Bản phác rộng/hẹp cho biết nhóm lệnh trên thanh công cụ, menu theo ngữ cảnh ô, tiêu đề, khung bảng, checkbox và căn lề danh sách.
- [ ] Chốt trạng thái chọn, focus và nhãn lệnh cho từng vị trí con trỏ. Đối chiếu kiểu chữ và khoảng cách với spec canvas, có bước tái hiện và kết quả mong đợi cho từng vấn đề.

## Tiến độ 01/12/2026

Giữ nhóm định dạng chữ và nhóm Kiểu đoạn, Danh sách, Checklist, Bảng ngang hàng. Lệnh chỉnh hàng/cột nằm trong menu Bảng tại ô đang chọn. Canvas hiển thị theo vị trí tài liệu. Nội dung bảng dùng khoảng đệm và đường lưới. Căn phần văn bản của mục danh sách theo điểm tab sau dấu đầu dòng. Đã có ảnh trước và sau trên Windows. Cần đối chiếu các trạng thái tương ứng trên macOS.

[Đặc tả · AC-21](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
