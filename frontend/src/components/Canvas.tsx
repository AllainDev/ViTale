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
import PremiumScreen, { NANG_TAM_IMAGE } from "./premium/PremiumScreen";
import UnlockCelebration from "./dolls/UnlockCelebration";
import { usePaymentCelebration } from "./premium/usePaymentCelebration";
import { useRouter, useSearchParams } from 'next/navigation';
import { hasPendingClaim, parseClaimInput } from "../lib/pendingClaim";
import { claimToken, goToAssistant } from "./dolls/PendingClaimRunner";
import type { OwnedDoll } from "../lib/api";
import PassportView from './PassportView';
import { SiteHeader } from './site/SiteHeader';
import { SiteFooter } from './site/SiteFooter';
import { RevealObserver } from './site/RevealObserver';
import { JourneyLanding } from './journey/JourneyLanding';
import { JourneyScreen } from './tours/JourneyScreen';
import type { SiteLanguage } from './site/LanguageSwitch';
import { LANG_SCROLL_KEY, pathFor } from '../lib/routes';

import {
  Mail,
  Phone,
  MapPin,
  ArrowRight,
  CheckCircle,
} from "lucide-react";
import QRScanner from "./QRScanner";
import { useAuth } from "../context/AuthContext";
import GoogleLoginButton from "./auth/GoogleLoginButton";
import FacebookLoginButton from "./auth/FacebookLoginButton";
import { CompanionPanel } from "./Chat/CompanionPanel";
import AuthScreen from "./auth/AuthScreen";
import ProfileScreen from "./auth/ProfileScreen";
import { Toast } from "./ui/Toast";
import { clearLocalAccountData } from "@/lib/localAccountData";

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
  const router = useRouter();
  const [toastMessage, setToastMessage] = useState<string | null>(null);
  const { user, logout } = useAuth();
  const [showQRScanner, setShowQRScanner] = useState(false);
  const isProcessingQR = useRef(false);
  const [claimNotice, setClaimNotice] = useState(false);
  // Quét QR trong app mở khoá xong ⇒ hiệu ứng mở khoá (như trang /scan) rồi mới vào Trợ lý.
  const [unlocked, setUnlocked] = useState<{ doll: OwnedDoll; alreadyOwned: boolean } | null>(null);
  const { setLanguage: setChatLanguage, refreshQuota } = useChat();
  // V4-18: đơn đã trả mà chưa chiếu hiệu ứng (khách đóng tab khi đang trả) — màn Premium tự lo phần của nó.
  const { order: unseenOrder, dismiss: dismissUnseen } = usePaymentCelebration(!!user?.isRegistered && activeScreen !== 'premium');

  const triggerToast = (msg: string) => {
    setToastMessage(msg);
    setTimeout(() => setToastMessage(null), 4000);
  };

  // V26: refresh quota chat khi mở màn Trợ lý.
  const { quota: chatQuota } = useChat();
  useEffect(() => {
    if (activeScreen === "assistant") void refreshQuota();
  }, [activeScreen, refreshQuota]);

  // V11: ?reason=claim / mã chờ ⇒ dải thông báo trên form đăng nhập; ?scan=1 ⇒ mở máy quét (nút của /scan).
  // V3-15: theo dõi cả query để link "Quét mã ngay" bấm ngay trên màn Trợ lý cũng mở máy quét.
  const scanParam = useSearchParams()?.get("scan");
  useEffect(() => {
    const params = new URLSearchParams(window.location.search);
    if (activeScreen === "auth") {
      // eslint-disable-next-line react-hooks/set-state-in-effect -- query & localStorage chỉ đọc được sau khi mount
      setClaimNotice(params.get("reason") === "claim" || hasPendingClaim());
    }
    if (activeScreen === "assistant" && params.get("scan") === "1") {
      setShowQRScanner(true);
    }
  }, [activeScreen, scanParam]);

  // Tiêu đề tab theo ngôn ngữ (D10-P09). Trang chi tiết búp bê tự đặt tên nàng — không ghi đè.
  // Màn Búp bê tự đặt tiêu đề (DollsScreen, nhận isActive) ⇒ ở đây chỉ lo các màn còn lại.
  // Hành trình: giữ tiêu đề riêng từng tour/điểm (metadata của trang).
  useDocumentTitle(activeScreen === 'collections' || activeScreen === 'journey' ? null : tr(currentLanguage === 'vi' ? 'vi' : 'en').siteTitle);

  // Scroll to top whenever the active screen changes — trừ khi vừa đổi ngôn ngữ: giữ nguyên chỗ đang xem.
  useEffect(() => {
    let keep: { y: number; t: number } | null = null;
    try {
      keep = JSON.parse(sessionStorage.getItem(LANG_SCROLL_KEY) ?? 'null');
      sessionStorage.removeItem(LANG_SCROLL_KEY);
    } catch { /* chế độ riêng tư */ }
    if (keep && Date.now() - keep.t < 5000) {
      const y = keep.y;
      requestAnimationFrame(() => requestAnimationFrame(() => window.scrollTo({ top: y })));
      return;
    }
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
      /* Trợ lý: cao đúng 100dvh (header + khung chat) — min-h-screen (=100lvh trên điện thoại) dư một khoảng trống cuộn xuống được. */
      className={`w-full ${activeScreen === "assistant" ? "min-h-dvh" : "min-h-screen"} flex flex-col relative`}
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
          // V3-09: xoá dữ liệu cục bộ liên quan tài khoản — máy dùng chung.
          clearLocalAccountData();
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

          {/* Hành trình bốn mùa: /journey, /journey/{tour}, /journey/{tour}/{stop} */}
          {activeScreen === 'journey' && <JourneyScreen />}

          {/* ========================================================= */}
          {/* SCREEN 2: COLLECTIONS PAGE (Màn hình 2)                    */}
          {/* ========================================================= */}
          <div style={{ display: activeScreen === 'collections' ? 'block' : 'none' }}>
            <DollsScreen
              t={t}
              language={currentLanguage}
              isActive={activeScreen === 'collections'}
              onNavigate={(screen, params) => {
                // V3-15: giữ query (vd /contact?type=order&doll=<slug>) để form Liên hệ điền sẵn.
                if (params && Object.keys(params).length) router.push(`${pathFor(currentLanguage, screen as ActiveScreen)}?${new URLSearchParams(params)}`);
                else setActiveScreen(screen as ActiveScreen);
              }}
            />
          </div>

          {/* ========================================================= */}
          {/* SCREEN 3: DIGITAL PASSPORT (Màn hình 4) — requires auth         */}
          {/* ========================================================= */}
          {/* V3-13: khách cũng thấy cuốn hộ chiếu (bìa + trang mẫu + nút đăng nhập) */}
          {activeScreen === "passport" && <PassportView />}

          {/* ========================================================= */}
          {/* SCREEN 4: 3D ASSISTANT CHAT SCREEN (Màn hình 3)            */}
          {/* ========================================================= */}
          {/* V3-08 (E1): Trợ lý mở cho mọi người — khách thấy 3 chip demo + ô nhập khoá; quota/guest đã xử lý bằng GuestDemo + GuestQuotaBanner + GuestLockOverlay. V3-15: bỏ cổng "chưa có búp bê" (icon Bot) — tài khoản thường dùng hết lượt/ngày (CHAT_MEMBER_DAILY_LIMIT, mặc định 5) rồi mới gặp lớp khoá mời quét QR. */}
          {activeScreen === "assistant" && (
            <div className="relative w-full h-[calc(100dvh-57px-env(safe-area-inset-top))] lg:h-[calc(100dvh-65px-env(safe-area-inset-top))] min-h-[480px] overflow-hidden screen-enter">
              {/* Vừa khít phần nhìn thấy dưới header. dvh co giãn theo thanh địa chỉ điện thoại: svh cố định ⇒ thanh địa chỉ thu lại thì dư một khoảng dưới ô nhập. */}

              <CompanionPanel />

            </div>
          )}

          {/* ========================================================= */}
          {/* SCREEN 5: CONTACT PAGE — V14: dùng component ContactScreen */}
          {activeScreen === "contact" && <ContactScreen />}
          {activeScreen === "premium" && <PremiumScreen setActiveScreen={setActiveScreen} />}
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

        {unseenOrder && (
          <UnlockCelebration
            variant="online"
            language={currentLanguage === 'vi' ? 'vi' : 'en'}
            imageUrl={NANG_TAM_IMAGE}
            name="Nàng Tấm"
            premiumUntil={unseenOrder.premiumUntil}
            onClose={dismissUnseen}
            onContinue={() => { dismissUnseen(); setActiveScreen('assistant'); }}
          />
        )}

        {unlocked && (
          <UnlockCelebration
            variant={unlocked.alreadyOwned ? "qr-owned" : "qr"}
            language={currentLanguage === 'vi' ? 'vi' : 'en'}
            imageUrl={unlocked.doll.coverImageUrl}
            name={currentLanguage === "vi" ? (unlocked.doll.nameVi ?? unlocked.doll.nameEn) : unlocked.doll.nameEn}
            onContinue={() => goToAssistant(unlocked.doll.productId)}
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
                  setUnlocked({ doll: outcome.doll, alreadyOwned: outcome.alreadyOwned });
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

