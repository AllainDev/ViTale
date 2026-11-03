export interface DemoChat {
  en: string;
  vi: string;
}

/**
 * Chip đầu tiên (khách lẫn thành viên): Nàng Tấm làm được gì. Trả lời soạn sẵn, không gọi AI, không tốn lượt.
 * Chỉ kể tính năng đang có thật: kho chuyện địa điểm (KB), gợi ý gần đây (GPS), quán ăn OSM + ảnh món + link 📍,
 * chấm vàng nón / áo, song ngữ, nút loa. Không dòng nào bắt đầu bằng 📍 / 🍽 (speakablePart cắt giọng đọc ở đó).
 */
export const ABOUT_TAM_CHAT: DemoChat = {
  en: 'What can Nàng Tấm do?',
  vi: 'Nàng Tấm làm được gì?',
};

export const ABOUT_TAM_ANSWER: DemoChat = {
  en: "I'm your Hanoi guide. Here's what I can do:\n"
    + '- **Tell history and legends** of famous places like Hoàn Kiếm Lake, the Temple of Literature and One Pillar Pagoda.\n'
    + "- **Suggest places near you**: share your location and I'll point out sights nearby, or plan a day out for you.\n"
    + '- **Find good food**: eateries by dish, with address, opening hours, dish photos and a map link.\n'
    + '- **Tell you about my outfit**: tap my hat or my dress to hear the story of the áo tứ thân and nón ba tầm.\n'
    + '- **Chat in Vietnamese or English**, out loud. Tap the speaker button at the top to mute me.\n'
    + 'Where would you like to start? [SMILE]',
  vi: 'Mình là hướng dẫn viên Hà Nội của bạn, mình có thể:\n'
    + '- **Kể chuyện lịch sử**, sự tích các địa điểm nổi tiếng như Hồ Gươm, Văn Miếu, Chùa Một Cột.\n'
    + '- **Gợi ý đi đâu gần bạn**: cho mình biết vị trí, mình chỉ chỗ tham quan quanh đó hoặc lên lịch đi chơi cả ngày.\n'
    + '- **Tìm chỗ ăn ngon**: quán theo món, kèm địa chỉ, giờ mở cửa, ảnh món và link bản đồ.\n'
    + '- **Kể về trang phục của mình**: chạm vào nón hoặc áo của mình để nghe chuyện áo tứ thân, nón ba tầm.\n'
    + '- **Trò chuyện tiếng Việt hoặc tiếng Anh**, có giọng đọc. Bấm nút loa ở trên để tắt giọng mình.\n'
    + 'Bạn muốn bắt đầu từ đâu? [SMILE]',
};

/**
 * V3-08 (E3): câu hỏi demo cho khách chưa đăng nhập. Bấm chip ⇒ bong bóng khách + trả lời soạn sẵn
 * (KHÔNG gọi AI). Mỗi chip dùng 1 lần (sessionStorage).
 */
export const DEMO_CHATS: DemoChat[] = [
  ABOUT_TAM_CHAT,
  {
    en: 'How are ViTale dolls made?',
    vi: 'Búp bê ViTale được làm như thế nào?',
  },
  {
    en: 'What is Nàng Tấm wearing?',
    vi: 'Nàng Tấm đang mặc trang phục gì?',
  },
  {
    en: 'How do I unlock my doll?',
    vi: 'Làm sao để mở khoá búp bê của tôi?',
  },
];

/**
 * Câu trả lời soạn sẵn — CHỈ dùng sự thật có trong dữ liệu sản phẩm (dollsFallback.ts: móc tay bằng len
 * hữu cơ tại Việt Nam, áo tứ thân, nón quai thao, hoa sen móc len, thiệp QR trong hộp quà).
 * Bản cũ bịa "len dạ ép kim trên khung dây thép, nước và xà phòng".
 */
export const DEMO_ANSWERS: DemoChat[] = [
  ABOUT_TAM_ANSWER,
  {
    en: 'Every ViTale doll is hand-crocheted in Vietnam from organic yarn, stitch by stitch. Nàng Tấm comes in a gift box with a crocheted lotus and a QR card — scan it and she becomes your travel companion. [SMILE]',
    vi: 'Mỗi búp bê ViTale được móc tay bằng len hữu cơ tại Việt Nam, từng mũi một. Nàng Tấm nằm trong hộp quà kèm hoa sen móc len và thiệp QR — quét thiệp là nàng thành bạn đồng hành của bạn. [SMILE]',
  },
  {
    en: 'Nàng Tấm wears the áo tứ thân — the four-panel dress of northern Vietnamese women — over a yếm bodice, with a silk sash, a nón quai thao hat and a lotus flower in her hand. The crocheted doll in your hand wears the same. [WAVE]',
    vi: 'Nàng Tấm mặc áo tứ thân — trang phục của phụ nữ Bắc Bộ xưa — bên trong là yếm, thắt lưng lụa, đội nón quai thao và cầm hoa sen. Búp bê móc len trên tay bạn cũng mặc đúng như vậy. [WAVE]',
  },
  {
    en: 'Scan the QR card tucked inside your doll\'s box with your phone camera, then sign in or create an account — your doll is unlocked instantly, and Nàng Tấm starts chatting with you. [POINT]',
    vi: 'Quét thẻ QR kèm trong hộp búp bê bằng camera điện thoại, rồi đăng nhập hoặc tạo tài khoản — búp bê sẽ được mở khoá ngay, và Nàng Tấm bắt đầu trò chuyện với bạn. [POINT]',
  },
];
