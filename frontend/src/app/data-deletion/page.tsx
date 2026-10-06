import { LegalPage } from '@/components/site/LegalPage';
import { CONTACT_EMAIL } from '@/lib/contactInfo';

export const metadata = { title: 'Data Deletion' };

const SUBJECT = 'Delete my ViTale data';
const mail = <a href={`mailto:${CONTACT_EMAIL}?subject=${encodeURIComponent(SUBJECT)}`}>{CONTACT_EMAIL}</a>;

export default function DataDeletion() {
  return (
    <LegalPage current="/data-deletion" updated="05/10/2026"
      en={{
        title: 'Data Deletion',
        intro: <p>You can delete your ViTale account and all data linked to it, including data received from Facebook or Google.</p>,
        sections: [
          { heading: 'Send us an email', body: <p>Email {mail} from your account&apos;s email address with the subject &quot;{SUBJECT}&quot;.</p> },
          { heading: 'We delete within 30 days', body: <p>We delete your account and related data within 30 days and confirm by email.</p> },
          { heading: 'Remove ViTale from Facebook', body: <p>On Facebook: Settings → Apps and Websites → remove ViTale.</p> },
        ],
      }}
      vi={{
        title: 'Xoá dữ liệu',
        intro: <p>Bạn có thể xoá tài khoản ViTale và toàn bộ dữ liệu liên quan, kể cả dữ liệu nhận từ Facebook hoặc Google.</p>,
        sections: [
          { heading: 'Gửi email cho chúng tôi', body: <p>Gửi email tới {mail} từ địa chỉ email của tài khoản, tiêu đề &quot;{SUBJECT}&quot;.</p> },
          { heading: 'Xoá trong vòng 30 ngày', body: <p>Chúng tôi xoá tài khoản và dữ liệu liên quan trong vòng 30 ngày và xác nhận qua email.</p> },
          { heading: 'Gỡ ViTale khỏi Facebook', body: <p>Trên Facebook: Cài đặt → Ứng dụng và trang web → gỡ ViTale.</p> },
        ],
      }}
    />
  );
}
