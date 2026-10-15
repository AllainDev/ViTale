/**
 * V3-05 (E9, D4): model 3D mặc định (Nàng Tấm — cô gái Quan họ). Ưu tiên URL R2 đặt ở build,
 * `public/models/nangtam.v2.glb` (V4-12: meshopt + WebP) chỉ là dự phòng khi dev offline.
 */
export const DEFAULT_MODEL_URL =
  process.env.NEXT_PUBLIC_DEFAULT_MODEL_URL ||
  process.env.NEXT_PUBLIC_AVATAR_MODEL_URL ||
  '/models/nangtam.v2.glb';
