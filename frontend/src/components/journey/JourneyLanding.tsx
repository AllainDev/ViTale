'use client';

import { useRef } from 'react';
import type { ActiveScreen } from '../../types';
import type { Translations } from '../../lib/i18n';
import { JourneyStage, type JourneyStageHandle } from './JourneyStage';
import { VietnamInkMap } from './VietnamInkMap';
import { DestinationCards, JourneyClosing, JourneyStories } from './JourneySections';
import { useTheme } from '../../context/ThemeContext';

/**
 * Trang chủ ViTale — "VIỆT NAM: hành trình qua thời gian, phong cảnh và văn hoá" (D9, 2026-09-27).
 * 01–08 hero + cuộn hành trình (sân khấu ghim) · 08 bản đồ vẽ tay · 09 thẻ điểm đến ·
 * 10 câu chuyện (nối sang Búp bê / Hộ chiếu / Hướng dẫn viên 3D) · 11 lời mời cuối.
 * Kéo lên dưới header (header trong suốt ở đầu trang chủ).
 */
export function JourneyLanding({ t, onNavigate }: { t: Translations; onNavigate: (s: ActiveScreen) => void }) {
  const stage = useRef<JourneyStageHandle>(null);
  // Đổi sáng/tối ⇒ dựng lại sân khấu (timeline GSAP giữ màu của cảnh lúc tạo).
  const { theme, toggledByUser } = useTheme();
  const night = theme === 'dark';

  return (
    <div className="jn-landing -mt-16 lg:-mt-[72px]">
      <JourneyStage key={night ? 'night' : 'day'} ref={stage} t={t} night={night} keepScroll={toggledByUser} />
      <VietnamInkMap t={t} />
      <DestinationCards t={t} onOpen={(i) => stage.current?.scrollToScene(i)} />
      <JourneyStories
        t={t}
        onGo={(k) => onNavigate(k === 'dolls' ? 'collections' : k === 'passport' ? 'passport' : 'assistant')}
      />
      <JourneyClosing t={t} onGo={() => onNavigate('collections')} />
    </div>
  );
}

export default JourneyLanding;
