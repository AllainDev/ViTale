# TASK-R07 — Kiểm tra tổng (chỉ sửa lỗi nhỏ về giao diện)

Kiểm ở 375px, 768px, 1280px cho mọi trang:
- [ ] Background mọi trang giống hệt trước redesign (so sánh ảnh chụp trước/sau).
- [ ] Không cuộn ngang, không chữ tràn, không ảnh méo.
- [ ] Không còn `bg-white`, `text-black`, hex lạ ngoài các token trong DESIGN-BRIEF mục 3 (trừ khai báo background cũ) (grep toàn bộ `src`/`app`).
- [ ] Không còn "850k", "VND" viết tay — mọi giá qua `formatVnd`.
- [ ] Focus bàn phím thấy rõ; Tab đi hết header → nội dung → footer.
- [ ] Mọi ảnh có alt mô tả; vùng bấm ≥ 44px.
- [ ] Reduced-motion: không có animation.
- [ ] Không lỗi console / hydration. Loading screen ≤ 600ms hoặc đã bỏ.
- [ ] Footer năm tự động.
- [ ] Lighthouse mobile: Accessibility ≥ 90, Performance không tệ hơn trước redesign.
- [ ] `npm run build` + `npm run lint` sạch.
- [ ] Liệt kê lại toàn bộ `[CẦN XÁC NHẬN]` còn tồn tại trong code.

Sửa lỗi nhỏ tìm thấy. Lỗi lớn → ghi lại, KHÔNG tự sửa. Báo cáo và dừng.
