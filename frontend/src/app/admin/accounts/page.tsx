'use client';

import { redirect } from 'next/navigation';

/** V16: chuyển hướng trang cũ sang trang mới. */
export default function AccountsRedirect() {
  redirect('/admin/users');
}