# Hướng Dẫn Khởi Chạy Starter Kit Game Đối Kháng 3D Trong Unity (Tuần 1–2)

Bộ mã nguồn trong thư mục `Assets/_Project/Scripts/` được thiết kế sẵn cho **Solo Dev | Unity 3D (Mặt phẳng 2.5D) | Local 1v1 | 3 Chiêu/Nhân vật (Chiêu 3 dùng Cooldown)**.

---

## Bước 1: Tạo Project Unity & Chép Mã Nguồn
1. Mở **Unity Hub** → Tạo project mới bằng template **3D (URP)** (Unity 6 LTS hoặc Unity 2022.3 LTS).
2. Chép toàn bộ thư mục `Assets/_Project` vào bên trong thư mục `Assets/` của project Unity bạn vừa tạo.
3. Chỉnh **Fixed Timestep = 60 FPS**:
   - Vào `Edit → Project Settings → Time` → Đặt **Fixed Timestep = `0.0166667`**.
4. Tạo 1 Layer tên là **`Hurtbox`** (`Project Settings → Tags and Layers`).

---

## Bước 2: Tạo Dữ Liệu 3 Chiêu & 1 Nhân Vật Mẫu (ScriptableObject)
Trong cửa sổ **Project** của Unity, chuột phải vào `Assets/_Project/Data/`:

1. Tạo **3 MoveDataSO** (`Create → FightingGame → Move Data`):
   - `Move_Skill1_Light`: `startupFrames = 6`, `activeFrames = 4`, `recoveryFrames = 10`, `damage = 8`, `hitstopFrames = 4`, `canCancelOnHit = true`, `cooldownSeconds = 0`, `animatorStateName = "Skill1"`.
   - `Move_Skill2_Heavy`: `startupFrames = 14`, `activeFrames = 5`, `recoveryFrames = 16`, `damage = 18`, `breaksGuard = true`, `hitstopFrames = 8`, `knockbackOnHit = (7, 2)`, `cooldownSeconds = 0`, `animatorStateName = "Skill2"`.
   - `Move_Skill3_Special`: `startupFrames = 12`, `activeFrames = 6`, `recoveryFrames = 18`, `damage = 28`, `causesKnockdown = true`, `hitstopFrames = 12`, `cooldownSeconds = 6`, `animatorStateName = "Skill3"`.
2. Tạo **1 CharacterDataSO** (`Create → FightingGame → Character Data`):
   - Đặt tên `Char_Warrior`, kéo 3 file `MoveDataSO` ở trên vào 3 ô `Skill 1 Light`, `Skill 2 Heavy`, `Skill 3 Special`.

---

## Bước 3: Dựng Scene Greybox 1v1 Trong 5 Phút
1. Tạo sàn đấu: `3D Object → Plane` tại `(0, 0, 0)`, scale `(3, 1, 1)`.
2. Tạo Empty Object tên **`GameManagers`**:
   - Gắn `HitstopManager` và `MatchManager`.
3. Tạo **Player 1** (Empty Object tại `(-3, 0, 0)`):
   - Gắn `FighterInput` (chọn `Player Slot = Player 1`) và `FighterController` (kéo `Char_Warrior` vào `Character Data`, đặt `Hurtbox Layer = Hurtbox`).
   - Tạo object con tên **`Visual`** (đặt 1 hình `Capsule` 3D bên trong ở `(0, 1, 0)` để test Greybox; gán `Visual` vào ô `Visual Root` của `FighterController`).
   - Tạo object con tên **`Hurtbox`** (Layer = `Hurtbox`), gắn `BoxCollider` (`Is Trigger = true`, Center `(0, 1, 0)`, Size `(0.9, 1.8, 0.9)`) và script `Hurtbox`.
4. Nhân đôi **Player 1** (`Ctrl+D`) thành **Player 2** tại `(3, 0, 0)`:
   - Đổi `FighterInput → Player Slot = Player 2`.
   - Đổi màu Material của Capsule P2 để phân biệt với P1.
5. Gán `Player 1` và `Player 2` vào `MatchManager` và gắn `Camera25DFollow` lên `Main Camera` (kéo P1 & P2 vào `Target 1` và `Target 2`).

---

## Bước 4: Bấm Play & Test Ngay!
- **Player 1:** `A / D` (di chuyển), `W` (nhảy), `S` (đỡ), `F` (Chiêu 1 — nhanh, nối combo được), `G` (Chiêu 2 — mạnh, phá đỡ), `H` (Chiêu 3 — tuyệt chiêu hồi 6 giây).
- **Player 2:** `← / →` (di chuyển), `↑` (nhảy), `↓` (đỡ), `J` (Chiêu 1), `K` (Chiêu 2), `L` (Chiêu 3).
- Bật chế độ **Gizmos** trong cửa sổ Scene để nhìn thấy **Pushbox (khung vàng)** và **Hitbox (khối đỏ)** nháy lên chuẩn từng frame khi bạn bấm chiêu!

---

## Bước Tiếp Theo (Thay Capsule Bằng Model 3D Mixamo)
1. Tải 1 nhân vật + các animation `Idle`, `Walk`, `Jump`, `Block`, `Hit`, `Knockdown`, `KO`, và 3 đòn đánh từ **Mixamo** (tích **In Place**, chọn Rig = **Humanoid**).
2. Tạo 1 `BaseFighter.controller` có đúng các State tên: `Idle`, `Move`, `Jump`, `Block`, `Hit`, `Knockdown`, `KO`, `Skill1`, `Skill2`, `Skill3`.
3. Đặt model 3D vào bên trong `Visual`, kéo `Animator` vào `FighterController` — hệ thống sẽ tự động chạy animation khớp với Frame Data của từng chiêu!
