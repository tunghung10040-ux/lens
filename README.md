<p align="center"><img src="assets/icon.png" width="128" alt="Lens"></p>
<h1 align="center">Lens</h1>
<p align="center">Quét chữ, lấy mã màu và đo pixel ngay trên màn hình. Xử lý offline 100%.<br>
Grab text, colors and pixel sizes from your screen. 100% offline processing.</p>
<p align="center"><a href="https://github.com/tunghung10040-ux/lens/releases/latest"><b>Tải về / Download</b></a></p>

<!-- Ảnh giao diện: chụp thanh công cụ, lưu thành assets/toolbar.png rồi bỏ chú thích dòng dưới -->
<!-- <p align="center"><img src="assets/toolbar.png" alt="Lens toolbar"></p> -->

## Tiếng Việt
### Tính năng
- **Quét chữ (OCR):** tiếng Việt, Anh, Trung giản thể; tự copy, giữ bố cục dòng.
- **Ống hút màu:** kính lúp từng pixel, mã HEX, RGB, HSL.
- **Thước đo:** kéo chuột để đo rộng x cao.
- Lịch sử 10 chữ và 10 màu, phím tắt tùy chỉnh, giao diện Việt/Anh.

### Cài đặt
1. Tải file zip ở mục [Releases](https://github.com/tunghung10040-ux/lens/releases/latest) và giải nén.
2. Chạy `LensSetup-1.0.0.exe`. Không cần quyền Admin, không cần cài thêm phần mềm.
3. Nếu Windows SmartScreen cảnh báo: bấm **More info > Run anyway** (app chưa được ký số).

### Cách dùng
Bấm `Ctrl+Shift+L` hoặc icon ở khay, rồi chọn **1** Quét chữ, **2** Màu, **3** Thước. `Esc` để hủy.

## English
### Features
- **OCR:** Vietnamese, English, Simplified Chinese; auto-copy, keeps line layout.
- **Color picker:** pixel magnifier with HEX, RGB, HSL.
- **Pixel ruler:** drag to measure width x height.
- History of 10 texts and 10 colors, custom shortcut, Vietnamese/English UI.

### Install
1. Download the zip from [Releases](https://github.com/tunghung10040-ux/lens/releases/latest) and extract it.
2. Run `LensSetup-1.0.0.exe`. No admin rights or extra software needed.
3. If Windows SmartScreen warns: click **More info > Run anyway** (the app is not code-signed).

### Usage
Press `Ctrl+Shift+L` or click the tray icon, then choose **1** OCR, **2** Color, **3** Ruler. `Esc` cancels.

## Build từ mã nguồn / Build from source
1. Cài Tesseract 5 (64-bit) / Install Tesseract 5 (64-bit).
2. Chép `links.example.txt` thành `links.txt` / Copy `links.example.txt` to `links.txt`.
3. Chạy / Run `build.bat`.
4. Mở / Open `Lens.iss` bằng Inno Setup 6, bấm / press `Ctrl+F9`.

## Giấy phép / License
[MIT](LICENSE) · [Thành phần bên thứ ba / Third-party](THIRD_PARTY_NOTICES.md) · [Quyền riêng tư / Privacy](PRIVACY.md) · [Changelog](CHANGELOG.md)
