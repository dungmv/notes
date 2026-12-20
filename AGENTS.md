# Agent Rules & Project Conventions

## Tài liệu kiến trúc

[docs/architecture/](docs/architecture/README.md) là nơi duy nhất mô tả kiến trúc hệ thống, ranh giới thành phần, FFI, thiết kế client, dữ liệu, đồng bộ, bảo mật, hợp đồng API và triển khai. Khi thay đổi thiết kế, cập nhật chương tương ứng và mục lục nếu có chương mới. Phân biệt hiện trạng với phương án dự kiến. Spec mô tả hành vi và tiêu chí nghiệm thu, plan và task ghi phạm vi triển khai cùng bằng chứng. Liên kết trực tiếp đến chương kiến trúc liên quan và kiểm tra các liên kết khi chuyển mục.

## 1. Một thư mục cho mỗi tính năng

Khi tạo hoặc thay đổi hành vi tính năng, viết spec, lập kế hoạch, chia task hoặc tiếp tục triển khai, **đọc và dùng [skill `sdd`](.agents/skills/sdd/SKILL.md)** ngay cả khi người dùng chỉ mô tả tính năng.

Tra [danh mục spec](docs/specs/README.md) trước khi tạo file. Ưu tiên bổ sung mục trong spec và plan của nhóm chức năng hiện có. Chỉ tạo thư mục mới khi phạm vi độc lập và chưa thuộc nhóm nào. Khác nền tảng, mốc phát hành, prototype hay lần refactor đều có thể là các mục trong cùng nhóm. Tên spec mô tả việc người dùng làm được. Nền tảng, framework, tầng kỹ thuật như backend và mốc phát hành là thông tin triển khai trong cùng tính năng.

Đặt tên thư mục theo mẫu `docs/specs/NNN-<feature-slug>/`. Dùng ba chữ số từ `001`, tiếp theo là tên ngắn mô tả hành động hoặc kết quả, viết thường không dấu và nối bằng gạch ngang. Trước khi tạo, kiểm tra cả thư mục và danh mục. Cấp mã lớn nhất hiện có cộng một, không lấp khoảng trống hoặc đánh lại số các tính năng cũ. Giữ mã khi đổi tên. Ghi cùng mã ở đầu tiêu đề spec, plan và sắp danh mục theo mã tăng dần. Đánh số task riêng trong mỗi tính năng.

Ví dụ rút gọn cho trình soạn thảo

```text
docs/specs/002-note-editing/
├── spec.md
├── plan.md
├── task-001-core.md
├── task-002-ui.md
└── verification.md
```

- Đặt toàn bộ tài liệu riêng của tính năng trong cùng thư mục nhóm, kể cả nghiên cứu tính năng, mockup và kết quả kiểm thử. Chỉ tạo file khi có nội dung và đến bước tương ứng. Các tên như `verification.md` là tùy chọn.
- Giữ đặc tả dùng chung trong `docs/specs/NNN-<feature-slug>/spec.md` và liên kết từ spec tính năng. Thêm liên kết đến từng `NNN-<feature-slug>/spec.md` trong danh mục. Dùng đường dẫn tương đối giữa các tài liệu.
- Lưu plan và task ngay trong thư mục nhóm. Không thêm timestamp vào tên plan. Với task dùng chung, giữ một bản tại nhóm chính và liên kết từ các kế hoạch khác.
- Chỉ tính năng ứng dụng được cấp mã trong `docs/specs/`. Quy trình, quy ước phát triển và hướng dẫn công cụ thuộc AGENTS.md hoặc skill tương ứng. Ghi task bảo trì độc lập ở `docs/maintenance/` theo tên mô tả, không tạo spec hoặc mã tính năng cho công việc này. Sửa lỗi khôi phục hành vi đã đặc tả, refactor giữ nguyên hành vi và bảo trì tài liệu có thể dùng lại spec và plan hiện có hoặc chỉ ghi task nếu không cần spec hay plan mới.

## Tài liệu API cho người dùng Zest

Khi thêm, sửa hoặc bỏ endpoint, **cập nhật [collection Zest](api/collections/) trong cùng thay đổi** theo [skill zest](.agents/skills/zest/SKILL.md). Mỗi API mới phải có request mẫu trong collection nghiệp vụ tương ứng. Tạo collection nếu chưa có. Dùng tên dễ hiểu, biến môi trường và dữ liệu mẫu để người đọc biết cách gọi API. Ghi điều kiện, thứ tự gọi và kết quả mong đợi trong [hướng dẫn workspace](api/README.md) khi cần.

Trước khi hoàn tất, đối chiếu request với controller, DTO và cấu hình xác thực. Kiểm tra YAML, JSON, biến, thứ tự request và loại bỏ ví dụ lỗi thời. Chỉ dùng giá trị giả hoặc biến cho dữ liệu nhạy cảm. Ghi kết quả vào task tính năng liên quan. Collection là tài liệu sử dụng API trong `api/`, không tạo spec hay task tính năng riêng cho workspace.

## 2. Quy trình Spec-Driven Development

1. **Đặc tả trước.** Viết hoặc cập nhật `spec.md` với phạm vi, hành vi và tiêu chí nghiệm thu có mã ổn định (`AC-01`, `AC-02`…).
   Đánh số AC duy nhất trong nhóm. Liên kết thẳng đến mục tương ứng khi spec hoặc plan có nhiều phần.
2. **Lập kế hoạch.** Viết hoặc cập nhật `plan.md`, liên kết với `spec.md` và liệt kê task cùng cách kiểm chứng cho từng AC.
3. **Chia task.** Lưu mỗi task triển khai thành một file `task-<NNN>-<slug>.md`, kể cả khi đã có task trên Codex. Đánh số từ `001` trong từng thư mục, không đổi số task cũ. Ghi phạm vi, phụ thuộc, tiêu chí nghiệm thu và liên kết tới spec, plan nếu có. Plan và task liên kết hai chiều.
4. **Triển khai theo task.** Chỉ sửa code tính năng khi spec, plan và task đã đủ cho phần việc đó. Khi yêu cầu thay đổi, cập nhật spec trước, sau đó đồng bộ plan, task và kiểm thử.
5. **Nghiệm thu.** Ghi bằng chứng cho từng tiêu chí trong task và cập nhật tiến độ plan. Chỉ đóng tính năng khi mọi task và tiêu chí đều đạt.

Nếu chỉ được giao viết tài liệu, dừng ở bước người dùng yêu cầu. Nếu được giao triển khai và yêu cầu rõ, tiếp tục qua các bước.

## 3. Technical Debt Tracking (`docs/technical-debt.md`)

- **Không được bỏ qua nợ kỹ thuật (No Silent Technical Debt)**: Mọi giải pháp tạm thời (workaround), đánh đổi kiến trúc (trade-off), phần chưa tối ưu, test bị hoãn, hoặc việc cần refactor sau đều **phải được ghi nhận** vào `docs/technical-debt.md`.
- Mỗi mục nợ kỹ thuật cần ghi rõ:
  - **ID** (ví dụ: `TD-001`)
  - **Khu vực / File liên quan**
  - **Mô tả vấn đề & Lý do tồn tại**
  - **Mức độ ưu tiên** (`High` / `Medium` / `Low`)
  - **Hướng xử lý đề xuất & Trạng thái** (`Open` / `In Progress` / `Resolved`)
- Khi xử lý xong một mục nợ kỹ thuật, cập nhật trạng thái sang `Resolved` (kèm ngày hoàn thành), không xóa lịch sử để tiện đối chiếu.
