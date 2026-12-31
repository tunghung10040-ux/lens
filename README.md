
# Lens

**Quét chữ, lấy mã màu và đo pixel ngay trên màn hình, xử lý hoàn toàn trên máy tính của bạn.**  
*Grab text, colors and pixel sizes right from your screen, processed 100% locally on your computer.*

🌐 **Ngôn ngữ / Language:** [Tiếng Việt](#tiếng-việt) | [English](#english)

📥 **[Tải về phiên bản mới nhất / Download Latest](https://github.com/tunghung10040-ux/lens/releases/latest)** (20,6 MB)

<!-- Kéo thả ảnh giao diện vào đây khi soạn README trên GitHub / Drag your screenshot here -->
<img width="800" height="340" alt="lens" src="https://github.com/user-attachments/assets/c0d7293b-7611-4f5c-a518-20454d6126b4" />

---

## Tiếng Việt

### Giới thiệu
Lens là công cụ nhỏ chạy ở khay hệ thống. Bấm một phím tắt, thanh công cụ hiện ra để bạn quét chữ từ ảnh, PDF khóa copy, video hay cửa sổ phần mềm, lấy mã màu hoặc đo kích thước. Ảnh và chữ được xử lý offline trên máy tính Windows 10/11 (64-bit).

### Tính năng nổi bật
* **Quét chữ (OCR):** Tiếng Việt, Anh, Trung giản thể; tự copy và giữ bố cục dòng.
* **Ống hút màu:** Kính lúp soi từng pixel, mã HEX, RGB, HSL.
* **Thước đo:** Kéo chuột để đo chiều rộng x chiều cao.
* **Xử lý tài liệu khó:** Lọc watermark mờ và bỏ mộc đỏ.
* **Tiện ích:** Lịch sử 10 chữ và 10 màu, đổi phím tắt, khởi động cùng Windows.
* **Giao diện & Ngôn ngữ:** Giao diện tối, Tiếng Việt và Tiếng Anh.

### Hướng dẫn sử dụng
1. **Cài đặt:** Giải nén tệp `Lens-1.0.0.zip` và chạy `LensSetup-1.0.0.exe` (không cần quyền Admin). Nếu Windows SmartScreen hiện cảnh báo, bấm **More info** -> **Run anyway**.
2. **Mở Lens:** Bấm `Ctrl+Shift+L` hoặc icon Lens ở khay hệ thống *(có thể nằm trong mũi tên `^`)*.
3. **Chọn chế độ:** `1` Quét chữ, `2` Màu, `3` Thước. Nhấn `Esc` để hủy.
4. **Lấy kết quả:**
   * Quét chữ: khoanh vùng, thả chuột, rồi dán bằng `Ctrl+V`.
   * Màu: click để copy HEX, phím `R` copy RGB, phím `H` copy HSL, phím mũi tên nhích từng pixel.
   * Thước: kéo để đo, thả ra là kích thước được copy.
5. **Cài đặt thêm:** Chuột phải vào icon ở khay để xem lịch sử, đổi phím tắt, bật/tắt bộ lọc, cập nhật và góp ý.

### Lưu ý & Câu hỏi thường gặp
* **Quyền riêng tư:** Ảnh màn hình và chữ quét được không tải lên mạng. Lens chỉ kết nối mạng để kiểm tra cập nhật và khi bạn bấm gửi góp ý. Xem [PRIVACY.md](PRIVACY.md).
* **Có cần cài Tesseract không?** Không, bộ cài đã kèm sẵn.
* **Đọc sai chữ?** OCR có thể sai dấu, nhất là chữ nhỏ, mờ hoặc đè lên hình. Hãy phóng to tài liệu, khoanh sát vùng chữ và kiểm tra lại nội dung quan trọng.
* **Mất chữ màu nhạt?** Tắt **Lọc watermark** trong menu khay.
* **Chữ viết tay:** Lens không được thiết kế để đọc chữ viết tay.
* **Phím tắt không hoạt động?** Đổi trong menu khay -> **Cài đặt phím tắt**.

### 🛠️ Công cụ trực tuyến miễn phí khác
Khám phá thêm bộ công cụ tiện ích web hoàn toàn miễn phí tại **[Bokkie Tools](https://tools.bokkie.workers.dev/#/)** — hỗ trợ xử lý nhanh nhiều tác vụ trực tiếp trên trình duyệt mà không cần cài đặt.

### Ghi công & Bản quyền
Phát triển bởi **Bokkie** theo giấy phép [MIT License](LICENSE). Nhận diện chữ bằng **Tesseract OCR** (Apache-2.0). Xem [thành phần bên thứ ba](THIRD_PARTY_NOTICES.md).

---

## English

### Overview
Lens is a small system tray tool. Press one shortcut and a toolbar appears, letting you copy text from images, copy-protected PDFs, videos or app windows, pick colors, or measure sizes. Screenshots and text are processed offline on Windows 10/11 (64-bit).

### Key Features
* **OCR:** Vietnamese, English and Simplified Chinese; auto-copy with line layout preserved.
* **Color picker:** Pixel magnifier with HEX, RGB and HSL.
* **Pixel ruler:** Drag to measure width x height.
* **Difficult documents:** Faint watermark filter and red stamp removal.
* **Handy extras:** History of 10 texts and 10 colors, custom shortcut, start with Windows.
* **UI & Languages:** Dark theme, Vietnamese and English.

### How to Use
1. **Install:** Extract `Lens-1.0.0.zip` and run `LensSetup-1.0.0.exe` (no Admin rights required). If Windows SmartScreen warns you, click **More info** -> **Run anyway**.
2. **Open Lens:** Press `Ctrl+Shift+L` or click the Lens tray icon *(it may be under the `^` arrow)*.
3. **Pick a mode:** `1` OCR, `2` Color, `3` Ruler. Press `Esc` to cancel.
4. **Get the result:**
   * OCR: drag over the area, release, then paste with `Ctrl+V`.
   * Color: click to copy HEX, `R` copies RGB, `H` copies HSL, arrow keys nudge one pixel.
   * Ruler: drag to measure; the size is copied on release.
5. **More options:** Right-click the tray icon for history, shortcut, filters, updates and feedback.

### Notes & FAQ
* **Privacy:** Screenshots and recognized text are never uploaded. Lens only goes online to check for updates and when you send feedback. See [PRIVACY.md](PRIVACY.md).
* **Do I need to install Tesseract?** No, it is bundled.
* **Wrong text?** OCR can misread diacritics, especially on small, faint or busy backgrounds. Zoom in, select closely around the text, and check important content.
* **Light text missing?** Turn off the **watermark filter** in the tray menu.
* **Handwriting:** Lens is not designed to read handwriting.
* **Shortcut not working?** Change it from the tray menu -> **Shortcut settings**.

### 🛠️ More Free Online Tools
Explore more free web utilities at **[Bokkie Tools](https://tools.bokkie.workers.dev/#/)** — fast, browser-based tools with no installation required.

### Credits & License
Developed by **Bokkie** under the [MIT License](LICENSE). Text recognition by **Tesseract OCR** (Apache-2.0). See [third-party notices](THIRD_PARTY_NOTICES.md).
