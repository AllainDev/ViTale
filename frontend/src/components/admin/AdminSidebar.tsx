'use client';
import Image from 'next/image';
import { Inbox, ShieldCheck, Bug, ScrollText, HeartPulse, Wallet, Activity } from 'lucide-react';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import {
  LayoutDashboard,
  Package,
  Users,
  Box,
  LogOut,
  Sparkles,
  ChevronRight,
  QrCode,
  MapPin,
  Map,
  UserCog,
  Circle,
  type LucideIcon,
} from 'lucide-react';
import { useStaff } from '@/context/StaffContext';
import { ADMIN_NAV, ROLE_LABEL } from './adminNav';

const ICONS: Record<string, LucideIcon> = {
  LayoutDashboard, Package, Users, Box, QrCode, MapPin, Map, UserCog, Sparkles, Inbox, ShieldCheck, Bug, ScrollText, HeartPulse, Wallet, Activity,
};

function initials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return '?';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}

export default function AdminSidebar() {
  const pathname = usePathname();
  const { me, logout } = useStaff();
  const items = me ? ADMIN_NAV.filter(i => i.roles.includes(me.role)) : [];

  return (
    <aside className="fixed inset-y-0 left-0 w-64 flex flex-col bg-[#343a40] shadow-xl z-40 text-[#c2c7d0]">
      {/* Logo */}
      <div className="px-4 py-3.5 border-b border-white/10 flex items-center gap-3">
        <div className="w-9 h-9 rounded-lg bg-white flex items-center justify-center shadow-sm overflow-hidden">
          <Image src="/brand/vitale-mark.png" alt="" width={32} height={32} className="h-8 w-8 object-contain" />
        </div>
        <span className="text-white font-semibold text-lg tracking-wide">ViTale Admin</span>
      </div>

      {/* User Panel */}
      <div className="px-4 py-4 border-b border-white/10 flex items-center gap-3">
        <div className="w-10 h-10 rounded-full bg-gray-600 flex items-center justify-center text-white font-bold">
          {initials(me?.displayName ?? '')}
        </div>
        <div className="min-w-0">
          <div className="text-sm font-medium text-white truncate">{me?.displayName}</div>
          {me && <div className="text-xs text-[#c2c7d0]">{ROLE_LABEL[me.role]}</div>}
        </div>
      </div>

      {/* Navigation */}
      <nav className="flex-1 px-2 py-4 space-y-1 overflow-y-auto">
        {items.map(({ href, icon, label }) => {
          const Icon = ICONS[icon] ?? Circle;
          const isActive = pathname === href || pathname.startsWith(href + '/');
          return (
            <Link
              key={href}
              href={href}
              aria-current={isActive ? 'page' : undefined}
              className={`flex items-center gap-3 px-3 py-2 rounded-md text-sm font-medium transition-colors group ${
                isActive
                  ? 'bg-blue-600 text-white shadow-md'
                  : 'text-[#c2c7d0] hover:bg-white/10 hover:text-white'
              }`}
            >
              <Icon className={`w-5 h-5 ${isActive ? 'text-white' : 'text-[#c2c7d0]'} group-hover:text-white transition-colors`} />
              <span className="flex-1">{label}</span>
              {isActive && <ChevronRight className="w-4 h-4 opacity-75" />}
            </Link>
          );
        })}
      </nav>

      {/* Logout */}
      <div className="px-2 py-3 border-t border-white/10">
        <button
          onClick={() => void logout()}
          className="w-full flex items-center gap-3 px-3 py-2 rounded-md text-sm font-medium text-red-400 hover:bg-white/10 transition-colors"
        >
          <LogOut className="w-5 h-5" />
          <span>Đăng xuất</span>
        </button>
      </div>
    </aside>
  );
}
