# Di chuyển tài liệu theo tính năng

[Danh mục tính năng](../specs/README.md)

## Phạm vi và phụ thuộc

Dựa trên danh mục, liên kết trong kế hoạch và nội dung từng task để gom tài liệu. Giữ các mốc, trạng thái và kết quả thử nghiệm ban đầu. Di chuyển cả biên bản M0, M2 và ảnh replay. Cập nhật tham chiếu trong tài liệu, fixture và chú thích Rust.

## Tiêu chí nghiệm thu

- Mỗi tài liệu cũ có đúng một đích. Mỗi thư mục có spec, mỗi task liên kết về spec và plan, mỗi plan trỏ tới các task của nhóm.
- Các liên kết nội bộ đến file đã di chuyển vẫn dẫn đến đúng tài liệu. Phân biệt đường dẫn sai với bằng chứng build cục bộ không có trong Git.

## Kết quả ngày 2026-12-20

Đã đối chiếu tiêu đề của 8 spec, 19 plan và 109 task với Git, mỗi tài liệu có một đích duy nhất. Hai biên bản và ảnh replay đi cùng M0 hoặc M2. Đã kiểm tra danh mục, liên kết hai chiều, đường dẫn tài liệu và liên kết đến các mục trong Markdown. Có 108 đích cục bộ trong thư mục build không có trên máy, xem [TD-049](../technical-debt.md#active-technical-debt).
