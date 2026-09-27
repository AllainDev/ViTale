'use client';
import React, { useState, useEffect, useRef } from "react";
import { ActiveScreen, ViewMode, HeritageNode, HeritageEdge, BrandTheme } from "../types";
import { ALL_PRODUCTS } from "../data";
import { useLanguage } from "../context/LanguageContext";
import { useChat } from "@/context/ChatContext";
import { getTranslation, type Language, tr, format } from "../lib/i18n";
import { displayVnd } from "../lib/formatVnd";
import { getErrorMessage } from "../lib/errors";

/** Một món trong danh mục: dữ liệu tĩnh ALL_PRODUCTS hoặc CollectionItemDto từ /api/v1/collections. */
interface CatalogItem {
  id: string;
  title?: string;
  name?: string;
  vietnameseTitle?: string;
  price?: string;
  image?: string;
  imageUrl?: string;
  badge?: string | null;
  desc?: string;
  descVi?: string;
  badgeVi?: string | null;
  description?: string;
}
import { useRouter } from 'next/navigation';
import { gamificationApi } from "../lib/api";
import PassportView from './PassportView';
import { SiteHeader } from './site/SiteHeader';
import { SiteFooter } from './site/SiteFooter';
import { RevealObserver } from './site/RevealObserver';
import type { SiteLanguage } from './site/LanguageSwitch';

import {
  Mail,
  Phone,
  MapPin,
  ArrowRight,
  QrCode,
  CheckCircle,
  Lock,
  Bot,
  Compass,
} from "lucide-react";
import QRScanner from "./QRScanner";
import { useAuth } from "../context/AuthContext";
import GoogleLoginButton from "./auth/GoogleLoginButton";
import FacebookLoginButton from "./auth/FacebookLoginButton";
import { CompanionPanel } from "./Chat/CompanionPanel";

const translateAuthError = (err: string, lang: string) => {
  if (lang !== 'vi' || !err) return err;
  const map: Record<string, string> = {
    "Email is required": "Vui lòng nhập địa chỉ email.",
    "Invalid email format": "Định dạng email không hợp lệ.",
    "Email is too long": "Địa chỉ email quá dài.",
    "Password is required": "Vui lòng nhập mật khẩu.",
    "Password must be at least 10 characters": "Mật khẩu phải có ít nhất 10 ký tự.",
    "Password must not exceed 128 characters": "Mật khẩu không được vượt quá 128 ký tự.",
    "Password must contain at least one uppercase letter": "Mật khẩu phải chứa ít nhất 1 chữ in hoa.",
    "Password must contain at least one lowercase letter": "Mật khẩu phải chứa ít nhất 1 chữ thường.",
    "Password must contain at least one number": "Mật khẩu phải chứa ít nhất 1 chữ số.",
    "Password must contain at least one special character (!@#$%^&*(),.?\":{}|<>)": "Mật khẩu phải chứa ít nhất 1 ký tự đặc biệt.",
    "Password must contain at least one special character": "Mật khẩu phải chứa ít nhất 1 ký tự đặc biệt.",
    "Full name is required": "Vui lòng nhập họ và tên.",
    "Full name must be at least 2 characters": "Họ và tên phải có ít nhất 2 ký tự.",
    "Full name is too long": "Họ và tên quá dài.",
    "Invalid email format or disposable email not allowed": "Email không hợp lệ hoặc không được dùng email ảo.",
    "Email domain does not exist": "Tên miền email không tồn tại.",
    "Email already registered": "Email này đã được đăng ký từ trước.",
    "Invalid email or password": "Email hoặc mật khẩu không chính xác.",
    "Account is locked. Please contact support.": "Tài khoản đang bị khóa. Vui lòng liên hệ CSKH.",
    "Please verify your email before logging in": "Vui lòng xác thực email trước khi đăng nhập."
  };
  return map[err] || err;
};

interface CanvasProps {
  activeScreen: ActiveScreen;
  setActiveScreen: (screen: ActiveScreen) => void;
  nodes: HeritageNode[];
  edges: HeritageEdge[];
  setNodes: React.Dispatch<React.SetStateAction<HeritageNode[]>>;
  setEdges: React.Dispatch<React.SetStateAction<HeritageEdge[]>>;
  prices: Record<string, string>;
  brandTheme: BrandTheme;
  onSimulateQrScan: () => void;
}

export default function Canvas({
  activeScreen,
  setActiveScreen,
  nodes,
  edges,
  setNodes,
  setEdges,
  prices,
  brandTheme,
  onSimulateQrScan
}: CanvasProps) {
  const router = useRouter();
  // Local active states for filters inside Collections screen
  const [selectedRegion, setSelectedRegion] = useState<string>("All");
  const [selectedMaterial, setSelectedMaterial] = useState<string>("All");

  // Local state for contact form
  const [contactForm, setContactForm] = useState({ name: "", email: "", type: "general", message: "" });
  const [contactSubmitted, setContactSubmitted] = useState(false);

  // Local state for auth screen toggling (Login vs Register)
  const [authMode, setAuthMode] = useState<"login" | "register">("login");
  
  // Email Auth Form States
  const [authEmail, setAuthEmail] = useState("");
  const [authPassword, setAuthPassword] = useState("");
  const [authFullName, setAuthFullName] = useState("");
  const [authLoading, setAuthLoading] = useState(false);
  const [authError, setAuthError] = useState("");
  const [authSuccess, setAuthSuccess] = useState("");
  
  // User Authentication State
  const { user, logout, refreshProfile } = useAuth();
  const [showQRScanner, setShowQRScanner] = useState(false);
  const isProcessingQR = useRef(false);

  // Profile Edit States
  const [profileFullName, setProfileFullName] = useState("");
  const [profileCurrentPassword, setProfileCurrentPassword] = useState("");
  const [profileNewPassword, setProfileNewPassword] = useState("");
  const [profileHasPassword, setProfileHasPassword] = useState(true);
  const [updateProfileMessage, setUpdateProfileMessage] = useState({ text: "", type: "" });
  const [changePasswordMessage, setChangePasswordMessage] = useState({ text: "", type: "" });
  const [profileLoading, setProfileLoading] = useState(false);

  // Initialize Profile data
  useEffect(() => {
    if (activeScreen === "profile" && user) {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- tải hồ sơ khi mở màn hình profile — xoá tên cũ trước để không nháy dữ liệu cũ
      setProfileFullName(""); // reset to prevent flash of old name
      const fetchProfile = async () => {
        try {
          const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
          const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
          const res = await fetch(`${baseUrl}/auth/profile`, {
            credentials: 'include',
          });
          const data = await res.json().catch(() => ({}));
          if (res.ok) {
            setProfileFullName(data.fullName || user.email.split('@')[0]);
            setProfileHasPassword(data.hasPassword !== false);
          } else if (res.status === 401) {
            // Backend cookie expired or invalid, auto logout to clear bad state
            logout();
            setAuthError(t.authMsg.sessionExpired);
            setActiveScreen("auth");
            setAuthMode("login");
          }
        } catch (e) {
          setProfileFullName(user.email.split('@')[0]);
        }
      };
      fetchProfile();
    }
  }, [activeScreen, user]);

  const handleUpdateProfile = async (e: React.FormEvent) => {
    e.preventDefault();
    setProfileLoading(true);
    setUpdateProfileMessage({ text: "", type: "" });
    try {
      const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
      const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
      const res = await fetch(`${baseUrl}/auth/profile`, {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ fullName: profileFullName })
      });
      const data = await res.json().catch(() => ({}));
      if (!res.ok) {
        let errorMessage = data.error;
        if (!errorMessage && data.errors && typeof data.errors === 'object') {
          const firstKey = Object.keys(data.errors)[0];
          if (firstKey && Array.isArray(data.errors[firstKey]) && data.errors[firstKey].length > 0) {
            errorMessage = data.errors[firstKey][0];
          }
        }
        const finalError = translateAuthError(errorMessage, currentLanguage);
        throw new Error(finalError || t.profile_alt.authError);
      }
      setUpdateProfileMessage({ text: t.profile_alt.infoUpdated, type: "success" });
      await refreshProfile();
    } catch (err) {
      setUpdateProfileMessage({ text: getErrorMessage(err) || t.profile_alt.authError, type: "error" });
    } finally {
      setProfileLoading(false);
    }
  };

  const handleChangePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!profileCurrentPassword || !profileNewPassword) {
      setChangePasswordMessage({ text: t.profile_alt.passwordRequired, type: "error" });
      return;
    }
    setProfileLoading(true);
    setChangePasswordMessage({ text: "", type: "" });
    try {
      const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
      const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
      const res = await fetch(`${baseUrl}/auth/change-password`, {
        method: 'POST',
        credentials: 'include',
        headers: { 
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({ currentPassword: profileCurrentPassword, newPassword: profileNewPassword })
      });
      const data = await res.json().catch(() => ({}));
      if (!res.ok) {
        let errorMessage = data.error;
        if (!errorMessage && data.errors && typeof data.errors === 'object') {
          const firstKey = Object.keys(data.errors)[0];
          if (firstKey && Array.isArray(data.errors[firstKey]) && data.errors[firstKey].length > 0) {
            errorMessage = data.errors[firstKey][0];
          }
        }
        const finalError = translateAuthError(errorMessage, currentLanguage);
        throw new Error(finalError || t.profile_alt.authError);
      }
      setChangePasswordMessage({ text: t.profile_alt.passwordUpdated, type: "success" });
      setProfileCurrentPassword("");
      setProfileNewPassword("");
    } catch (err) {
      setChangePasswordMessage({ text: getErrorMessage(err) || t.profile_alt.authError, type: "error" });
    } finally {
      setProfileLoading(false);
    }
  };

  // Email Auth Handler
  const handleEmailAuthSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    if (authMode === 'register' && !authFullName.trim()) {
      setAuthError(tr(currentLanguage).authMsg.nameRequired);
      return;
    }
    if (!authEmail) {
      setAuthError(tr(currentLanguage).authMsg.emailRequired);
      return;
    }
    if (!authPassword) {
      setAuthError(tr(currentLanguage).authMsg.passwordRequired);
      return;
    }

    setAuthLoading(true);

    try {
      const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
      const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
      const endpoint = authMode === 'login' ? '/auth/login' : '/auth/register';
      const body = authMode === 'login' 
        ? { email: authEmail.trim(), password: authPassword }
        : { email: authEmail.trim(), password: authPassword, fullName: authFullName.trim() };

      const res = await fetch(`${baseUrl}${endpoint}`, {
        method: 'POST',
        credentials: 'include',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
      });

      const data = await res.json().catch(() => ({}));

      if (!res.ok) {
        let errorMessage = data.error;
        // Extract FluentValidation errors if data.error is empty
        if (!errorMessage && data.errors && typeof data.errors === 'object') {
          const firstKey = Object.keys(data.errors)[0];
          if (firstKey && Array.isArray(data.errors[firstKey]) && data.errors[firstKey].length > 0) {
            errorMessage = data.errors[firstKey][0];
          }
        }

        const finalError = translateAuthError(errorMessage, currentLanguage) || (authMode === 'login' ? t.auth.loginError : t.auth.registerError);
        setAuthError(finalError);
        setAuthLoading(false);
        return;
      }

      if (authMode === 'login') {
        // Cookie HttpOnly đã được server set trong chính response này.
        // Không lưu token vào JS — chỉ nạp lại profile.
        await refreshProfile();
        if (data.user) {
          setProfileFullName(data.user.fullName ?? '');
          setProfileHasPassword(data.user.hasPassword ?? true);
        }
        setAuthSuccess(t.authMsg.loginSuccess);
        setAuthEmail("");
        setAuthPassword("");
        setAuthError("");
        setActiveScreen('profile');
      } else if (authMode === 'register') {
        setAuthSuccess(t.auth.registerSuccess);
        setAuthMode("login");
        setAuthError("");
        setAuthEmail("");
        setAuthPassword("");
        setAuthFullName("");
      }
    } catch (err) {
      setAuthError(t.auth.networkError);
    } finally {
      setAuthLoading(false);
    }
  };

  // Collections from API
  const [apiProducts, setApiProducts] = useState<CatalogItem[]>([]);
  useEffect(() => {
    const apiUrl = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5000/api/v1';
    const baseUrl = apiUrl.endsWith('/api/v1') ? apiUrl : `${apiUrl}/api/v1`;
    fetch(`${baseUrl}/collections`, { cache: 'no-store' })
      .then(r => r.ok ? r.json() : null)
      .then(data => { if (data) setApiProducts(data); })
      .catch(() => {}); // Fallback to static data silently
  }, []);
  const products = apiProducts.length > 0 ? apiProducts : ALL_PRODUCTS;

  const { language: currentLanguage, setLanguage: setCurrentLanguage } = useLanguage();
  const { setLanguage: setChatLanguage } = useChat();
  
  // Local state for chat message list
  const [chatBlocked, setChatBlocked] = useState(false);

  // Toast feedback state
  const [toastMessage, setToastMessage] = useState<string | null>(null);

  const triggerToast = (msg: string) => {
    setToastMessage(msg);
    setTimeout(() => setToastMessage(null), 4000);
  };

  useEffect(() => {
    if (activeScreen === "assistant" && user) {
      gamificationApi.getStatus().then(status => {
        if (!status.ownedDolls || status.ownedDolls.length === 0) {
          setChatBlocked(true);
        } else {
          setChatBlocked(false);
        }
      }).catch(() => {
        setChatBlocked(true);
      });
    }
  }, [activeScreen, user, currentLanguage]);

  // Scroll to top whenever the active screen changes
  useEffect(() => {
    window.scrollTo({ top: 0, behavior: "smooth" });
  }, [activeScreen]);

  // Chat state moved to ChatContext; Canvas only handles blocking + avatar animation.

  // Handle Product activation (Simulate QR/Tag scan)
  const handleActivatePassport = (nodeId: string, itemName: string) => {
    setNodes(prev => prev.map(node => {
      if (node.id === nodeId) {
        return { ...node, status: "unlocked" };
      }
      return node;
    }));
    
    setEdges(prev => prev.map(edge => {
      if (edge.source === nodeId || edge.target === nodeId) {
        return { ...edge, status: "active" };
      }
      return edge;
    }));

    triggerToast(`✨ ${format(t.toasts.passportActivated, { item: itemName, place: nodeId.toUpperCase() })}`);
  };

  // Contact form submission
  const handleContactSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!contactForm.name || !contactForm.email) {
      triggerToast(t.contactPage.fillRequired);
      return;
    }
    setContactSubmitted(true);
    triggerToast(`📬 ${format(t.contactPage.sent, { name: contactForm.name })}`);
    setTimeout(() => {
      setContactForm({ name: "", email: "", type: "general", message: "" });
      setContactSubmitted(false);
    }, 5000);
  };

  const t = getTranslation(currentLanguage as Language);

  const unlockedCount = nodes.filter(n => n.status === "unlocked").length;

  return (
    <div 
      className="w-full min-h-screen flex flex-col relative"
    >
      
      {/* Dynamic Toast Feedback Notification */}
      {toastMessage && (
        <div className="fixed top-24 right-6 bg-emerald-900 border border-emerald-500 text-emerald-100 px-4 py-3 rounded-xl shadow-2xl z-50 max-w-sm animate-bounce flex items-center gap-2">
          <CheckCircle className="w-5 h-5 text-emerald-400 flex-shrink-0" />
          <span className="text-xs font-semibold leading-normal">{toastMessage}</span>
        </div>
      )}

      <RevealObserver />
      <SiteHeader
        activeScreen={activeScreen}
        onNavigate={setActiveScreen}
        language={currentLanguage as SiteLanguage}
        onLanguageChange={(next) => {
          setCurrentLanguage(next);
          setChatLanguage(next); // giữ ChatContext đồng bộ
        }}
        user={user}
        onSignIn={() => {
          setAuthMode("login");
          setAuthError("");
          setAuthSuccess("");
          setActiveScreen("auth");
        }}
        onOpenProfile={() => setActiveScreen("profile")}
        onScanDoll={() => setShowQRScanner(true)}
        onLogout={() => { logout(); }}
        t={t}
      />

        {/* Outer content container inside preview window */}
        <div className="flex-1 scroll-smooth">
          
          {/* ========================================================= */}
          {/* SCREEN 1: HOME PAGE (Màn hình 6)                          */}
          {/* ========================================================= */}
          <div style={{ display: activeScreen === 'home' ? 'block' : 'none' }} className="screen-enter">
              {/* Hero Banner Section */}
              <section className="px-6 md:px-12 py-10 md:py-16 grid grid-cols-1 md:grid-cols-2 gap-10 items-center">
                <div className="space-y-6">
                  <h1 className="font-serif text-3xl md:text-5xl font-black leading-tight tracking-tight">
                    <span className="rise-in block">{t.home.heroTitleLine1}</span>
                    <span className="rise-in block italic text-hong-sen" style={{ '--rise-delay': '140ms' } as React.CSSProperties}>{t.home.heroTitleLine2}</span>
                  </h1>
                  <p className="rise-in text-stone-600 text-sm md:text-base leading-relaxed" style={{ '--rise-delay': '280ms' } as React.CSSProperties}>
                    {t.subSlogan}
                  </p>
                  
                  <div className="rise-in flex flex-col sm:flex-row gap-3" style={{ '--rise-delay': '420ms' } as React.CSSProperties}>
                    <button 
                      onClick={() => setActiveScreen('passport')}
                      className="btn-motion w-full sm:w-52 lg:w-60 h-12 rounded-full bg-hong-sen text-xs font-bold uppercase tracking-[0.08em] text-white flex items-center justify-center gap-2 shrink-0"
                    >
                      <span>{t.unlockBtn}</span>
                      <ArrowRight className="w-3.5 h-3.5" />
                    </button>
                    <button 
                      onClick={() => setActiveScreen('collections')}
                      className="btn-motion w-full sm:w-52 lg:w-60 h-12 rounded-full border-2 border-vang-non bg-vang-nhat text-xs font-bold uppercase tracking-[0.08em] text-muc hover:bg-vang-non flex items-center justify-center shrink-0"
                    >
                      {t.exploreBtn}
                    </button>
                  </div>
                </div>

                <div className="relative rise-in" style={{ '--rise-delay': '200ms' } as React.CSSProperties}>
                  <div aria-hidden="true" className="absolute -inset-8 -z-10 rounded-[3rem] bg-gradient-to-br from-hong-phan/70 via-vang-nhat to-transparent blur-2xl" />
                  <div className="float-soft rounded-2xl overflow-hidden border border-white shadow-[0_30px_60px_-30px_rgba(184,58,114,0.45)] bg-stone-100 aspect-[4/5] relative">
                    <img 
                      src="https://lh3.googleusercontent.com/aida-public/AB6AXuBA-dKLrc-tdk9u6osZMofB7crV6owSArYWfahxJRQz2V6eLseyhfRWz--4wl6GftO523bOKlgdiepPbSJOCSr3mWi1nW0jR9ApSD1QsPUdmX1RKiaoGMo2fE5YBsyjr_oK8aMzSO_9iZfOwJan98SGYYbnWk8a2tb0chn6d-dgojWBTq5mJRzwPwe7so1WFszYkOxRQfEInIzvCcryEdu5Xo5mkzVVWXTuHO14bdg0_7RlkCDIpLOtWA" 
                      alt={t.home.heroImageAlt} 
                      className="w-full h-full object-cover"
                    />
                    {/* Floating badge */}
                    <div className="absolute top-4 right-4 bg-white/95 backdrop-blur-sm border border-hong-phan text-hong-sen text-[10px] font-bold uppercase py-1.5 px-3 rounded-full flex items-center gap-1.5 shadow-md">
                      <span className="w-2 h-2 rounded-full bg-xanh-ngoc animate-pulse" />
                      {t.home.zeroWasteBadge}
                    </div>
                  </div>
                </div>
              </section>

              {/* Core Values / ESG Rows */}
              <section className="bg-hong-nhat/60 py-12 px-6 border-y border-hong-phan/50">
                <div className="grid grid-cols-1 md:grid-cols-3 gap-8">
                  <div data-reveal="" style={{ '--reveal-delay': '0ms' } as React.CSSProperties} className="card-lift bg-white p-6 rounded-xl border border-hong-phan/40 space-y-3 shadow-sm">
                    <div className="w-10 h-10 rounded-full bg-hong-nhat flex items-center justify-center text-hong-sen">
                      <QrCode className="w-5 h-5" />
                    </div>
                    <h3 className="font-serif font-bold text-stone-800 text-sm">{t.home.values.physicalTitle}</h3>
                    <p className="text-xs text-stone-500 leading-relaxed">
                      {t.home.values.physicalDesc}
                    </p>
                  </div>
                  <div data-reveal="" style={{ '--reveal-delay': '120ms' } as React.CSSProperties} className="card-lift bg-white p-6 rounded-xl border border-hong-phan/40 space-y-3 shadow-sm">
                    <div className="w-10 h-10 rounded-full bg-vang-nhat flex items-center justify-center text-muc">
                      <Compass className="w-5 h-5" />
                    </div>
                    <h3 className="font-serif font-bold text-stone-800 text-sm">{t.home.values.cultureTitle}</h3>
                    <p className="text-xs text-stone-500 leading-relaxed">
                      {t.home.values.cultureDesc}
                    </p>
                  </div>
                  <div data-reveal="" style={{ '--reveal-delay': '240ms' } as React.CSSProperties} className="card-lift bg-white p-6 rounded-xl border border-hong-phan/40 space-y-3 shadow-sm">
                    <div className="w-10 h-10 rounded-full bg-[#DDF1EE] flex items-center justify-center text-xanh-ngoc">
                      <Bot className="w-5 h-5" />
                    </div>
                    <h3 className="font-serif font-bold text-stone-800 text-sm">{t.home.values.guideTitle}</h3>
                    <p className="text-xs text-stone-500 leading-relaxed">
                      {t.home.values.guideDesc}
                    </p>
                  </div>
                </div>
              </section>

              {/* Artisanal Artifacts Grid */}
              <section className="px-6 md:px-12 py-12">
                <div data-reveal="" className="flex justify-between items-end mb-8">
                  <div>
                    <span className="text-xs font-bold uppercase tracking-widest block mb-1 text-hong-sen">
                      {t.home.collectionEyebrow}
                    </span>
                    <h2 className="font-serif text-2xl font-black">
                      {t.artisanalTitle}
                    </h2>
                  </div>
                  <button 
                    onClick={() => setActiveScreen("collections")}
                    className="btn-motion rounded-full px-3 py-2 text-xs font-bold uppercase tracking-[0.08em] text-hong-sen hover:bg-hong-nhat flex items-center gap-1.5"
                  >
                    <span>{t.home.viewAll}</span>
                    <ArrowRight className="w-3 h-3" />
                  </button>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-6">
                  {/* Item 1: Crochet Heritage Doll */}
                  <div data-reveal="" style={{ '--reveal-delay': '0ms' } as React.CSSProperties} className="card-lift bg-white rounded-2xl border border-hong-phan/40 overflow-hidden flex flex-col shadow-sm">
                    <div className="aspect-square bg-stone-50 relative overflow-hidden">
                      <img 
                        src="https://lh3.googleusercontent.com/aida-public/AB6AXuBLbsUJJHJf6fFCamOHj56yiZbVNNMxY7XT8Y8zx3ugcLUx_wwUUo0oDgNL2X44WOiuBUMzCqJ64PkEkHVz3SfKnI5aDLun8nu0rgadQyFoeQ_wu0TdgIC9aecQJwVMsLJbiTqRLxVRy7V7HQfwkmpEKR8OVquGpwBqOTFdbSTbdsOitOUjV3-tNtUUH5W7KHbwS1aPbi5fBLLMOVO6249BACsc3E_en2xlzEC66tPYXNzA4SQEF-huRw" 
                        alt={t.home.items.dollAlt} 
                        className="card-img w-full h-full object-cover"
                      />
                      <span className="absolute top-3 left-3 bg-white/95 text-[9px] font-bold uppercase px-2 py-1 rounded-full border border-dashed border-stone-300">
                        {t.home.items.dollBadge}
                      </span>
                    </div>
                    <div className="p-5 flex-1 flex flex-col justify-between">
                      <div>
                        <div className="flex justify-between items-start gap-1 mb-1">
                          <h3 className="font-serif font-black text-stone-800 text-sm line-clamp-1">{t.home.items.dollName}</h3>
                          <span className="text-xs font-bold font-mono text-stone-500 whitespace-nowrap">{displayVnd(prices["doll"] || "850000", currentLanguage) ?? t.home.askPrice}</span>
                        </div>
                        <p className="text-xs text-stone-500 line-clamp-2">{t.home.items.dollDesc}</p>
                      </div>

                    </div>
                  </div>

                  {/* Item 2: Handmade Passport Cover */}
                  <div data-reveal="" style={{ '--reveal-delay': '120ms' } as React.CSSProperties} className="card-lift bg-white rounded-2xl border border-hong-phan/40 overflow-hidden flex flex-col shadow-sm">
                    <div className="aspect-square bg-stone-50 relative overflow-hidden">
                      <img 
                        src="https://lh3.googleusercontent.com/aida-public/AB6AXuBsRmuef2oH4srUsQl77SBfVt3ZjPSJoP3fr3Wsr-JyWvmZMG_CmLW8SXUo5kfXP__U9GPvajLkirusOq7YMmgf4mi9kBi9vERj9uSidn3UBLLVTERE0UnGUx4GLlPS0Gj3mRVCTLTb9YXGBzP3WvDQk2i7hG34g-AcOxZLHdIOl4dY7Y7xDq_VF_8zxX79BM_WMfGpUiNMNAoGaofxgQ97R0CVzST0EYgSaPlwf3Hz-cXY-UnpWZgLuw" 
                        alt={t.home.items.coverAlt} 
                        className="card-img w-full h-full object-cover"
                      />
                    </div>
                    <div className="p-5 flex-1 flex flex-col justify-between">
                      <div>
                        <div className="flex justify-between items-start gap-1 mb-1">
                          <h3 className="font-serif font-black text-stone-800 text-sm line-clamp-1">{t.home.items.coverName}</h3>
                          <span className="text-xs font-bold font-mono text-stone-500 whitespace-nowrap">{displayVnd(prices["passport-cover"] || "450000", currentLanguage) ?? t.home.askPrice}</span>
                        </div>
                        <p className="text-xs text-stone-500 line-clamp-2">{t.home.items.coverDesc}</p>
                      </div>

                    </div>
                  </div>

                  {/* Item 3: Custom Commemorative Keepsake */}
                  <div data-reveal="" style={{ '--reveal-delay': '240ms' } as React.CSSProperties} className="card-lift bg-white rounded-2xl border border-hong-phan/40 overflow-hidden flex flex-col shadow-sm">
                    <div className="aspect-square bg-stone-50 relative overflow-hidden">
                      <img 
                        src="https://lh3.googleusercontent.com/aida-public/AB6AXuBk3jlqdfqWIWF_6cyp6KQigFgz4Dw208rFdgN-KTeAegaaKFuwXIvKVlBIrTOS3whxvXY9rBzGDD_KLJRpFo9ILvYTX7w2aq0hk7LjKt90NFg7Fe9_-U7TbsVymDSpVYp6op9gqkkuIVzASYOEAN6B8a8JmBfoF2mhsgH00NYCjEErWLGBFZVLblOK0QP5qZXHaUREtnzjwBE8WVXpevvZJnVlLOm8CjKzLZeisZCE6h2fzDhZCHnv_Q" 
                        alt={t.home.items.boxAlt} 
                        className="card-img w-full h-full object-cover"
                      />
                    </div>
                    <div className="p-5">
                      <div className="flex justify-between items-start gap-1 mb-1">
                        <h3 className="font-serif font-black text-stone-800 text-sm line-clamp-1">{t.home.items.boxName}</h3>
                        <span className="text-xs font-bold font-mono text-stone-500 whitespace-nowrap">{t.home.askPrice}</span>
                      </div>
                      <p className="text-xs text-stone-500 line-clamp-2">{t.home.items.boxDesc}</p>
                    </div>
                  </div>
                </div>
              </section>

          </div>

          {/* ========================================================= */}
          {/* SCREEN 2: COLLECTIONS PAGE (Màn hình 2)                    */}
          {/* ========================================================= */}
          <div style={{ display: activeScreen === 'collections' ? 'block' : 'none' }}>
            <div className="p-6 md:p-10 space-y-10 screen-enter">
              
              {/* Header block */}
              <div className="text-center max-w-2xl mx-auto space-y-4">
                <span className="inline-block px-3 py-1 border border-hong-phan bg-hong-nhat text-hong-sen rounded-full text-[10px] font-bold uppercase tracking-widest">
                  {t.collections.eyebrow}
                </span>
                <h1 className="font-serif text-3xl md:text-4xl font-black leading-tight">
                  {t.collections.title}
                </h1>
                <p className="text-stone-500 text-sm">
                  {t.collections.description}
                </p>
              </div>

              {/* Region filter removed: collection items are now driven by the
                  admin-managed data via /api/v1/collections. Showing every item
                  below so the storefront always mirrors the admin catalog. */}

              {/* Product list */}
              <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                {products
                  .map((prod: CatalogItem, idx: number) => {
                    const priceVal = displayVnd(prices[prod.id] || prod.price, currentLanguage) ?? t.home.askPrice;
                    return (
                      <article 
                        key={prod.id} 
                        data-testid="product-card" /* hợp đồng với e2e/showcase.spec.ts — đừng xoá */
                        data-reveal=""
                        style={{ '--reveal-delay': `${(idx % 2) * 120}ms` } as React.CSSProperties}
                        className="card-lift bg-white border border-hong-phan/40 rounded-2xl overflow-hidden shadow-sm flex flex-col"
                      >
                        <div className="relative h-[240px] bg-stone-50 overflow-hidden">
                          <img 
                            src={prod.image || prod.imageUrl || 'https://images.unsplash.com/photo-1558618666-fcd25c85cd64?w=400'} 
                            alt={prod.title || prod.name} 
                            className="card-img w-full h-full object-cover"
                          />
                          
                          {prod.badge && (
                            <div className="absolute top-3 right-3 bg-hong-sen text-white px-2.5 py-1 rounded-full text-[9px] font-bold">
                              {(currentLanguage === "vi" && prod.badgeVi) || (prod.badge === "Featured" ? t.collections.featured : prod.badge)}
                            </div>
                          )}
                        </div>
                        <div className="p-5">
                          <div className="flex justify-between items-start gap-2 mb-1.5">
                            <h3 data-testid="product-title" className="font-serif font-bold text-stone-800 text-sm md:text-base leading-tight">
                              {currentLanguage === "vi" ? (prod.vietnameseTitle || prod.name) : (prod.title || prod.name)}
                            </h3>
                            <span data-testid="product-price" className="text-xs md:text-sm font-bold font-mono text-stone-600 shrink-0">{priceVal}</span>
                          </div>
                          <p className="text-xs text-stone-500 leading-relaxed">{(currentLanguage === "vi" && prod.descVi) || prod.desc || prod.description}</p>
                        </div>
                      </article>
                    );
                  })}
              </div>

            </div>
          </div>

          {/* ========================================================= */}
          {/* SCREEN 3: AI PASSPORT (Màn hình 4) — requires auth         */}
          {/* ========================================================= */}
          {activeScreen === "passport" && !user && (
            <div className="flex flex-col items-center justify-center min-h-[480px] p-10 screen-enter text-center gap-6">
              <div className="w-20 h-20 rounded-full bg-amber-50 border-2 border-amber-200 flex items-center justify-center">
                <Lock className="w-9 h-9 text-amber-700" />
              </div>
              <div className="space-y-2 max-w-xs">
                <h2 className="font-serif text-2xl font-bold text-stone-800">{t.gates.passportTitle}</h2>
                <p className="text-stone-500 text-sm leading-relaxed">{t.gates.passportDesc}</p>
              </div>
              <button
                onClick={() => { setAuthMode("login"); setAuthError(""); setAuthSuccess(""); setActiveScreen("auth"); }}
                className="px-8 py-3 rounded-full text-sm font-bold text-white shadow-lg hover:scale-105 transition-all"
                style={{ backgroundColor: brandTheme.primaryColor }}
              >
                {t.ui.signInNow}
              </button>
            </div>
          )}
          {activeScreen === "passport" && user && (
            <PassportView />
          )}

          {/* ========================================================= */}
          {/* SCREEN 4: 3D ASSISTANT CHAT SCREEN (Màn hình 3)            */}
          {/* ========================================================= */}
          {activeScreen === "assistant" && (!user?.isRegistered || chatBlocked) && (
            <div className="flex flex-col items-center justify-center min-h-[480px] p-10 screen-enter text-center gap-6">
              <div className="w-20 h-20 rounded-full bg-emerald-50 border-2 border-emerald-200 flex items-center justify-center">
                <Bot className="w-9 h-9 text-emerald-700" />
              </div>
              <div className="space-y-2 max-w-sm">
                <h2 className="font-serif text-2xl font-bold text-stone-800">{t.gates.guideTitle}</h2>
                <p className="text-stone-500 text-sm leading-relaxed">
                  {!user?.isRegistered 
                    ? t.gates.guideSignInDesc
                    : t.gates.guideNoDollDesc
                  }
                </p>
              </div>
              <button
                onClick={() => { 
                  if (!user?.isRegistered) {
                    setAuthMode("login"); setActiveScreen("auth");
                  } else {
                    setShowQRScanner(true);
                  }
                }}
                className="px-8 py-3 rounded-full text-sm font-bold text-white shadow-lg hover:scale-105 transition-all"
                style={{ backgroundColor: brandTheme.primaryColor }}
              >
                {!user?.isRegistered ? t.ui.signInNow : t.ui.scanQrNow}
              </button>
            </div>
          )}
          {activeScreen === "assistant" && user && !chatBlocked && (
            <div className="relative w-full h-[calc(100vh-80px)] min-h-[640px] overflow-hidden screen-enter">

              <CompanionPanel />

            </div>
          )}

          {/* ========================================================= */}
          {/* SCREEN 5: CONTACT PAGE (Màn hình 1)                        */}
          {/* ========================================================= */}
          {activeScreen === "contact" && (
            <div className="p-6 md:p-10 grid grid-cols-1 md:grid-cols-12 gap-8 screen-enter">
              
              {/* Left Column: Contact details and map */}
              <div className="md:col-span-5 space-y-6">
                <div className="space-y-3">
                  <h1 className="font-serif text-3xl font-black text-stone-800 leading-tight">
                    {t.contactTitle}
                  </h1>
                  <p className="text-stone-500 text-xs md:text-sm leading-relaxed">
                    {t.contactPage.intro}
                  </p>
                </div>

                <div className="space-y-4 bg-white p-5 rounded-xl border border-stone-200/80 shadow-sm text-xs text-stone-600">
                  <div className="flex items-start gap-3">
                    <Mail className="w-4 h-4 text-amber-700 shrink-0 mt-0.5" />
                    <div>
                      <h4 className="font-bold text-stone-800">{t.contactPage.emailUs}</h4>
                      <a href="mailto:hello@vitale.vn" className="hover:underline text-stone-500">hello@vitale.vn</a>
                    </div>
                  </div>
                  <div className="flex items-start gap-3">
                    <Phone className="w-4 h-4 text-amber-700 shrink-0 mt-0.5" />
                    <div>
                      <h4 className="font-bold text-stone-800">{t.contactPage.callUs}</h4>
                      <p className="text-stone-500">{t.contactPage.phone}</p>
                    </div>
                  </div>
                  <div className="flex items-start gap-3">
                    <MapPin className="w-4 h-4 text-amber-700 shrink-0 mt-0.5" />
                    <div>
                      <h4 className="font-bold text-stone-800">{t.contactPage.visitUs}</h4>
                      <p className="text-stone-500">{t.contactPage.address}</p>
                    </div>
                  </div>
                </div>

                {/* Minimalist Map placeholder with image URL */}
                <div className="rounded-xl overflow-hidden border border-stone-200/80 aspect-[16/10] relative bg-stone-100 shadow-sm">
                  <img 
                    src="https://lh3.googleusercontent.com/aida-public/AB6AXuDwJPCe7b2NUrzKQA06077SFvEoidCMaE8JueIH24Nc7iFA83TbNIOOAZhHXy7tZWGcqwLPjmUtEn3pA1_E9jBGa1FkqyMrV4GoFHrORQlzF75D70I4rJLmKEJun_ZLMpnrG_Q0PKIiXgr46PB6_wVsbUjM7srbtvNACyA3GLH-XojA1PzaC-q96QLjqV_qCCEJCgxwhf0WGBard2eaV8YSGcVeXjtU86LOwM68kNPYIU-orzx8w45Erw" 
                    alt={t.contactPage.mapAlt} 
                    className="w-full h-full object-cover opacity-90"
                  />
                  <div className="absolute inset-0 flex items-center justify-center">
                    <div className="bg-white rounded-full p-2.5 shadow-lg border border-stone-200 animate-bounce">
                      <MapPin className="w-5 h-5 text-red-600 fill-red-100" />
                    </div>
                  </div>
                </div>
              </div>

              {/* Right Column: Inquiry Form card */}
              <div className="md:col-span-7">
                <div className="bg-white rounded-xl border border-stone-200 p-6 md:p-8 shadow-md">
                  <h2 className="font-serif text-lg font-bold text-stone-800 mb-6 border-b pb-2">
                    {t.inquiryTitle}
                  </h2>
                  
                  <form onSubmit={handleContactSubmit} noValidate className="space-y-4 text-xs text-stone-600">
                    <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                      <div className="space-y-1">
                        <label className="font-bold text-stone-700 block">{t.fullname}</label>
                        <input
                          type="text"
                          required
                          value={contactForm.name}
                          onChange={(e) => setContactForm({ ...contactForm, name: e.target.value })}
                          placeholder={t.contactPage.namePlaceholder}
                          className="w-full border-b-2 border-stone-200 focus:border-amber-600 py-2 focus:outline-none bg-transparent transition-all"
                        />
                      </div>
                      <div className="space-y-1">
                        <label className="font-bold text-stone-700 block">{t.emailAddr}</label>
                        <input
                          type="email"
                          required
                          value={contactForm.email}
                          onChange={(e) => setContactForm({ ...contactForm, email: e.target.value })}
                          placeholder={t.contactPage.emailPlaceholder}
                          className="w-full border-b-2 border-stone-200 focus:border-amber-600 py-2 focus:outline-none bg-transparent transition-all"
                        />
                      </div>
                    </div>

                    <div className="space-y-1">
                      <label className="font-bold text-stone-700 block">{t.contactPage.inquiryType}</label>
                      <select
                        value={contactForm.type}
                        onChange={(e) => setContactForm({ ...contactForm, type: e.target.value })}
                        className="w-full border-b-2 border-stone-200 focus:border-amber-600 py-2 focus:outline-none bg-transparent"
                      >
                        <option value="general">{t.contactPage.types.general}</option>

                        <option value="press">{t.contactPage.types.press}</option>
                        <option value="support">{t.contactPage.types.support}</option>
                      </select>
                    </div>

                    <div className="space-y-1">
                      <label className="font-bold text-stone-700 block">{t.message}</label>
                      <textarea
                        required
                        value={contactForm.message}
                        onChange={(e) => setContactForm({ ...contactForm, message: e.target.value })}
                        placeholder={t.contactPage.messagePlaceholder}
                        rows={3}
                        className="w-full border-b-2 border-stone-200 focus:border-amber-600 py-2 focus:outline-none bg-transparent resize-none leading-relaxed"
                      />
                    </div>

                    <button
                      type="submit"
                      disabled={contactSubmitted}
                      className="px-6 py-3 rounded-full text-white font-bold tracking-wider transition-all hover:scale-103 active:scale-97 shadow-md flex items-center justify-center gap-1.5 self-start"
                      style={{ backgroundColor: brandTheme.primaryColor }}
                    >
                      <span>{t.sendBtn}</span>
                      <ArrowRight className="w-3.5 h-3.5" />
                    </button>
                  </form>
                </div>
              </div>

            </div>
          )}

          {/* ========================================================= */}
          {/* SCREEN 6: AUTHENTICATION PAGE (Màn hình 5)                  */}
          {/* ========================================================= */}
          {activeScreen === "auth" && (
            <div className="min-h-[480px] flex items-center justify-center p-6 relative">
              
              {/* Subtle stationery overlay background */}
              <div 
                className="absolute inset-0 bg-cover bg-center opacity-10"
                style={{ 
                  backgroundImage: "url('https://lh3.googleusercontent.com/aida-public/AB6AXuArR9QwkuswMHklXS9n8-WJ1AQv0c94IkOPyayApl-YSNbz29fX4c01Ta_K-hK4D1ffFz0kH6I6zOkflvdUF_ouqnwlaOE3YvDN5S5G6n_EB3yStIEd9nRc38-K5SyXkxwvA2dIGCnuw6S-RmXbgTJTGxO8itgGOCFIT5-VP6ZRzEDqBLu19Uk0yQ0V2uAvQ4fZQ1ysS7ls0DeB8MCdCkaiCRshzJ0QtWDCMIUZFJp3VsehH-Jh3xhvBA')" 
                }}
              />

              <div className="bg-white rounded-2xl border border-stone-200/80 p-8 max-w-sm w-full shadow-2xl relative z-10 transition-all text-xs text-stone-600 space-y-6">
                
                {/* Auth Mode Tabs */}
                <div className="flex border-b border-stone-100 pb-2">
                  <button 
                    onClick={() => { 
                      setAuthMode("login"); 
                      setAuthError(""); 
                      setAuthSuccess(""); 
                      setAuthEmail(""); 
                      setAuthPassword(""); 
                      setAuthFullName(""); 
                    }}
                    className={`flex-1 text-center font-bold pb-2 transition-colors ${
                      authMode === "login" ? "text-amber-800 border-b-2 border-amber-800" : "text-stone-400"
                    }`}
                    style={{ color: authMode === "login" ? brandTheme.secondaryColor : "#9ca3af", borderColor: brandTheme.secondaryColor }}
                  >
                    {t.auth.loginBtn}
                  </button>
                  <button 
                    onClick={() => { 
                      setAuthMode("register"); 
                      setAuthError(""); 
                      setAuthSuccess(""); 
                      setAuthEmail(""); 
                      setAuthPassword(""); 
                      setAuthFullName(""); 
                    }}
                    className={`flex-1 text-center font-bold pb-2 transition-colors ${
                      authMode === "register" ? "text-amber-800 border-b-2 border-amber-800" : "text-stone-400"
                    }`}
                    style={{ color: authMode === "register" ? brandTheme.secondaryColor : "#9ca3af", borderColor: brandTheme.secondaryColor }}
                  >
                    {t.auth.registerBtn}
                  </button>
                </div>

                <div className="text-center">
                  <h2 className="font-serif text-xl font-bold text-stone-800">
                    {authMode === "login" ? t.auth.welcomeBack : t.auth.joinJourney}
                  </h2>
                  <p className="text-stone-400 mt-1 text-[11px]">
                    {authMode === "login" ? t.auth.loginSubtitle : t.auth.registerSubtitle}
                  </p>
                </div>

                <form onSubmit={handleEmailAuthSubmit} noValidate className="space-y-4">
                  
                  {/* Status Messages */}
                  {authError && (
                    <div className="bg-red-50 text-red-600 p-2 text-[10px] rounded border border-red-200">
                      {authError}
                    </div>
                  )}
                  {authSuccess && (
                    <div className="bg-emerald-50 text-emerald-600 p-2 text-[10px] rounded border border-emerald-200">
                      {authSuccess}
                    </div>
                  )}

                  {/* Social Login Buttons */}
                  <div className="grid grid-cols-2 gap-3 mb-6">
                    <GoogleLoginButton label="Google" />
                    <FacebookLoginButton label="Facebook" />
                  </div>
                  
                  <div className="relative flex items-center py-2 mb-4">
                    <div className="flex-grow border-t border-stone-200"></div>
                    <span className="flex-shrink-0 mx-4 text-stone-400 text-[10px] uppercase font-bold">{t.auth.orUseEmail}</span>
                    <div className="flex-grow border-t border-stone-200"></div>
                  </div>
                  {authMode === "register" && (
                    <div className="space-y-1">
                      <label className="font-bold text-stone-700 block">{t.auth.fullNameLabel}</label>
                      <input 
                        type="text" 
                        required 
                        value={authFullName}
                        onChange={(e) => { setAuthFullName(e.target.value); setAuthError(""); }}
                        placeholder={t.auth.fullNamePlaceholder} 
                        className="w-full bg-stone-50 border-0 border-b-2 border-stone-200 focus:border-amber-600 px-3 py-2 rounded focus:outline-none focus:bg-white text-xs"
                      />
                    </div>
                  )}

                  <div className="space-y-1">
                    <label className="font-bold text-stone-700 block">{t.auth.emailLabel}</label>
                    <input 
                      type="email" 
                      required 
                      value={authEmail}
                      onChange={(e) => { setAuthEmail(e.target.value); setAuthError(""); }}
                      placeholder={t.auth.emailPlaceholder} 
                      className="w-full bg-stone-50 border-0 border-b-2 border-stone-200 focus:border-amber-600 px-3 py-2 rounded focus:outline-none focus:bg-white text-xs"
                    />
                  </div>

                  <div className="space-y-1">
                    <div className="flex justify-between items-center">
                      <label className="font-bold text-stone-700 block">{t.auth.passwordLabel}</label>
                      {authMode === "login" && (
                        <button 
                          type="button" 
                          onClick={() => router.push('/auth/forgot-password')} 
                          className="text-[10px] text-stone-500 hover:text-amber-700 hover:underline"
                        >
                          {t.auth.forgotPasswordText}
                        </button>
                      )}
                    </div>
                    <input 
                      type="password" 
                      required 
                      value={authPassword}
                      onChange={(e) => { setAuthPassword(e.target.value); setAuthError(""); }}
                      placeholder={t.auth.passwordPlaceholder} 
                      className="w-full bg-stone-50 border-0 border-b-2 border-stone-200 focus:border-amber-600 px-3 py-2 rounded focus:outline-none focus:bg-white text-xs"
                    />
                  </div>

                  <button
                    type="submit"
                    disabled={authLoading}
                    className="w-full text-white font-bold py-3 mt-4 rounded-full transition-all hover:scale-102 active:scale-98 shadow-md disabled:opacity-50 flex items-center justify-center gap-2"
                    style={{ backgroundColor: brandTheme.primaryColor }}
                  >
                    {authLoading && <div className="w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin" />}
                    {authMode === "login" ? t.auth.loginBtn : t.auth.registerBtn}
                  </button>
                </form>

                <div className="text-center pt-2">
                  <span className="text-[10px] text-stone-400">
                    {authMode === "login" ? t.auth.noAccount + " " : t.auth.hasAccount + " "}
                    <button 
                      onClick={() => { 
                        setAuthMode(authMode === "login" ? "register" : "login"); 
                        setAuthError(""); 
                        setAuthSuccess(""); 
                        setAuthEmail(""); 
                        setAuthPassword(""); 
                        setAuthFullName(""); 
                      }}
                      className="font-bold hover:underline"
                      style={{ color: brandTheme.secondaryColor }}
                    >
                      {authMode === "login" ? t.auth.registerBtn : t.auth.loginBtn}
                    </button>
                  </span>
                </div>

              </div>

            </div>
          )}

          {/* ========================================================= */}
          {/* SCREEN: USER PROFILE                                        */}
          {/* ========================================================= */}
          {activeScreen === ("profile" as ActiveScreen) && user && (
            <div className="p-6 md:p-10 screen-enter max-w-2xl mx-auto w-full">
              {/* Profile hero */}
              <div className="bg-gradient-to-br from-amber-50 via-stone-50 to-stone-100 rounded-3xl border border-stone-200 p-8 mb-6 flex flex-col items-center gap-4 shadow-sm">
                {user.avatar ? (
                  <img src={user.avatar} alt={t.profilePage.avatarAlt} className="w-24 h-24 rounded-full object-cover ring-4 ring-amber-200 shadow-lg" />
                ) : (
                  <div className="w-24 h-24 rounded-full bg-amber-700 flex items-center justify-center text-white font-serif font-black text-3xl shadow-lg">
                    {user.email[0].toUpperCase()}
                  </div>
                )}
                <div className="text-center">
                  <h1 className="font-serif text-2xl font-black text-stone-800">{profileFullName || user.email.split('@')[0]}</h1>
                  <p className="text-stone-500 text-sm mt-0.5">{user.email}</p>
                </div>
              </div>

              
              {/* Profile Edit Forms */}
              <div className="space-y-6">
                <div className="bg-white rounded-3xl border border-stone-200 p-6 md:p-8 shadow-sm">
                  <h2 className="text-lg font-serif font-black text-stone-800 mb-4">{t.profile_alt.accountInfo}</h2>
                  
                  {!user.isRegistered ? (
                    <div className="bg-amber-50 rounded-2xl p-6 text-center">
                      <p className="text-stone-700 font-medium mb-4">
                        {t.profilePage.guestNotice}
                      </p>
                      <button
                        onClick={() => { setActiveScreen("auth"); setAuthMode("register"); }}
                        className="px-6 py-2 bg-amber-600 text-white rounded-full font-bold hover:bg-amber-700 transition-colors"
                      >
                        {t.profilePage.signUpOrIn}
                      </button>
                    </div>
                  ) : (
                    <>
                      <form onSubmit={handleUpdateProfile} noValidate className="space-y-4 mb-8">
                    {updateProfileMessage.text && (
                      <div className={`p-3 rounded-xl mb-4 text-sm font-medium ${updateProfileMessage.type === 'success' ? 'bg-emerald-50 text-emerald-700' : 'bg-red-50 text-red-600'}`}>
                        {updateProfileMessage.text}
                      </div>
                    )}
                    <div>
                      <label className="block text-xs font-bold uppercase tracking-wider text-stone-500 mb-1.5">{t.profile_alt.fullName}</label>
                      <input 
                        type="text" 
                        value={profileFullName}
                        onChange={(e) => setProfileFullName(e.target.value)}
                        className="w-full px-4 py-3 bg-white border border-stone-300 rounded-xl text-sm font-semibold text-stone-900 focus:outline-none focus:ring-2 focus:ring-amber-500 focus:border-amber-500 transition-all shadow-sm"
                        placeholder={t.profilePage.namePlaceholder}
                      />
                    </div>
                    <div>
                      <label className="block text-xs font-bold uppercase tracking-wider text-stone-500 mb-1.5">{t.auth?.emailLabel || "Email"}</label>
                      <input 
                        type="text" 
                        value={user.email}
                        disabled
                        className="w-full px-4 py-3 bg-stone-100 border border-stone-200 rounded-xl text-sm text-stone-500 cursor-not-allowed"
                      />
                    </div>
                    <button 
                      type="submit" 
                      disabled={profileLoading}
                      className="px-6 py-2.5 bg-stone-800 text-white text-sm font-bold rounded-full hover:bg-stone-900 transition-colors disabled:opacity-50"
                    >
                      {profileLoading ? "..." : t.profile_alt.updateInfo}
                    </button>
                  </form>

                  {profileHasPassword && (
                    <>
                      <div className="h-px bg-stone-100 mb-6"></div>

                      <form onSubmit={handleChangePassword} noValidate className="space-y-4">
                        <h3 className="text-sm font-bold text-stone-800 mb-2">{t.profile_alt.changePassword}</h3>
                        
                        {changePasswordMessage.text && (
                          <div className={`p-3 rounded-xl mb-4 text-sm font-medium ${changePasswordMessage.type === 'success' ? 'bg-emerald-50 text-emerald-700' : 'bg-red-50 text-red-600'}`}>
                            {changePasswordMessage.text}
                          </div>
                        )}
                        <div>
                          <label className="block text-xs font-bold uppercase tracking-wider text-stone-500 mb-1.5">{t.profile_alt.currentPassword}</label>
                          <input 
                            type="password" 
                            value={profileCurrentPassword}
                            onChange={(e) => setProfileCurrentPassword(e.target.value)}
                            className="w-full px-4 py-3 bg-stone-50 border border-stone-200 rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-amber-500 focus:bg-white transition-all"
                            placeholder="••••••••"
                          />
                        </div>
                        <div>
                          <label className="block text-xs font-bold uppercase tracking-wider text-stone-500 mb-1.5">{t.profile_alt.newPassword}</label>
                          <input 
                            type="password" 
                            value={profileNewPassword}
                            onChange={(e) => setProfileNewPassword(e.target.value)}
                            className="w-full px-4 py-3 bg-stone-50 border border-stone-200 rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-amber-500 focus:bg-white transition-all"
                            placeholder="••••••••"
                          />
                          <p className="text-xs text-stone-500 mt-2">{t.profilePage.passwordHint}</p>
                        </div>
                        <button 
                          type="submit" 
                          disabled={profileLoading}
                          className="px-6 py-2.5 bg-amber-600 text-white text-sm font-bold rounded-full hover:bg-amber-700 transition-colors disabled:opacity-50"
                        >
                          {profileLoading ? "..." : t.profile_alt.changePassword}
                        </button>
                      </form>
                    </>
                  )}
                  </>
                  )}
                </div>
              </div>
            </div>
          )}

        </div>

        {activeScreen !== "assistant" && (
          <SiteFooter
            t={t}
            onContact={() => setActiveScreen("contact")}
            onInfo={(label) => triggerToast(`ViTale: ${label}`)}
          />
        )}

        {showQRScanner && (
          <QRScanner 
            onScanSuccess={async (code) => {
              if (isProcessingQR.current) return;
              isProcessingQR.current = true;
              try {
                triggerToast(t.toasts.verifyingDoll);
                const res = await gamificationApi.claimDoll(code);
                if (res.success) {
                  const bonusText = res.retroactiveBonusAwarded ? format(t.toasts.retroBonus, { xp: res.xpAwarded }) : "";
                  triggerToast(`🎉 ${format(t.toasts.dollCollected, { name: res.dollName })}${bonusText}`);
                  setChatBlocked(false);
                }
              } catch (e) {
                triggerToast(format(t.ui.errorWithMessage, { message: getErrorMessage(e) }));
              } finally {
                setShowQRScanner(false);
                isProcessingQR.current = false;
              }
            }}
            onClose={() => setShowQRScanner(false)}
          />
        )}
      </div>
    );
  }






