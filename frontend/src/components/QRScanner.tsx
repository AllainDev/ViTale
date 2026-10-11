import React, { useEffect, useRef, useState } from 'react';
import { X } from 'lucide-react';
import { Html5Qrcode } from 'html5-qrcode';
import { useLanguage } from '../context/LanguageContext';
import { getTranslation } from '../lib/i18n';

interface QRScannerProps {
  onScanSuccess: (code: string) => void;
  onClose: () => void;
}

export default function QRScanner({ onScanSuccess, onClose }: QRScannerProps) {
  const { language } = useLanguage();
  const dict = getTranslation(language);
  const hostRef = useRef<HTMLDivElement>(null);
  const onScanRef = useRef(onScanSuccess);
  useEffect(() => { onScanRef.current = onScanSuccess; }, [onScanSuccess]);
  // Chỉ có một loại lỗi (camera bị chặn) — lưu dạng cờ để câu báo lỗi đổi theo ngôn ngữ.
  const [cameraBlocked, setCameraBlocked] = useState(false);

  // Chạy MỘT lần mỗi lần mở. Trước đây effect phụ thuộc onScanSuccess (hàm inline của Canvas)
  // ⇒ mỗi lần Canvas render lại mở thêm một luồng camera, đóng máy quét vẫn còn luồng cũ chạy.
  // Mỗi lần chạy dùng một div riêng để stop()/clear() của lần trước không xoá video lần sau.
  useEffect(() => {
    const host = hostRef.current;
    if (!host) return;
    const el = document.createElement('div');
    el.id = `qr-reader-${Math.random().toString(36).slice(2)}`;
    el.className = 'h-full w-full';
    host.appendChild(el);

    let active = true;
    const scanner = new Html5Qrcode(el.id);
    const started = scanner
      .start(
        { facingMode: 'environment' },
        { fps: 10, qrbox: { width: 250, height: 250 } },
        (decodedText) => {
          if (!active) return;
          active = false;
          void shutdown();
          onScanRef.current(decodedText);
        },
        () => { /* lỗi quét liên tục — bỏ qua */ },
      )
      .catch((err) => {
        if (active) { console.error('Failed to start QR scanner', err); setCameraBlocked(true); }
      });

    // Tắt hẳn camera: đợi start() xong (kể cả khi đang chờ quyền) rồi stop; dừng luôn mọi track còn sót.
    async function shutdown() {
      await started;
      try { if (scanner.isScanning) await scanner.stop(); } catch { /* đã dừng */ }
      el.querySelectorAll('video').forEach((v) => {
        (v.srcObject as MediaStream | null)?.getTracks().forEach((t) => t.stop());
      });
      try { scanner.clear(); } catch { /* đã dọn */ }
      el.remove();
    }

    return () => { active = false; void shutdown(); };
  }, []);

  return (
    <div className="fixed inset-0 z-[100] flex items-center justify-center bg-black/80 backdrop-blur-sm">
      <div className="relative w-full max-w-sm aspect-[3/4] bg-stone-900 rounded-2xl overflow-hidden border border-stone-700 shadow-2xl flex flex-col">
        {/* Header */}
        <div className="flex items-center justify-between p-4 bg-stone-900/90 z-10">
          <div className="flex items-center gap-2">
            <div className="w-2 h-2 rounded-full bg-emerald-500 animate-pulse" />
            <span className="text-white text-xs font-bold uppercase tracking-widest">{dict.qrScanner.title}</span>
          </div>
          <button 
            onClick={onClose}
            className="p-2 bg-stone-800 hover:bg-stone-700 rounded-full text-stone-300 transition-colors"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Camera Area */}
        <div className="flex-1 relative bg-black flex items-center justify-center overflow-hidden">
          {cameraBlocked ? (
            <div className="text-red-400 p-4 text-center text-sm">{dict.qrScanner.cameraBlocked}</div>
          ) : (
            <div ref={hostRef} className="qr-host w-full h-full" />
          )}

          {/* Scanner Overlay UI */}
          {!cameraBlocked && (
            <div className="absolute inset-0 z-10 flex items-center justify-center pointer-events-none">
              <div className="relative w-64 h-64 border-2 border-emerald-500/50 rounded-xl">
                {/* Corner Markers */}
                <div className="absolute top-0 left-0 w-8 h-8 border-t-4 border-l-4 border-emerald-500 rounded-tl-lg" />
                <div className="absolute top-0 right-0 w-8 h-8 border-t-4 border-r-4 border-emerald-500 rounded-tr-lg" />
                <div className="absolute bottom-0 left-0 w-8 h-8 border-b-4 border-l-4 border-emerald-500 rounded-bl-lg" />
                <div className="absolute bottom-0 right-0 w-8 h-8 border-b-4 border-r-4 border-emerald-500 rounded-br-lg" />
                
                {/* Laser Line */}
                <div className="absolute left-0 right-0 h-0.5 bg-emerald-500 shadow-[0_0_8px_2px_rgba(16,185,129,0.5)] animate-[scan_2s_ease-in-out_infinite]" />
              </div>
            </div>
          )}
        </div>

        {/* Footer */}
        <div className="p-6 bg-stone-900 text-center z-10">
          <p className="text-stone-400 text-xs leading-relaxed">
            {dict.qrScanner.instruction}
          </p>
        </div>
      </div>

      <style dangerouslySetInnerHTML={{__html: `
        @keyframes scan {
          0% { top: 10%; opacity: 0; }
          10% { opacity: 1; }
          90% { opacity: 1; }
          100% { top: 90%; opacity: 0; }
        }
        .qr-host video {
          object-fit: cover !important;
          width: 100% !important;
          height: 100% !important;
        }
        .qr-host [id$="__scan_region"] {
          min-height: 100% !important;
        }
        .qr-host [id$="__dashboard_section_csr"] span, .qr-host [id$="__dashboard_section_csr"] button {
          display: none !important;
        }
        .qr-host [id$="__dashboard_section_swaplink"] {
          display: none !important;
        }
      `}} />
    </div>
  );
}
