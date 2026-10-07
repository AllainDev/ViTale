export interface DemoChat {
  en: string;
  vi: string;
}

/**
 * V3-08 (E3): 3 câu hỏi demo cho khách chưa đăng nhập. Bấm chip ⇒ bong bóng khách + trả lời soạn sẵn
 * (KHÔNG gọi AI). Mỗi chip dùng 1 lần (sessionStorage).
 */
export const DEMO_CHATS: DemoChat[] = [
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

/** Câu trả lời soạn sẵn — ngắn, dựa trên nội dung đã có ở site. */
export const DEMO_ANSWERS: DemoChat[] = [
  {
    en: 'Each ViTale doll is handcrafted in northern Vietnam from 100% organic wool, needle-felted over a small wire frame. No plastic, no glue — just wool, water, soap and many hours of patient work. [SMILE]',
    vi: 'Mỗi búp bê ViTale được làm thủ công ở miền Bắc Việt Nam từ len hữu cơ 100% — không nhựa, không keo, chỉ len, nước, xà phòng và nhiều giờ kiên nhẫn của nghệ nhân. [SMILE]',
  },
  {
    en: 'Nàng Tấm — your 3D guide — wears the áo tứ thân of the Quan họ folk songs from the Bắc Ninh region, with a hand-embroidered yếm and a nón quai thao. The real handmade doll in your hand wears the same. [WAVE]',
    vi: 'Nàng Tấm — hướng dẫn viên 3D của bạn — đang mặc áo tứ thân Quan họ của vùng Bắc Ninh, kèm yếm thêu tay và nón quai thao. Búp bê len thủ công trên tay bạn cũng mang trang phục ấy. [WAVE]',
  },
  {
    en: 'Scan the QR card tucked inside your doll\'s box with your phone camera, then sign in or create an account — your doll is unlocked instantly, and our 3D guide Nàng Tấm starts chatting with you. [POINT]',
    vi: 'Quét thẻ QR kèm trong hộp búp bê bằng camera điện thoại, rồi đăng nhập hoặc tạo tài khoản — búp bê sẽ được mở khoá ngay, và Nàng Tấm — hướng dẫn viên 3D — bắt đầu trò chuyện với bạn. [POINT]',
  },
];