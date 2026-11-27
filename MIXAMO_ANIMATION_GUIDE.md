# Hướng Dẫn Tải, Cắt & Gắn Animation 3D Từ Mixamo Cho Game Đối Kháng

Một lỗi rất phổ biến của người mới làm game đối kháng 3D bằng Mixamo là **đòn đánh bị chậm rì, nhân vật tự trượt khỏi trục 2.5D và đánh không có lực**. Hướng dẫn này chỉ bạn đúng quy trình 5 bước để biến animation Mixamo miễn phí thành đòn đánh sắc nét, nhanh và dứt khoát.

---

## Bước 1: Chọn Model & Tải Đúng Từ Khóa Trên Mixamo (`mixamo.com`)

### A. Animation Chung (Dùng cho tất cả 4 nhân vật)
| State trong `BaseFighter.controller` | Từ khóa tìm trên Mixamo | Tích chọn **In Place**? |
| :--- | :--- | :---: |
| `Idle` | `Fighting Idle` / `Boxing Idle` / `Sword And Shield Idle` | Có (Loop) |
| `Move` | `Walking` / `Fight Idle Walk` / `Standing Run Forward` | **BẮT BUỘC CÓ** |
| `Jump` | `Jumping` / `Jump` | **BẮT BUỘC CÓ** |
| `Block` | `Center Block` / `Standing Block Idle` | Có |
| `Hit` | `Head Hit` / `Rib Hit` / `Stomach Hit` | Có |
| `Knockdown` | `Knocked Down` / `Falling Back Death` | Có |
| `KO` | `Dying Backwards` / `Knocked Out` | Có |

### B. Gợi Ý 3 Chiêu Cho 4 Nhân Vật Mẫu
1. **Chiến Binh (Võ sĩ):**
   - `Skill1` (*Đấm Nhanh*): `Jab Cross` hoặc `Punching`
   - `Skill2` (*Đá Xoay Phá Đỡ*): `Roundhouse Kick` hoặc `Martelo 2`
   - `Skill3` (*Hỏa Quyền Lao Tới*): `Hook Punch` hoặc `Flying Knee Punch Combo`
2. **Kiếm Sĩ (Blademaster):**
   - `Skill1` (*Chém Ngang*): `Sword And Shield Slash`
   - `Skill2` (*Bổ Kiếm Phá Giáp*): `Great Sword Slash` (đòn bổ từ trên xuống)
   - `Skill3` (*Kiếm Khí*): `Standing 2H Magic Attack 01` hoặc `Sword Slash` (kèm Projectile)
3. **Sát Thủ (Assassin):**
   - `Skill1` (*Liên Hoàn Cước*): `Quad Punch` hoặc `Low Kick`
   - `Skill2` (*Đá Móc Hất Tung*): `Hurricane Kick` hoặc `Mma Kick`
   - `Skill3` (*Ảnh Sát*): `Drop Kick` hoặc `Flying Kick`
4. **Khổng Lồ (Titan):**
   - `Skill1` (*Chưởng Đẩy Lùi*): `Mutant Swiping`
   - `Skill2` (*Đập Đất*): `Mutant Jump Attack` hoặc `Standing Melee Attack Downward`
   - `Skill3` (*Động Đất Hủy Diệt*): `Mutant Punch` (hoặc `Roar` + Slam)

---

## Bước 2: Thông Số Export Chuẩn Khi Bấm Download Trên Mixamo
- **Với Model nhân vật chính (tải 1 lần/nhân vật ở T-Pose):**
  - Format: **`FBX for Unity (.fbx)`**
  - Pose: **`T-Pose`**
- **Với từng file Animation:**
  - Format: **`FBX for Unity (.fbx)`**
  - Skin: **`Without Skin`** (file siêu nhẹ, chỉ vài trăm KB!)
  - Frames per Second: **`60`** (khớp hoàn hảo với `FixedUpdate` 60FPS của game!)
  - Keyframe Reduction: **`None`**

---

## Bước 3: Cấu Hình Import Trong Unity (Cực Kỳ Quan Trọng!)

Sau khi kéo file `.fbx` vào `Assets/_Project/Art/Characters/` và `Assets/_Project/Art/Animations/`:

1. **Cho Model nhân vật:**
   - Chọn file model → Inspector → Tab **`Rig`** → Animation Type = **`Humanoid`** → Avatar Definition = **`Create From This Model`** → Bấm **Apply**.
   - Kéo model vào Scene, gắn `Animator` (tắt **`Apply Root Motion = false`**), rồi kéo ngược vào `Assets/_Project/Prefabs/` để thành **Model Prefab** gắn vào `CharacterDataSO.modelPrefab`.
2. **Cho TẤT CẢ file Animation:**
   - Chọn file animation → Tab **`Rig`** → Animation Type = **`Humanoid`** → Avatar Definition = **`Copy From Other Avatar`** (chọn Avatar của model) hoặc `Create From This Model` → **Apply**.
   - Chuyển sang Tab **`Animation`**:
     - Với `Idle`, `Move`, `Block`: Tích **`Loop Time = true`**.
     - Với `Skill1`, `Skill2`, `Skill3`, `Hit`, `Knockdown`, `KO`: Bỏ tích `Loop Time`.
     - **Chống trôi trục 2.5D (Bắt buộc cho mọi clip):**
       - `Root Transform Rotation` → Tích **Bake Into Pose** (`Based Upon: Original`).
       - `Root Transform Position (Y)` → Tích **Bake Into Pose** (`Based Upon: Feet`).
       - `Root Transform Position (XZ)` → Tích **Bake Into Pose** (`Based Upon: Center of Mass`).

---

## Bước 4: Bí Quyết Cắt Animation ("Fighting Game Trim Trick")

Animation võ thuật gốc của Mixamo thường có **15–25 frame lấy đà thừa** ở đầu clip khiến bấm nút xong phải chờ gần nửa giây nhân vật mới đấm! Hãy sửa trực tiếp trong Tab **`Animation`** của Unity:

1. Kéo thanh Preview bên dưới để tìm đúng thời điểm nhân vật bắt đầu vung tay/chân ra (bỏ phần đứng nhún thừa ở đầu) → đặt **`Start`** tại frame đó.
2. Kéo tiếp đến lúc nhân vật thu tay về xong → đặt **`End`** tại frame đó.
3. **Tính toán khớp Frame Data với `MoveDataSO`:**
   - Ví dụ bạn muốn `Skill1` ra đòn trong **6 frame Startup + 4 frame Active + 10 frame Recovery = 20 frames (0.33 giây)**.
   - Nhìn vào khung Preview: thời điểm nắm đấm duỗi thẳng nhất nằm ở **frame 12** của clip (tức gấp đôi 6 frame bạn muốn).
   - Cách xử lý: hoặc cắt bớt `Start` thêm 4–6 frame, hoặc chỉnh **Speed** của State `Skill1` trong `BaseFighter.controller` lên **`1.5` – `1.8`** để cú đấm tung ra sắc lẹm!
4. Bật **Play** trong Scene Greybox, mở cửa sổ **Scene View** (bật nút **Gizmos**), bấm chiêu và xem **khối Hitbox màu đỏ** nháy lên có trùng đúng lúc nắm đấm/lưỡi kiếm vung tới điểm xa nhất không → chỉnh lại `startupFrames` hoặc `hitboxOffset` trong `MoveDataSO` ngay lập tức mà không cần sửa code!

---

## Bước 5: Gắn Animation Cho Từng Nhân Vật Trong 30 Giây

Bạn **KHÔNG cần tạo Animator Controller mới** cho từng nhân vật:
1. Mở `Assets/_Project/Art/Animations/BaseFighter.controller` (đã được tạo sẵn từ menu `Tools → Fighting Game 3D → 1. Tạo BaseFighter Animator Controller`).
2. Gắn một bộ clip gốc bất kỳ (VD: bộ clip của Chiến Binh) vào 10 State của `BaseFighter.controller`.
3. Với mỗi nhân vật khác (Kiếm Sĩ, Sát Thủ, Khổng Lồ), chọn file **`AOC_<TenNhanVat>.overrideController`** đã tạo sẵn trong `Assets/_Project/Art/Animations/`.
4. Trong Inspector của Override Controller, kéo thả 3 clip `Skill1`, `Skill2`, `Skill3` (và `Idle` nếu muốn) riêng của nhân vật đó vào cột bên phải → **Xong!** Khi vào trận, `FighterController` sẽ tự động nạp `modelPrefab` và `animatorOverride` tương ứng.
