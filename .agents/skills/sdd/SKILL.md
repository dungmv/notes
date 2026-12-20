---
name: sdd
description: Áp dụng Spec-Driven Development trong repo Notes khi thêm feature, thay đổi hành vi, viết hoặc cập nhật spec, lập kế hoạch, chia task, triển khai và nghiệm thu tính năng.
---

# Phát triển theo đặc tả

Đọc [AGENTS.md](../../../AGENTS.md) và quy tắc tại thư mục liên quan. Tìm spec, plan, task, mã nguồn và test hiện có trước khi tạo file. Khi tiếp tục công việc, đối chiếu tiến độ với bằng chứng và dùng lại tài liệu phù hợp, giữ nguyên tên file.

Chỉ cấp mã spec cho tính năng ứng dụng. Khi bảo trì quy trình hoặc công cụ, cập nhật rule, skill hoặc tài liệu sử dụng tương ứng. Task bảo trì độc lập nằm trong `docs/maintenance/`. Không đưa quy trình SDD và workspace Zest vào danh mục tính năng.

## 1. Xác định yêu cầu

- Nếu chỉ viết spec, dừng sau bước 2. Nếu chỉ lập kế hoạch, hoàn tất bước 3 gồm các file task. Nếu được giao triển khai, thực hiện đến bước 5. Với yêu cầu chỉ đánh giá, báo cáo phát hiện trong phạm vi được hỏi.
- Đối chiếu [danh mục spec](../../../docs/specs/README.md) và hành vi hiện tại. Khi thiếu quyết định ảnh hưởng đến đầu vào, đầu ra hoặc nghiệm thu, hỏi cụ thể và nêu phần bị ảnh hưởng. Đánh dấu **Chờ xác nhận** trong bản nháp và tiếp tục phần độc lập. Chỉ chốt phần phụ thuộc khi đã rõ yêu cầu.

## 2. Viết đặc tả hành vi

Tra tính năng theo hành vi và kết quả trong danh mục. Gộp client và API phục vụ cùng hành vi, ví dụ đồng bộ giữa các thiết bị. Tránh dùng tên hệ điều hành, framework hoặc tầng kỹ thuật làm tên tính năng. Mở rộng mục hiện có hoặc thêm mục trong cùng nhóm cho nền tảng, giai đoạn hay biến thể mới. Chỉ tạo `docs/specs/NNN-<feature-slug>/` khi chưa có nhóm phù hợp. Kiểm tra mã trong danh mục và thư mục hiện có, lấy mã lớn nhất cộng một, đệm đủ ba chữ số. Giữ mã của các tính năng cũ. Đặt mã ở đầu tiêu đề spec và plan, cập nhật danh mục theo thứ tự tăng dần. Viết hoặc cập nhật `spec.md` tại đó và kiểm tra [danh mục](../../../docs/specs/README.md) có liên kết tới file này đúng một lần. Đối chiếu [kiến trúc hệ thống](../../../docs/architecture/README.md). Khi thay đổi kiến trúc, cập nhật chương phù hợp trong `docs/architecture/` và liên kết từ spec, plan hoặc task. Giữ mô tả kiến trúc và hợp đồng API tại đó, kể cả khi chỉ một tính năng sử dụng. Ghi mục tiêu người dùng, phạm vi và ngoài phạm vi, nền tảng áp dụng, điều kiện ban đầu, dữ liệu đầu vào và kết quả quan sát được. Nêu trường hợp lỗi, biên và hành vi offline hoặc sau đồng bộ khi liên quan.

Viết tiêu chí theo mẫu **AC-01 — Cho trước … Khi … Thì …**. Cấp mã tiếp theo trong toàn nhóm, giữ mã khi chỉnh sửa, dùng đường dẫn spec kèm mã nếu có nhiều spec. Ví dụ sau minh họa cách kiểm tra bộ lọc danh sách.

> AC-01 — Cho trước danh sách có cả ghi chú đã ghim và chưa ghim. Khi bật bộ lọc “Đã ghim”, danh sách chỉ hiện các ghi chú đã ghim.

## 3. Lập kế hoạch và chia task

Cập nhật mục lục và liên kết tới từng mục khi gộp nhiều giai đoạn. Dùng một `plan.md` cạnh `spec.md`. Đặt tài liệu bổ trợ riêng của tính năng ngoài kiến trúc hệ thống trong cùng thư mục và liên kết từ spec, plan hoặc task tương ứng. Ghi mục tiêu, liên kết spec, hiện trạng, đầu vào, ràng buộc, giả định đã xác nhận, phương án kỹ thuật, thành phần bị ảnh hưởng, thứ tự phụ thuộc và đầu ra. Với mỗi đầu ra, lập checklist tiêu chí và cách xác minh bằng test, lệnh hoặc thao tác cụ thể. Dùng ngưỡng đo có căn cứ.

Tạo từng file `task-<NNN>-<slug>.md` cạnh `plan.md`, đánh số tiếp theo trong thư mục. Liên kết về `./plan.md` và `./spec.md`, ghi phạm vi, phụ thuộc, mã AC phụ trách, cách kiểm tra và kết quả mong đợi. Trong plan ghi ngày cập nhật, trạng thái chung, số task hoàn thành trên tổng số và bảng sau. Kiểm tra mọi AC đều có task trước khi triển khai.

| Task (liên kết) | AC | Trạng thái | Bằng chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- | --- |

## 4. Triển khai

Nếu task thêm, sửa hoặc bỏ endpoint, đưa việc cập nhật collection vào tiêu chí hoàn thành của chính task đó. Dùng [skill zest](../zest/SKILL.md) để đồng bộ [request mẫu](../../../api/collections/) và [hướng dẫn sử dụng](../../../api/README.md) với hợp đồng API. Ghi bằng chứng kiểm tra vào task.

Làm theo thứ tự phụ thuộc. Với từng task, thêm hoặc cập nhật test cho hành vi liên quan, triển khai và chạy kiểm tra hồi quy phù hợp. Nếu cần kiểm tra thủ công, ghi điều kiện, thao tác và kết quả thực tế. Khi spec thay đổi, rà lại cả các task đã đóng, mở lại phần bị ảnh hưởng và kiểm chứng lại. Không sửa tiêu chí chỉ để khớp với code.

## 5. Kiểm chứng và báo cáo

- Cập nhật task, checklist và bảng tiến độ sau mỗi mốc. Dùng **Chưa bắt đầu**, **Đang thực hiện**, **Bị chặn**, **Hoàn thành**. Khi bị chặn, nêu điều kiện để tiếp tục.
- Ghi mã AC cùng lệnh hoặc ca kiểm tra và kết quả thực tế trong task. Tiêu chí chưa chạy hoặc thất bại vẫn để mở. Chỉ tính task hoàn thành khi đạt đủ tiêu chí. Ghi nợ kỹ thuật phát sinh và cập nhật nợ đã xử lý theo AGENTS.md.
- Kiểm tra liên kết từ danh mục đến spec, từ plan đến từng task và chiều ngược lại. Đối chiếu toàn bộ AC trước khi đóng plan. Báo cáo liên kết tài liệu đã tạo hoặc cập nhật, tiến độ, kết quả kiểm chứng, vướng mắc và bước còn lại nếu có.
