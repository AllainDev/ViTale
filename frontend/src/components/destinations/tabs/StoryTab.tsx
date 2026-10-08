'use client';

import ReactMarkdown from 'react-markdown';
import type { Translations } from '../../../lib/i18n';

interface Props { summary: string | null; story: string | null; t: Translations['journey']['map']['popup'] }

/** V3-12: câu chuyện điểm đến — markdown an toàn (react-markdown bỏ HTML thô mặc định), dòng nhấn Dancing Script. */
export function StoryTab({ summary, story, t }: Props) {
  return (
    <div className="space-y-4">
      {summary && <p className="font-hand text-2xl leading-snug text-hong-sen">{summary}</p>}
      {story
        ? (
          <div className="space-y-3 text-[15px] leading-relaxed text-muc [&_strong]:font-semibold">
            <ReactMarkdown
              skipHtml
              allowedElements={['p', 'strong', 'em', 'ul', 'ol', 'li', 'br']}
              unwrapDisallowed
            >
              {story}
            </ReactMarkdown>
          </div>
        )
        : <p className="text-sm text-nau-go">{t.noStory}</p>}
    </div>
  );
}
