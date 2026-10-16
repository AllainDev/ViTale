# KB cũ — KHÔNG chạy lại

Các script trong thư mục này từng chèn / sửa bảng `hanoi_knowledge` bằng nội dung do LLM tự sinh
(`backend/tools/GenerateHanoiKb`). Nội dung đó sai rất nhiều (năm, nhân vật, địa chỉ, hạng Michelin,
quán đã đóng hoặc không tồn tại) và đã được thay bằng bộ viết tay có nguồn:

- `20261016000000_ShortenAccessoryStories` — câu chuyện chạm mũ / áo
- `20261016010000_CuratedHanoiStories` — lịch sử, văn hoá, truyền thuyết
- `20261016020000_CuratedHanoiFood` — quán ăn (đối chiếu Michelin Guide / báo / trang chính thức)

Chạy lại bất kỳ file nào ở đây sẽ chèn lại bài sai. Giữ lại chỉ để tra lịch sử.
Muốn sửa / thêm bài: viết migration mới (UPDATE / INSERT theo `topic` + `language`), kèm nguồn.
