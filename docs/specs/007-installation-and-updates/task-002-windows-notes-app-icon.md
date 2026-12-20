# Icon Notes cho Windows

## Phạm vi

Tạo icon ghi chú nền vàng ấm, giấy màu ngà gập góc và hai nét chữ. Thay nội dung các file trong thư mục `Assets` sẵn có để dùng lại đường dẫn cửa sổ, file thực thi và manifest. Bản gốc trong [assets](../../../assets/notes-icon.png) dùng chung cho hai nền tảng.

## Phụ thuộc

WinUI và đường đóng gói Windows hiện có. [Dự án Windows](../../../clients/windows/Notes/Notes.csproj) · [Manifest](../../../clients/windows/Notes/Package.appxmanifest)

## Tiêu chí nghiệm thu

- [x] Có PNG gốc nền trong suốt và ICO chứa bảy cỡ từ 16 đến 256 px.
- [x] Đường dẫn logo trong manifest khớp tài nguyên Windows có trong dự án.
- [x] Bản Windows x64 self-contained build được và cửa sổ hiển thị icon mới từ đường dẫn `Assets/AppIcon.ico` hiện có. Đã kiểm tra với kho thử riêng ngày 01/12/2026. [Ảnh kiểm tra](../../../target/notes-icon-inplace/icon-preview.png)

## Prompt tạo ảnh

Dùng công cụ ImageGen tích hợp với nền trong suốt.

> Use case: logo-brand. Create a production desktop app icon for an original notes app. Center one large rounded-square tile on a genuinely transparent square canvas. The tile should occupy about 88% of the canvas. Use a saturated warm marigold yellow tile. Inside it, use a single bold ivory sheet of paper with one distinctive folded top-right corner and just two short charcoal horizontal strokes. Clean, nearly flat vector-like geometry, smooth edges, high contrast, bold enough to read at 16 px. Restrained tonal shading only if useful. The yellow is the tile behind the sheet. No colored header strip across a white square, no stack, no rings, no text, no letters, no trademarks, no grid or scenery. Make it a distinctive icon for Notes, with the warm approachable feel of a classic notepad app.

[Đặc tả · AC-02](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
