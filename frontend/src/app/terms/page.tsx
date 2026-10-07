import Link from 'next/link';
import { LegalPage } from '@/components/site/LegalPage';
import { CONTACT_EMAIL } from '@/lib/contactInfo';

export const metadata = { title: 'Terms of Service' };

const mail = <a href={`mailto:${CONTACT_EMAIL}`}>{CONTACT_EMAIL}</a>;

export default function Terms() {
  return (
    <LegalPage current="/terms" updated="05/10/2026"
      en={{
        title: 'Terms of Service',
        sections: [
          { heading: 'Service', body: <p>ViTale lets visitors explore Vietnamese culture, send requests about our ethnic dolls and keep a Passport account.</p> },
          { heading: 'Your account', body: <p>Keep your password secret and give accurate information. You are responsible for activity under your account.</p> },
          { heading: 'Acceptable use', body: <p>Do not misuse the service, attempt to break it, or post unlawful content.</p> },
          { heading: 'Orders and requests', body: <p>A request is not a confirmed order until our team confirms it with you by email.</p> },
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
          { heading: 'Thay đổi', body: <p>Chúng tôi có thể cập nhật điều khoản; tiếp tục sử dụng nghĩa là bạn đồng ý. Xem thêm <Link href="/privacy">Chính sách bảo mật</Link>.</p> },
          { heading: 'Liên hệ', body: <p>{mail}</p> },
        ],
      }}
    />
  );
}
