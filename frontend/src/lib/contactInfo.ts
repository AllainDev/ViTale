/** Thông tin liên hệ công khai của ViTale — dùng chung cho trang Liên hệ và footer. */
export const CONTACT_EMAIL = 'vitale.vietnam@gmail.com';
export const CONTACT_PHONE = '0796028032';
export const CONTACT_PHONE_TEL = 'tel:+84796028032';
// V3-16 (E7): mạng xã hội — để trống ⇒ không hiện icon.
export const CONTACT_FACEBOOK_URL = 'https://www.facebook.com/profile.php?id=61594140608586';
export const CONTACT_TIKTOK_URL = 'https://www.tiktok.com/@vitale.stories';
export const SOCIAL_LINKS = ([
  { key: 'facebook', href: CONTACT_FACEBOOK_URL },
  { key: 'tiktok', href: CONTACT_TIKTOK_URL },
] as const).filter((l) => l.href);
