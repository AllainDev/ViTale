import type { Metadata } from 'next';
import type { ActiveScreen } from '../../types';
import { tr } from '../../lib/i18n';

/** V3-06: tiêu đề tab theo màn + ngôn ngữ (SEO đầy đủ ở V3-17). */
export async function screenMetadata(params: Promise<{ lang: string }>, screen: ActiveScreen): Promise<Metadata> {
  const { lang } = await params;
  const s = tr(lang === 'vi' ? 'vi' : 'en').site;
  const title: Partial<Record<ActiveScreen, string>> = {
    home: s.nav.home,
    collections: s.nav.dolls,
    passport: s.nav.passport,
    contact: s.nav.contact,
    auth: s.signIn,
    profile: s.myProfile,
  };
  return title[screen] ? { title: title[screen] } : {};
}
