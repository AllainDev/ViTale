import Link from 'next/link';
import { LegalPage } from '@/components/site/LegalPage';
import { CONTACT_EMAIL } from '@/lib/contactInfo';

export const metadata = { title: 'Privacy Policy' };

const mail = <a href={`mailto:${CONTACT_EMAIL}`}>{CONTACT_EMAIL}</a>;

export default function Privacy() {
  return (
    <LegalPage current="/privacy" updated="15/11/2026"
      en={{
        title: 'Privacy Policy',
        sections: [
          { heading: 'What we collect', body: <p>When you sign up or sign in with email, Google or Facebook, ViTale receives your name, email address and profile picture (if you allow it). We also store the requests and messages you send us.</p> },
          { heading: 'How we use it', body: <p>To run your ViTale Passport account, answer your requests and send you related emails. We do not sell your data.</p> },
          { heading: 'Payments', body: <p>If you buy Premium, your payment is handled by PayPal or by the bank (bank transfers are reported to us through the SePay notification service). ViTale never receives or stores your card number or bank login. We keep the order code, amount, transaction ID and time, plus the payment notification sent to us (it may include your name, PayPal email or transfer note), to confirm payments and handle refunds.</p> },
          { heading: 'How long we keep data', body: <p>Chat messages are kept for 12 months. The GPS position recorded when you check in is kept for 12 months; after that we keep only the place you checked in at, not your coordinates. If your account is permanently deleted, we delete your chats, check-in history, stamps, badges and points, and remove your name, email and phone number from the requests you sent us. Payment records (order code, amount, time) are kept as required for accounting. To count visits, your browser keeps a random anonymous ID that is not linked to your name, email or IP address. Anonymous usage statistics (pages viewed, device type, country) are kept long-term; if your account is deleted they are no longer linked to you.</p> },
          { heading: 'Your rights', body: <p>You can ask us to access or delete your data at any time. See the <Link href="/data-deletion">Data deletion</Link> page.</p> },
          { heading: 'Contact', body: <p>Questions about your privacy: {mail}</p> },
        ],
      }}
      vi={{
        title: 'Chính sách bảo mật',
        sections: [
          { heading: 'Chúng tôi thu thập gì', body: <p>Khi bạn đăng ký hoặc đăng nhập bằng email, Google hoặc Facebook, ViTale nhận tên, địa chỉ email và ảnh đại diện (nếu bạn cho phép), cùng các yêu cầu và tin nhắn bạn gửi.</p> },
          { heading: 'Mục đích sử dụng', body: <p>Để vận hành tài khoản ViTale Passport, phản hồi yêu cầu và gửi email liên quan. Chúng tôi không bán dữ liệu của bạn.</p> },
          { heading: 'Thanh toán', body: <p>Khi bạn mua Premium, thanh toán do PayPal hoặc ngân hàng xử lý (giao dịch chuyển khoản được báo về ViTale qua dịch vụ SePay). ViTale không nhận và không lưu số thẻ hay thông tin đăng nhập ngân hàng của bạn. Chúng tôi lưu mã đơn, số tiền, mã giao dịch, thời điểm và thông báo thanh toán gửi về (có thể gồm tên, email PayPal hoặc nội dung chuyển khoản) để xác nhận thanh toán và xử lý hoàn tiền.</p> },
          { heading: 'Thời gian lưu giữ', body: <p>Tin nhắn chat được lưu 12 tháng. Vị trí GPS ghi lại lúc bạn check-in được lưu 12 tháng; sau đó chúng tôi chỉ giữ địa điểm bạn đã check-in, không giữ toạ độ của bạn. Khi tài khoản bị xoá vĩnh viễn, chúng tôi xoá tin nhắn chat, lịch sử check-in, tem, huy hiệu và điểm, đồng thời xoá tên, email và số điện thoại trong các yêu cầu bạn đã gửi. Chứng từ thanh toán (mã đơn, số tiền, thời điểm) được giữ theo nghĩa vụ kế toán. Để đếm lượt truy cập, trình duyệt của bạn giữ một mã ngẫu nhiên ẩn danh, không gắn với tên, email hay địa chỉ IP. Thống kê sử dụng ẩn danh (trang đã xem, loại thiết bị, quốc gia) được giữ lâu dài; nếu tài khoản bị xoá, số liệu này không còn liên kết với bạn.</p> },
          { heading: 'Quyền của bạn', body: <p>Bạn có thể yêu cầu xem hoặc xoá dữ liệu bất cứ lúc nào. Xem trang <Link href="/data-deletion">Xoá dữ liệu</Link>.</p> },
          { heading: 'Liên hệ', body: <p>Thắc mắc về quyền riêng tư: {mail}</p> },
        ],
      }}
    />
  );
}
