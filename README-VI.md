# NoteTasker - project và mã nguồn 3.0.1

Gói xuất ngày 09/12/2026. Bao gồm ứng dụng Windows 3.0.1, PWA iOS/web 3.0.0, mã máy chủ Web Push, SQL, kiểm thử và hai WAV dùng trong app.

## Phiên bản trong gói
- Windows: 3.0.1 (bản đang phát hành trên máy chủ cập nhật).
- PWA iPhone/web: 3.0.0 (bản đang chạy trên site; 3.0.1 chỉ sửa phía Windows nên PWA giữ 3.0.0).
- Máy chủ nhắc Web Push: bản triển khai cùng 3.0.0.

## Thành phần
- `NoteTasker/`: mã C# Windows Forms, script build, icon, âm thanh, SQL đồng bộ và các kiểm thử.
- `NoteTasker-PWA/dist/`: toàn bộ ứng dụng web, service worker, manifest và icon. Chạy không cần bước build JavaScript.
- `NoteTasker-PWA/supabase/`: Edge Function, lịch nhắc máy chủ, Web Push và SQL cấu hình.
- `NoteTasker-PWA/tests/`: dữ liệu mẫu và kiểm thử JavaScript.
- `Windows/NoteTasker-v3.0.1-Windows.zip`: bản chạy 3.0.1 (`NoteTasker.exe`), file cập nhật một lần `Cap-nhat-NoteTasker.exe`, hướng dẫn và ghi chú thay đổi.
- `checksums.sha256`: đối chiếu toàn bộ file trong gói.

## Build Windows
Trên Windows có .NET Framework 4.8 (dùng `csc.exe` có sẵn của Framework):
```powershell
cd NoteTasker
.\build.ps1
.\NoteTasker.exe
```
Từ 3.0, script tạo hai file:
- `NoteTasker.exe`: bản dùng, không chứa kiểm thử.
- `NoteTasker.Tests.exe`: cùng mã app cộng bộ kiểm thử.

Hai WAV ở `sounds/` được nhúng vào EXE. Chạy kiểm thử với dữ liệu mẫu trong thư mục riêng:
```powershell
.\NoteTasker.Tests.exe --self-test "$env:TEMP\notetasker-tests.txt"
```

## Chạy web/PWA và kiểm thử
Cài Node.js và pnpm, rồi:
```powershell
cd NoteTasker-PWA
pnpm install --frozen-lockfile
node preview.mjs
```
Mở địa chỉ localhost do trình chạy in ra. Chạy `node --test tests/*.test.mjs` để kiểm thử.
Đưa nội dung `dist/` lên máy chủ HTTPS để chạy PWA. `.openai/hosting.json` giữ định danh hosting hiện tại; khi dựng một site mới, thay cấu hình hosting tương ứng.

## Đồng bộ và thông báo nền
Dùng `NoteTasker/THIET-LAP-SUPABASE.sql`, rồi đọc `NoteTasker-PWA/WEBPUSH.md` cùng SQL trong `supabase/` để thiết lập máy chủ mới. Cấu hình hiện tại trỏ dự án Singapore đang sử dụng. Publishable key trong mã là khóa công khai.
Tạo bundle máy chủ bằng `python bundle-push.py` từ `NoteTasker-PWA/`. Chỉ chạy SQL và triển khai lên dự án bạn chủ động chọn; build và kiểm thử thông thường không yêu cầu đổi máy chủ.

## Dữ liệu và khóa
Gói không chứa notes.xml, ảnh cá nhân, phiên đăng nhập, mật khẩu, khóa quản trị Supabase, khóa VAPID riêng hoặc khóa ký bản cập nhật. Muốn tự phát hành bản cập nhật có chữ ký cần khóa ký riêng; không thể ký tiếp chỉ từ gói mã nguồn này.
Quy trình phát hành: `NoteTasker/RELEASE-PROCEDURE.md`. Các README trong từng project có thể mô tả phiên bản cũ hơn; file này mô tả bản xuất 3.0.1.
