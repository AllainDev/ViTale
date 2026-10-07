import Link from 'next/link';
import { LegalPage } from '@/components/site/LegalPage';
import { CONTACT_EMAIL } from '@/lib/contactInfo';

export const metadata = { title: 'Privacy Policy' };

const mail = <a href={`mailto:${CONTACT_EMAIL}`}>{CONTACT_EMAIL}</a>;

export default function Privacy() {
  return (
    <LegalPage current="/privacy" updated="05/10/2026"
      en={{
        title: 'Privacy Policy',
        sections: [
          { heading: 'What we collect', body: <p>When you sign up or sign in with email, Google or Facebook, ViTale receives your name, email address and profile picture (if you allow it). We also store the requests and messages you send us.</p> },
          { heading: 'How we use it', body: <p>To run your ViTale Passport account, answer your requests and send you related emails. We do not sell your data.</p> },
          { heading: 'Your rights', body: <p>You can ask us to access or delete your data at any time. See the <Link href="/data-deletion">Data deletion</Link> page.</p> },
          { heading: 'Contact', body: <p>Questions about your privacy: {mail}</p> },
        ],
      }}
      vi={{
        title: 'Chính sách bảo mật',
        sections: [
          { heading: 'Chúng tôi thu thập gì', body: <p>Khi bạn đăng ký hoặc đăng nhập bằng email, Google hoặc Facebook, ViTale nhận tên, địa chỉ email và ảnh đại diện (nếu bạn cho phép), cùng các yêu cầu và tin nhắn bạn gửi.</p> },
          { heading: 'Mục đích sử dụng', body: <p>Để vận hành tài khoản ViTale Passport, phản hồi yêu cầu và gửi email liên quan. Chúng tôi không bán dữ liệu của bạn.</p> },
          { heading: 'Quyền của bạn', body: <p>Bạn có thể yêu cầu xem hoặc xoá dữ liệu bất cứ lúc nào. Xem trang <Link href="/data-deletion">Xoá dữ liệu</Link>.</p> },
          { heading: 'Liên hệ', body: <p>Thắc mắc về quyền riêng tư: {mail}</p> },
        ],
      }}
    />
  );
}
