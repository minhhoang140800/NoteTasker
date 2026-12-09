# Kiểm thử NoteTasker PWA

Chạy trong môi trường này: `node --test --test-isolation=none tests/*.test.mjs`.
Lệnh `node --test tests/*.test.mjs` cần tạo tiến trình con và có thể bị chặn `spawn EPERM`.

- `parse300.test.mjs`: nhận diện giờ, rằm và ngày so với đơn vị hàng hóa.
- `editing262.test.mjs`: phím Enter trong nội dung và ô nhập task.
- `model.test.mjs`, `weekdays.test.mjs`: XML, lịch lặp và lịch âm.
- `migration.test.mjs`, `transport.test.mjs`: chuyển tài khoản và kết nối.
- `missed.test.mjs`, `push.test.mjs`, `notifications267.test.mjs`, `push-client.test.mjs`: thông báo và Web Push.
- `release240.test.mjs`: hoàn tác xoá và điều hướng.
- `sync-queue300.test.mjs`: mục đồng bộ lỗi không chặn mục khác; xoá đối đầu bản sửa từ máy khác.
- `storage300.test.mjs`: chuyển blob IndexedDB cũ sang từng record và giữ bản cũ.
