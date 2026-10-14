# TASK-V4-12 — Giảm dung lượng tải tĩnh: model 3D, nền trang, cache dài hạn

| Mục | Giá trị |
|---|---|
| Giai đoạn | 2 |
| Phụ thuộc | V4-07 (thư mục `public/audio/tts/` đã có) |
| Effort | M |
| Xử lý | P2 |
| Skill | `react-performance`, `e2e-testing` |

## 1. Mục tiêu (kiểm được)
1. Model Nàng Tấm bản mới `nangtam.v2.glb` nhỏ hơn rõ rệt (mục tiêu ≤ 1,5 MB, hiện 4,04 MB), **giữ nguyên**: toàn bộ shape key khẩu hình, clip `Hello` và `No`, hình dáng, màu. Chủ dự án **duyệt bằng mắt** trước khi dùng.
2. Nền trang `new-bg-texture.svg` (2,25 MB, thực chất là 1 ảnh raster nhúng + metadata) ⇒ `bg-texture-v2.webp` (mục tiêu ≤ 250 KB), chủ dự án duyệt bằng mắt.
3. Xoá `public/images/bg-texture.png` (597 KB, không còn file nào dùng).
4. `/models/*`, `/images/*`, `/audio/*` có `Cache-Control: public, max-age=2592000` (30 ngày). Quy tắc: **đổi nội dung file = đổi tên file** (thêm `.v2`, `.v3`…).

## 2. Hiện trạng (đã xác minh 15/10)
- `frontend/public` 9,5 MB. File lớn: `models/nangtam.glb` 4.038.296 B; `images/new-bg-texture.svg` 2.248.637 B (1 thẻ `<image>`, có khối `c2pa` metadata); `images/bg-texture.png` 596.996 B; `placeholder-product.png` 454.870 B (chỉ trang admin, khi ảnh lỗi — không đụng); `images/chat/chat-bg-light.webp` 300 KB, `chat-bg-dark.webp` 219 KB (không đụng).
- `new-bg-texture.svg` dùng ở `src/components/AppBackground.tsx:25` và `src/components/site/BrandLoader.tsx:70`.
- `bg-texture.png`: `grep -rn "bg-texture.png" src` ⇒ không có.
- Model: `src/lib/defaultModel.ts` ⇒ `NEXT_PUBLIC_DEFAULT_MODEL_URL` || `NEXT_PUBLIC_AVATAR_MODEL_URL` || `'/models/nangtam.glb'`. Seeder `DatabaseSeeder.cs:243` đặt model Nàng Tấm = `/models/nangtam.glb`; admin có thể đã upload model lên R2 (`ModelsController`) ⇒ **chưa biết chắc** production tải model từ đâu ⇒ Bước 0.
- `AvatarRenderer` tải bằng `useGLTF(url, true)` (drei: bật Draco; drei mặc định cũng bật giải nén Meshopt) ⇒ file nén Meshopt + ảnh WebP (`EXT_texture_webp`) đọc được không cần thêm thư viện.
- `frontend/public/_headers`: chỉ có `/manifest.json` và `/_next/static/*`.

## 3. Phạm vi file
`frontend/public/models/nangtam.v2.glb` (TẠO), `frontend/public/images/bg-texture-v2.webp` (TẠO), xoá `frontend/public/images/bg-texture.png`, `frontend/src/lib/defaultModel.ts`, `frontend/src/components/AppBackground.tsx`, `frontend/src/components/site/BrandLoader.tsx`, `frontend/public/_headers`, `docs/v4/PROGRESS.md`. **Giữ** `nangtam.glb` và `new-bg-texture.svg` cũ trong commit này (người đang có trang cũ trong bộ nhớ đệm vẫn tải được); xoá ở task dọn sau ≥ 30 ngày (ghi vào FINDINGS).

## 4. Các bước
0. **Bước 0 — chuẩn bị + báo cáo (DỪNG chờ duyệt)**. Làm trong thư mục tạm ngoài `public` (vd `frontend/.tmp-v4-12/`, thêm vào `.git/info/exclude`, không commit):
   1. `npx --yes @gltf-transform/cli@4 inspect public/models/nangtam.glb` ⇒ ghi số mesh, số morph target + tên (`extras.targetNames`), tên animation, kích thước từng texture.
   2. `npx --yes @gltf-transform/cli@4 optimize --help` ⇒ chọn cờ: nén **meshopt**, texture **webp**, cạnh texture tối đa 2048 (không phóng to), **tắt simplify** (giảm lưới làm hỏng khẩu hình), không gộp/flatten nếu cờ đó làm mất tên node mà `AvatarRenderer`/`AccessoryHotZones` dùng (đọc 2 file này, liệt kê tên node/mesh được tham chiếu). Ghi đúng lệnh đã chạy vào báo cáo.
   3. Tạo `.tmp-v4-12/nangtam.v2.glb`; `inspect` lại ⇒ so bảng: morph target (số + tên) **giống hệt**, animation `Hello`, `No` còn đủ, tên node tham chiếu còn đủ. Khác ⇒ thử lại với ít tối ưu hơn; không đạt ⇒ báo, không làm tiếp phần model.
   4. Nền: mở `new-bg-texture.svg` bằng Playwright Chromium (đã cài sẵn) khung 1920×1080 ⇒ chụp PNG ⇒ chuyển WebP chất lượng 82 bằng `npx --yes sharp-cli@5` (hoặc `cwebp` nếu có) ⇒ `.tmp-v4-12/bg-texture-v2.webp`.
   5. Ảnh so sánh cho chủ dự án: chạy dev (`npm run dev`) 2 lần với `NEXT_PUBLIC_DEFAULT_MODEL_URL=/models/nangtam.glb` và với bản mới (copy tạm vào `public/models/` khi chụp, xoá sau) ⇒ Playwright chụp màn Nàng Tấm mobile 390×844 + PC 1440×900, kèm 1 ảnh lúc vẫy tay (`Hello`) và 1 ảnh lúc nói (khẩu hình). Nền: chụp trang chủ với SVG cũ và WebP mới.
   6. Báo cáo: bảng kích thước trước/sau, bảng `inspect`, ảnh so sánh, và **trả lời**: production đang tải model từ đâu (đọc biến build trong `docs/` / `.env.example`; không đọc `.env*` thật) — nếu không chắc, ghi câu hỏi cho chủ dự án: "Mở vitale.com.vn → F12 → Network → lọc `glb` → URL đầy đủ là gì?".
1. Sau khi chủ dự án duyệt: chép 2 file vào `public/models/nangtam.v2.glb`, `public/images/bg-texture-v2.webp`.
2. `defaultModel.ts`: dự phòng cuối ⇒ `'/models/nangtam.v2.glb'` (giữ 2 biến môi trường phía trước).
3. `AppBackground.tsx`, `BrandLoader.tsx`: `new-bg-texture.svg` ⇒ `bg-texture-v2.webp` (giữ nguyên các thuộc tính CSS khác).
4. `git rm frontend/public/images/bg-texture.png`.
5. `_headers` thêm (giữ khối cũ):
   ```
   # V4-12: file tĩnh lớn — cache 30 ngày. ĐỔI NỘI DUNG = ĐỔI TÊN FILE (.v2, .v3…), không ghi đè tên cũ.
   /models/*
     Cache-Control: public, max-age=2592000
   /images/*
     Cache-Control: public, max-age=2592000
   /audio/*
     Cache-Control: public, max-age=2592000
   ```
6. Nếu Bước 0 cho thấy production tải model từ **R2/DB** (không phải `/models/...`): commit này vẫn làm bước 1–5; ghi FINDINGS "model production ở R2 ⇒ chủ dự án upload `nangtam.v2.glb` qua admin → Models → upload" và đưa hướng dẫn vào mục 7.

## 5. Test
| Lệnh | Mong đợi |
|---|---|
| `npm test` (trong `frontend`) | PASS |
| `npx playwright test e2e/` (bộ hiện có) | PASS |
| `scripts/verify.ps1` | PASS |
| `grep -rn "bg-texture.png\|new-bg-texture.svg" frontend/src` | Không còn |

## 6. Kiểm chứng
- Sau deploy: `curl -sI https://vitale.com.vn/models/nangtam.v2.glb` ⇒ 200, `cache-control: public, max-age=2592000`.
- Tay trên điện thoại 4G: mở màn Nàng Tấm, thấy búp bê, vẫy tay, nói có khẩu hình.

## 7. Việc chủ dự án làm tay
1. Duyệt ảnh so sánh ở Bước 0 (trả lời "duyệt" hoặc chỉ chỗ khác).
2. Trả lời câu hỏi URL model (nếu agent hỏi).
3. Nếu model ở R2: admin → Models → chọn model Nàng Tấm → upload `nangtam.v2.glb` (agent gửi file).
4. Deploy FE.

## 8. Commit
`perf(web): V4-12 model Nàng Tấm nén meshopt+WebP, nền WebP, cache 30 ngày cho file tĩnh`
