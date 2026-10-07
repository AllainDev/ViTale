# Checklist "bớt AI" — tick trong báo cáo của MỌI task giao diện

Nền tảng giữ nguyên: D9 (kính mờ + nổi khối mềm), token màu/font trong `frontend/src/app/globals.css`, component `components/ui/*` (GlassCard, Button, NeuInput, HeritageStamp, BrocadeBand, DongSonDrum…). **Dùng lại, không tạo bộ mới.**

- [ ] Không gradient tím/xanh neon, không glow, không "blob" mờ trôi nổi.
- [ ] Không emoji làm icon. Chỉ dùng `lucide-react` (đã có), nét 1.5–2, một cỡ thống nhất trong cùng khu vực.
- [ ] Không chữ "AI", "AI-powered", "smart", "magic", "✨" trên giao diện khách. Nhân vật gọi là Nàng Tấm.
- [ ] Ảnh thật (búp bê, bao bì, danh lam) hơn minh hoạ chung chung. Không ảnh AI cho địa danh có thật.
- [ ] Bố cục có điểm nhấn có chủ đích (một khối lớn, các khối phụ nhỏ hơn) — không lưới thẻ giống hệt nhau lặp vô tận.
- [ ] Bóng đổ mềm, một hướng sáng (trên-trái). Không viền + bóng + nền đậm cùng lúc.
- [ ] Tối đa 2 font chính + Dancing Script cho dòng nhấn ngắn.
- [ ] Chữ hướng dẫn cụ thể, ấm ("Dấu thứ 3 của bạn — Huế") thay vì chung chung ("Achievement unlocked!").
- [ ] Tương phản chữ ≥ 4.5:1, kể cả chữ trên nền kính. Có dự phòng khi không hỗ trợ `backdrop-filter`.
- [ ] Vùng bấm ≥ 44×44 px trên điện thoại. Có focus ring nhìn thấy được.
- [ ] Animation chỉ dùng `transform`/`opacity`, có nhánh `prefers-reduced-motion`.
- [ ] Kiểm ở 360, 768, 1280 px × EN/VI: không tràn ngang, không chữ xuống dòng xấu.
