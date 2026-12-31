<p align="center"><img src="assets/icon.png" width="128" alt="Lens"></p>
<h1 align="center">Lens</h1>
<p align="center">Quét chữ, lấy mã màu và đo pixel ngay trên màn hình. Xử lý offline 100%.<br>
Grab text, colors and pixel sizes from your screen. 100% offline processing.</p>

<p align="center">
  🌐 <b>Ngôn ngữ / Language:</b> <a href="#tiếng-việt">Tiếng Việt</a> | <a href="#english">English</a>
</p>

<p align="center">
  📥 <b><a href="https://github.com">Tải về phiên bản mới nhất / Download Latest (v1.0.0)</a></b>
</p>

<!-- Ảnh giao diện: chụp thanh công cụ, lưu thành assets/toolbar.png rồi bỏ chú thích dòng dưới -->
<!-- <p align="center"><img src="assets/toolbar.png" alt="Lens toolbar"></p> -->

---

## Tiếng Việt

### Tính năng
- **Quét chữ (OCR):** tiếng Việt, Anh, Trung giản thể; tự copy, giữ bố cục dòng.
- **Ống hút màu:** kính lúp từng pixel, mã HEX, RGB, HSL.
- **Thước đo:** kéo chuột để đo rộng x cao.
- Lịch sử 10 chữ và 10 màu, phím tắt tùy chỉnh, giao diện Việt/Anh.

### Cài đặt & Kiểm tra tệp
1. Tải trực tiếp tệp **[Lens-1.0.0.zip](https://github.com)** (hoặc xem tại mục [Releases](https://github.com)) và giải nén.
2. **Mã kiểm tra toàn vẹn (SHA256):**
   ```text
   1C62C44B80084F918CC9C483A504CE0B79D874C8A265044B3C99DB966B76B426
   ```
   *(Bạn có thể kiểm tra bằng lệnh PowerShell: `Get-FileHash "Lens-1.0.0.zip" -Algorithm SHA256`)*
3. Chạy `LensSetup-1.0.0.exe`. Không cần quyền Admin, không cần cài thêm phần mềm.
4. Nếu Windows SmartScreen cảnh báo: bấm **More info > Run anyway** (app chưa được ký số).

### Cách dùng
Bấm `Ctrl+Shift+L` hoặc icon ở khay, rồi chọn **1** Quét chữ, **2** Màu, **3** Thước. `Esc` để hủy.

### 🛠️ Công cụ trực tuyến miễn phí khác
Khám phá thêm bộ công cụ tiện ích web hoàn toàn miễn phí tại **[Bokkie Tools](https://workers.dev)** — hỗ trợ xử lý nhanh nhiều tác vụ trực tiếp trên trình duyệt mà không cần cài đặt.

---

## English

### Features
- **OCR:** Vietnamese, English, Simplified Chinese; auto-copy, keeps line layout.
- **Color picker:** pixel magnifier with HEX, RGB, HSL.
- **Pixel ruler:** drag to measure width x height.
- History of 10 texts and 10 colors, custom shortcut, Vietnamese/English UI.

### Install & File Verification
1. Download **[Lens-1.0.0.zip](https://github.com)** directly (or visit [Releases](https://github.com)) and extract it.
2. **SHA256 Checksum:**
   ```text
   1C62C44B80084F918CC9C483A504CE0B79D874C8A265044B3C99DB966B76B426
   ```
   *(Verify in PowerShell using: `Get-FileHash "Lens-1.0.0.zip" -Algorithm SHA256`)*
3. Run `LensSetup-1.0.0.exe`. No admin rights or extra software needed.
4. If Windows SmartScreen warns: click **More info > Run anyway** (the app is not code-signed).

### Usage
Press `Ctrl+Shift+L` or click the tray icon, then choose **1** OCR, **2** Color, **3** Ruler. `Esc` cancels.

### 🛠️ More Free Online Tools
Explore more free web utilities at **[Bokkie Tools](https://workers.dev)** — fast, browser-based tools with no installation required.

---

## Build từ mã nguồn / Build from source
1. Cài Tesseract 5 (64-bit) / Install Tesseract 5 (64-bit).
2. Chép `links.example.txt` thành `links.txt` / Copy `links.example.txt` to `links.txt`.
3. Chạy / Run `build.bat`.
4. Mở / Open `Lens.iss` bằng Inno Setup 6, bấm / press `Ctrl+F9`.

## Giấy phép / License
[MIT](LICENSE) · [Thành phần bên thứ ba / Third-party](THIRD_PARTY_NOTICES.md) · [Quyền riêng tư / Privacy](PRIVACY.md) · [Changelog](CHANGELOG.md)
