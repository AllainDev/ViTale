import Link from 'next/link';
import { LegalPage } from '@/components/site/LegalPage';
import { CONTACT_EMAIL } from '@/lib/contactInfo';
import { pathFor } from '@/lib/routes';
import { en as enText } from '@/lib/locales/en';
import { vi as viText } from '@/lib/locales/vi';

export const metadata = { title: 'Terms of Service' };

const mail = <a href={`mailto:${CONTACT_EMAIL}`}>{CONTACT_EMAIL}</a>;
const list = 'm-0 list-disc space-y-1 pl-5';

export default function Terms() {
  return (
    <LegalPage current="/terms" updated="15/10/2026"
      en={{
        title: 'Terms of Service',
        sections: [
          { heading: 'Service', body: <p>ViTale lets visitors explore Vietnamese culture, send requests about our ethnic dolls and keep a Passport account.</p> },
          { heading: 'Your account', body: <p>Keep your password secret and give accurate information. You are responsible for activity under your account.</p> },
          { heading: 'Acceptable use', body: <p>Do not misuse the service, attempt to break it, or post unlawful content.</p> },
          { heading: 'Orders and requests', body: <p>A request is not a confirmed order until our team confirms it with you by email.</p> },
          { id: 'premium', heading: 'Premium & payments', body: <>
            <p><strong>What you buy.</strong> ViTale Premium gives your account the Premium daily chat limit with Nàng Tấm (the same limit as owners of a ViTale doll) for 30 days. It does not renew automatically. Each purchase adds 30 days: if your Premium is still active, the new days start when the current period ends.</p>
            <p><strong>Price.</strong> 4.99 USD via PayPal, or 100,000 VND by bank transfer (QR). You need to be signed in with a verified email to buy.</p>
            <p><strong>When it starts.</strong> As soon as our system confirms your payment. We send you a receipt by email.</p>
            <p><strong>Refunds.</strong></p>
            <ul className={list}>
              <li>Ask within 14 days of purchase and we refund the days you have not used: amount paid × days remaining / 30, rounded down to the cent (USD) or to the thousand đồng (VND).</li>
              <li>After 14 days: no refund.</li>
              <li>Always a full refund (or Premium re-enabled, if you prefer) if you paid but Premium did not unlock because of a system error, or if you paid twice or paid too much.</li>
            </ul>
            <p><strong>How to ask.</strong> Open the <Link href={pathFor('en', 'contact')}>Contact page</Link>, choose <em>Account help</em> and include your order code (VTL…), or email {mail}.</p>
            <p><strong>Your confirmation.</strong> Before paying you tick: &ldquo;{enText.premium.consent}&rdquo; This means you ask us to start Premium right away. You can still cancel within 14 days; we then refund the days you have not used, and you pay only for the days already used.</p>
          </> },
          { heading: 'Changes', body: <p>We may update these terms; continued use means you accept the update. See also our <Link href="/privacy">Privacy policy</Link>.</p> },
          { heading: 'Contact', body: <p>{mail}</p> },
        ],
      }}
      vi={{
        title: 'Điều khoản dịch vụ',
        sections: [
          { heading: 'Dịch vụ', body: <p>ViTale giúp du khách khám phá văn hoá Việt Nam, gửi yêu cầu về búp bê dân tộc và lưu tài khoản Passport.</p> },
          { heading: 'Tài khoản', body: <p>Hãy giữ bí mật mật khẩu và cung cấp thông tin chính xác. Bạn chịu trách nhiệm cho hoạt động trong tài khoản của mình.</p> },
          { heading: 'Sử dụng hợp lệ', body: <p>Không lạm dụng, tấn công dịch vụ hoặc đăng nội dung vi phạm pháp luật.</p> },
          { heading: 'Đơn hàng và yêu cầu', body: <p>Yêu cầu chỉ trở thành đơn hàng khi đội ngũ ViTale xác nhận với bạn qua email.</p> },
          { id: 'premium', heading: 'Premium & thanh toán', body: <>
            <p><strong>Sản phẩm.</strong> ViTale Premium cho tài khoản của bạn giới hạn câu hỏi mỗi ngày của nhóm Premium khi trò chuyện với Nàng Tấm (bằng người sở hữu búp bê ViTale) trong 30 ngày. Gói không tự gia hạn. Mỗi lần mua cộng thêm 30 ngày: nếu Premium còn hạn, ngày mới tính tiếp từ lúc hạn hiện tại kết thúc.</p>
            <p><strong>Giá.</strong> 4,99 USD qua PayPal, hoặc 100.000 đ chuyển khoản (quét mã QR). Cần đăng nhập và đã xác minh email mới mua được.</p>
            <p><strong>Khi nào có hiệu lực.</strong> Ngay khi hệ thống xác nhận thanh toán. Bạn nhận biên nhận qua email.</p>
            <p><strong>Hoàn tiền.</strong></p>
            <ul className={list}>
              <li>Yêu cầu trong 14 ngày kể từ lúc mua ⇒ hoàn phần ngày chưa dùng: số tiền đã trả × số ngày còn lại / 30, làm tròn xuống tới cent (USD) hoặc tới nghìn đồng (VND).</li>
              <li>Sau 14 ngày: không hoàn.</li>
              <li>Luôn hoàn đủ (hoặc mở bù Premium nếu bạn muốn) khi đã trả tiền mà Premium không mở được do lỗi hệ thống, trả trùng hoặc trả thừa.</li>
            </ul>
            <p><strong>Cách yêu cầu.</strong> Vào <Link href={pathFor('vi', 'contact')}>trang Liên hệ</Link>, chọn phiếu <em>Hỗ trợ tài khoản</em> và ghi mã đơn (VTL…), hoặc email {mail}.</p>
            <p><strong>Xác nhận của bạn.</strong> Trước khi trả, bạn đánh dấu: &ldquo;{viText.premium.consent}&rdquo; Nghĩa là bạn yêu cầu Premium bắt đầu ngay. Bạn vẫn có thể huỷ trong 14 ngày; khi đó ViTale hoàn tiền phần ngày chưa dùng và bạn chỉ trả cho số ngày đã dùng.</p>
          </> },
          { heading: 'Thay đổi', body: <p>Chúng tôi có thể cập nhật điều khoản; tiếp tục sử dụng nghĩa là bạn đồng ý. Xem thêm <Link href="/privacy">Chính sách bảo mật</Link>.</p> },
          { heading: 'Liên hệ', body: <p>{mail}</p> },
        ],
      }}
    />
  );
}
