import { redirect } from 'next/navigation';

// V09: trang cũ chuyển sang /admin/dolls.
export default function P() { redirect('/admin/dolls'); }
