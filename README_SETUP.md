# Hướng Dẫn Khởi Chạy Starter Kit Game Đối Kháng 3D Trong Unity

Bộ mã nguồn trong `Assets/_Project/Scripts/` được thiết kế trọn gói cho **Solo Dev | Unity 3D (Mặt phẳng 2.5D) | Local 1v1 | 3 Chiêu/Nhân vật (Chiêu 3 dùng Cooldown)**, kèm **Editor 1-Click**, **Chọn Nhân Vật 1v1**, **Training Mode** và **Hướng dẫn Mixamo**.

---

## Cách Nhanh Nhất: Chạy Ngay Bản Greybox 1v1 Trong 2 Phút (1-Click)

1. Mở **Unity Hub** → Tạo project mới bằng template **3D (URP)** (Unity 6 LTS hoặc Unity 2022.3 LTS).
2. Chép toàn bộ thư mục `Assets/_Project` vào bên trong thư mục `Assets/` của project Unity.
3. Trên thanh menu trên cùng của Unity, bấm lần lượt:
   - **`Tools → Fighting Game 3D → 1. Tạo BaseFighter Animator Controller`**
   - **`Tools → Fighting Game 3D → 2. Tạo 4 Nhân Vật Mẫu (12 MoveDataSO)`**
   - **`Tools → Fighting Game 3D → 3. Dựng Nhanh Scene Greybox 1v1 (Chơi Ngay)`**
4. Bấm nút **Play** (▶) và đánh thử luôn với bạn bè trên 1 bàn phím!
   - **Player 1 (Xanh):** `A / D` (di chuyển), `W` (nhảy), `S` (đỡ), `F` (Chiêu 1 — nhanh, nối combo), `G` (Chiêu 2 — mạnh, phá đỡ), `H` (Chiêu 3 — tuyệt chiêu Cooldown).
   - **Player 2 (Đỏ):** `← / →` (di chuyển), `↑` (nhảy), `↓` (đỡ), `J` (Chiêu 1), `K` (Chiêu 2), `L` (Chiêu 3).
   - **Tạm dừng:** `ESC`.
   - **Debug Hitbox:** Mở cửa sổ **Scene** và bật nút **Gizmos** để nhìn khung Pushbox (vàng) và Hitbox (đỏ) bật đúng từng frame.

---

## Kết Nối Đủ 3 Scene Thành Game Hoàn Chỉnh

Vào `File → Build Settings` (hoặc `Build Profiles` trên Unity 6) và thêm đúng 3 Scene theo tên:

1. **`01_MainMenu`**
   - Tạo Canvas với 3 nút: `Local 1v1`, `Training Mode`, `Thoát`.
   - Gắn script `MainMenuController` và kéo 3 nút vào Inspector.
2. **`02_CharacterSelect`**
   - Đặt 2 Empty Object làm bệ xoay 3D Preview (`P1_PreviewMount`, `P2_PreviewMount`).
   - Tạo UI hiển thị Tên, Mô tả, 3 Chiêu thức và Trạng thái `READY!` cho P1 & P2.
   - Gắn `CharacterSelectController`, kéo 4 file `Char_*.asset` trong `Assets/_Project/Data/Characters/` vào mảng **`Roster`**.
   - P1 chọn bằng `A/D` + `F` để chốt; P2 chọn bằng `←/→` + `J` để chốt → tự chuyển sang sàn đấu!
3. **`03_BattleArena`**
   - Dùng chính Scene vừa tạo ở bước 1-Click, lưu lại thành `Assets/_Project/Scenes/03_BattleArena.unity`.
   - Tạo Canvas gắn `BattleHUD` (kéo `MatchManager`, thanh máu 2 lớp, Cooldown Chiêu 3, Timer, Banner, nút Rematch) và `PauseMenuController` (menu tạm dừng khi bấm `ESC`).
   - `MatchManager` sẽ tự động đọc nhân vật P1/P2 đã chọn từ `GameSessionData` (và tự bật hồi máu nếu vào từ `Training Mode`).

---

## Thay Greybox Bằng Model 3D & Animation Mixamo
Xem hướng dẫn từng bước (kèm danh sách từ khóa cho cả 4 nhân vật và mẹo cắt frame cho cú đấm ra nhanh) tại file **[MIXAMO_ANIMATION_GUIDE.md](./MIXAMO_ANIMATION_GUIDE.md)**.
