'use client';
import React, { useState, useEffect, useRef } from "react";
import { ActiveScreen, ViewMode, HeritageNode, HeritageEdge, BrandTheme } from "../types";
import { useLanguage } from "../context/LanguageContext";
import { useChat } from "@/context/ChatContext";
import { getTranslation, type Language, tr, format } from "../lib/i18n";
import { useDocumentTitle } from "../lib/useDocumentTitle";
import { userMessage as userErrorMessage } from "../lib/userError";
import DollsScreen from "./dolls/DollsScreen";
import ContactScreen from "./contact/ContactScreen";
import { useRouter } from 'next/navigation';
import { dollsApi } from "../lib/api";
import { hasPendingClaim, parseClaimInput } from "../lib/pendingClaim";
import { claimToken, goToAssistant } from "./dolls/PendingClaimRunner";
import PassportView from './PassportView';
import { SiteHeader } from './site/SiteHeader';
import { SiteFooter } from './site/SiteFooter';
import { RevealObserver } from './site/RevealObserver';
import { JourneyLanding } from './journey/JourneyLanding';
import type { SiteLanguage } from './site/LanguageSwitch';
import { pathFor } from '../lib/routes';

import {
  Mail,
  Phone,
  MapPin,
  ArrowRight,
  CheckCircle,
  Lock,
  Bot,
} from "lucide-react";
import QRScanner from "./QRScanner";
import { useAuth } from "../context/AuthContext";
import GoogleLoginButton from "./auth/GoogleLoginButton";
import FacebookLoginButton from "./auth/FacebookLoginButton";
import { CompanionPanel } from "./Chat/CompanionPanel";
import AuthScreen from "./auth/AuthScreen";
import ProfileScreen from "./auth/ProfileScreen";
import { Toast } from "./ui/Toast";

interface CanvasProps {
  activeScreen: ActiveScreen;
  setActiveScreen: (screen: ActiveScreen) => void;
  nodes: HeritageNode[];
  edges: HeritageEdge[];
  setNodes: React.Dispatch<React.SetStateAction<HeritageNode[]>>;
  setEdges: React.Dispatch<React.SetStateAction<HeritageEdge[]>>;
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
  brandTheme,
  onSimulateQrScan
}: CanvasProps) {
  // Local active states for filters inside Collections screen
  const [selectedRegion, setSelectedRegion] = useState<string>("All");
  const [selectedMaterial, setSelectedMaterial] = useState<string>("All");

  const { language: currentLanguage, setLanguage: setCurrentLanguage } = useLanguage();
  const [toastMessage, setToastMessage] = useState<string | null>(null);
  const { user, logout } = useAuth();
  const [showQRScanner, setShowQRScanner] = useState(false);
  const isProcessingQR = useRef(false);
  const [chatBlocked, setChatBlocked] = useState(true);
  const [claimNotice, setClaimNotice] = useState(false);
  const { setLanguage: setChatLanguage, refreshQuota } = useChat();

  const triggerToast = (msg: string) => {
    setToastMessage(msg);
    setTimeout(() => setToastMessage(null), 4000);
  };

  // V12: chặn chat khi chưa sở hữu búp bê nào — nguồn sự thật là /me/dolls.
  useEffect(() => {
    if (activeScreen !== "assistant" || !user) return;
    dollsApi.mine().then(r => setChatBlocked(r.dolls.length === 0)).catch(() => setChatBlocked(true));
  }, [activeScreen, user]);

  // V26: refresh quota chat khi mở màn Trợ lý.
  const { quota: chatQuota } = useChat();
  useEffect(() => {
    if (activeScreen === "assistant") void refreshQuota();
  }, [activeScreen, refreshQuota]);

  // V11: ?reason=claim / mã chờ ⇒ dải thông báo trên form đăng nhập; ?scan=1 ⇒ mở máy quét (nút của /scan).
  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    if (activeScreen === "auth") {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- query & localStorage chỉ đọc được sau khi mount
      setClaimNotice(params.get("reason") === "claim" || hasPendingClaim());
    }
    if (activeScreen === "assistant" && params.get("scan") === "1") {
      setShowQRScanner(true);
    }
  }, [activeScreen]);

  // Tiêu đề tab theo ngôn ngữ (D10-P09). Trang chi tiết búp bê tự đặt tên nàng — không ghi đè.
  // Màn Búp bê tự đặt tiêu đề (DollsScreen, nhận isActive) ⇒ ở đây chỉ lo các màn còn lại.
  useDocumentTitle(activeScreen === 'collections' ? null : tr(currentLanguage === 'vi' ? 'vi' : 'en').siteTitle);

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

    triggerToast(format(t.toasts.passportActivated, { item: itemName, place: nodeId.toUpperCase() }));
  };

  const t = getTranslation(currentLanguage as Language);

  const unlockedCount = nodes.filter(n => n.status === "unlocked").length;

  return (
    <div 
      className="w-full min-h-screen flex flex-col relative"
    >
      
      {/* Dynamic Toast Feedback Notification — V23: glass-strong, góc dưới phải/giữa */}
      <Toast message={toastMessage} onDismiss={() => setToastMessage(null)} />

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
          setActiveScreen("auth");
        }}
        onOpenProfile={() => setActiveScreen("profile")}
        onScanDoll={() => setShowQRScanner(true)}
        onLogout={async () => {
          // V3-06 (E1): đăng xuất ⇒ Khám phá; replace + tải lại để Back không còn thấy dữ liệu cá nhân trong bộ nhớ.
          // V3-09: xoá dữ liệu cục bộ liên quan tài khoản (lịch sử chat, mã QR chờ, cache quota, JWT cũ) — máy dùng chung.
          try { localStorage.removeItem('vitale_chat_sessions_v1'); } catch { /* private mode */ }
          try { localStorage.removeItem('vitale:pendingClaim'); } catch { /* private mode */ }
          try { sessionStorage.removeItem('vitale:serverQuota'); } catch { /* private mode */ }
          try { sessionStorage.removeItem('vitale:pendingChat'); } catch { /* private mode */ }
          try { localStorage.removeItem('vitale_jwt'); } catch { /* private mode */ }
          await logout();
          window.location.replace(pathFor(currentLanguage, 'home'));
        }}
        t={t}
        overlay={activeScreen === 'home'}
      />

        {/* Outer content container inside preview window */}
        <div className="flex-1 scroll-smooth">
          
          {/* ========================================================= */}
          {/* SCREEN 1: HOME PAGE (Màn hình 6)                          */}
          {/* ========================================================= */}
          {/* Trang chủ "Hành trình qua Việt Nam" (D9) — chỉ gắn khi đang ở Home để ScrollTrigger đo đúng */}
          {activeScreen === 'home' && <JourneyLanding t={t} onNavigate={setActiveScreen} />}

          {/* ========================================================= */}
          {/* SCREEN 2: COLLECTIONS PAGE (Màn hình 2)                    */}
          {/* ========================================================= */}
          <div style={{ display: activeScreen === 'collections' ? 'block' : 'none' }}>
            <DollsScreen
              t={t}
              language={currentLanguage}
              isActive={activeScreen === 'collections'}
              onNavigate={(screen, params) => {
                setActiveScreen(screen as ActiveScreen);
                // params (vd topic, doll) sẽ do useEffect URL-sync xử lý; ở đây chỉ đổi màn.
                void params;
              }}
            />
          </div>

          {/* ========================================================= */}
          {/* SCREEN 3: DIGITAL PASSPORT (Màn hình 4) — requires auth         */}
          {/* ========================================================= */}
          {activeScreen === "passport" && !user?.isRegistered && (
            <div className="flex flex-col items-center justify-center min-h-[480px] p-10 screen-enter text-center gap-6">
              <div className="w-20 h-20 rounded-full bg-amber-50 border-2 border-amber-200 flex items-center justify-center">
                <Lock className="w-9 h-9 text-amber-700" />
              </div>
              <div className="space-y-2 max-w-xs">
                <h2 className="font-serif text-2xl font-bold text-stone-800">{t.gates.passportTitle}</h2>
                <p className="text-stone-500 text-sm leading-relaxed">{t.gates.passportDesc}</p>
              </div>
              <button
                onClick={() => { setActiveScreen("auth"); }}
                className="px-8 py-3 rounded-full text-sm font-bold text-white shadow-lg hover:scale-105 transition-all"
                style={{ backgroundColor: brandTheme.primaryColor }}
              >
                {t.ui.signInNow}
              </button>
            </div>
          )}
          {activeScreen === "passport" && user?.isRegistered && (
            <PassportView />
          )}

          {/* ========================================================= */}
          {/* SCREEN 4: 3D ASSISTANT CHAT SCREEN (Màn hình 3)            */}
          {/* ========================================================= */}
          {/* V3-08 (E1): Trợ lý mở cho mọi người — khách thấy 3 chip demo + ô nhập khoá; quota/guest đã xử lý bằng GuestDemo + GuestQuotaBanner + GuestLockOverlay. */}
          {activeScreen === "assistant" && chatBlocked && user?.isRegistered && (
            <div className="flex flex-col items-center justify-center min-h-[480px] p-10 screen-enter text-center gap-6">
              <div className="w-20 h-20 rounded-full bg-emerald-50 border-2 border-emerald-200 flex items-center justify-center">
                <Bot className="w-9 h-9 text-emerald-700" />
              </div>
              <div className="space-y-2 max-w-sm">
                <h2 className="font-serif text-2xl font-bold text-stone-800">{t.gates.guideTitle}</h2>
                <p className="text-stone-500 text-sm leading-relaxed">{t.gates.guideNoDollDesc}</p>
              </div>
              <button
                onClick={() => setShowQRScanner(true)}
                className="px-8 py-3 rounded-full text-sm font-bold text-white shadow-lg hover:scale-105 transition-all"
                style={{ backgroundColor: brandTheme.primaryColor }}
              >
                {t.ui.scanQrNow}
              </button>
            </div>
          )}
          {activeScreen === "assistant" && (!user?.isRegistered || !chatBlocked) && (
            <div className="relative w-full h-[calc(100vh-80px)] min-h-[640px] overflow-hidden screen-enter">

              <CompanionPanel />

            </div>
          )}

          {/* ========================================================= */}
          {/* SCREEN 5: CONTACT PAGE — V14: dùng component ContactScreen */}
          {activeScreen === "contact" && <ContactScreen />}
          {/* ========================================================= */}
          {activeScreen === "auth" && (
            <AuthScreen
              brandTheme={brandTheme}
              setActiveScreen={setActiveScreen}
              claimNotice={claimNotice}
            />
          )}

          {activeScreen === ("profile" as ActiveScreen) && user && (
            <ProfileScreen setActiveScreen={setActiveScreen} />
          )}

          {/* ========================================================= */}

        </div>

        {activeScreen !== "assistant" && (
          <SiteFooter
            t={t}
            onNavigate={(screen) => { setActiveScreen(screen); window.scrollTo({ top: 0 }); }}
          />
        )}

        {showQRScanner && (
          <QRScanner 
            onScanSuccess={async (code) => {
              if (isProcessingQR.current) return;
              isProcessingQR.current = true;
              try {
                // V11: đọc cả QR dạng URL mới (…/scan#t=VID-…) lẫn chuỗi VID-… cũ.
                const token = parseClaimInput(code);
                if (!token) {
                  triggerToast(t.errors.TOKEN_INVALID);
                  return;
                }
                triggerToast(t.toasts.verifyingDoll);
                const outcome = await claimToken(token);
                if (outcome.kind === "ok") {
                  const dollName = currentLanguage === "vi" ? (outcome.doll.nameVi ?? outcome.doll.nameEn) : outcome.doll.nameEn;
                  triggerToast(outcome.alreadyOwned ? t.scan.alreadyOwned : format(t.toasts.dollCollected, { name: dollName }));
                  goToAssistant(outcome.doll.productId);
                } else if (outcome.kind === "login") {
                  setActiveScreen("auth");
                } else {
                  triggerToast(userErrorMessage(outcome.err, t));
                }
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

