# Tách quy trình dự án và tài liệu API khỏi danh mục tính năng

## Phạm vi và phụ thuộc

Cập nhật [quy tắc dự án](../../AGENTS.md), [SDD](../../.agents/skills/sdd/SKILL.md), [Spring Boot](../../.agents/skills/spring-boot-backend/SKILL.md) và [Zest](../../.agents/skills/zest/SKILL.md) dựa trên [workspace hiện có](../../api/README.md).

## Tiêu chí nghiệm thu

- Danh mục chỉ chứa tính năng ứng dụng, giữ nguyên các mã task còn lại.
- Quy tắc tạo API yêu cầu request mẫu trong collection nghiệp vụ, kiểm tra hợp đồng, biến và xác thực.
- Hướng dẫn cho người dùng mở được từ README. Liên kết nội bộ, metadata collection và các skill hợp lệ.

## Kết quả

Đã kiểm tra 7 thư mục tính năng, các liên kết tài liệu và 3 skill. Kiểm tra tĩnh 20 request thuộc 6 collection đạt về YAML, JSON mẫu, biến môi trường và thứ tự request. Không gửi request đến dịch vụ. Các tệp build cục bộ còn thiếu đã được ghi trong TD-049.
