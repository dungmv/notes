# Thêm skill lập kế hoạch triển khai

## Phạm vi

Thêm [skill `create-implementation-plan`](../../.agents/skills/create-implementation-plan/SKILL.md) cho repo Notes để lập và cập nhật kế hoạch triển khai có mô tả đầu vào, tiêu chí nghiệm thu đầu ra và báo cáo tiến độ theo task.

## Phụ thuộc

- [Quy ước lập kế hoạch, task và theo dõi nợ kỹ thuật](../../AGENTS.md)

## Tiêu chí nghiệm thu

- Skill mô tả cách ghi đầu vào, nguồn tham chiếu, giả định và thông tin còn thiếu.
- Skill yêu cầu hỏi người dùng khi đầu vào, đầu ra hoặc tiêu chí nghiệm thu còn thiếu hay có nhiều cách hiểu. Bản nháp ghi rõ mục chờ xác nhận và chỉ chốt kế hoạch khi đã có câu trả lời.
- Skill yêu cầu tiêu chí nghiệm thu quan sát được và cách xác minh cho từng đầu ra.
- Skill yêu cầu báo cáo trạng thái chung, số task hoàn thành, vướng mắc, bước tiếp theo và cập nhật khi trạng thái thay đổi.
- Skill tuân thủ quy ước đặt tên kế hoạch và liên kết với các file task của repo.
