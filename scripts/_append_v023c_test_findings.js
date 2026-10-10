// scripts/_append_v023c_test_findings.js — log V-23c test results
const fs = require('fs');
const path = require('path');

const entry = `

- **V-23c chatbot test (post-KB V-32.18..V-32.28) — REPRODUCED**: After KB coverage reached 126 food rows (V-32.18..V-32.28), tested chatbot on website. **Result**: Accessory zone endpoints (`/api/v1/chat/accessory/{key}`) work perfectly — V-32.9f char-by-char KB-direct stream returns correct KB content for nonBaTam + aoTuThan keys. **General chat** (`/api/v1/chat/stream`) FAILS — LLM invokes "rule 9" escape valve, claims "KB có vẻ trống / no relevant info in KB section", falls back to general knowledge, and returns WRONG addresses:
  - "Phở Bát Đàn ở đâu?" → LLM said "10 Đường Thanh Bảo" (WRONG — KB has "49 Bát Đàn Hoàn Kiếm")
  - "Bánh cốm Nguyên Ninh" → LLM said "mình không có thông tin cụ thể" (WRONG — KB has "11 Hàng Than Ba Đình" from V-32.23)
  
  **Likely root cause**: KB SearchAsync with MinRank=0.05 returns empty for these queries despite rows existing. Either: (1) Vietnamese text similarity scoring thresholds too strict, (2) SearchAsync tokenization mismatch on compound names, (3) the prompt doesn't surface KB chunks to LLM even when SearchAsync returns hits. The persona's "rule 9 + 9a escape valve" makes LLM give up and use general knowledge when KB section looks empty.

- **V-23c scope**: This is a separate fix round (out of V-32.18..V-32.28 KB plan scope). Likely needs: (a) lower MinRank threshold, (b) audit HanoiKnowledgeService.SearchAsync Vietnamese tokenizer, (c) audit ChatController stream loop around line 418-470 (V-32.13a) to ensure KB chunks are surfaced, (d) tighten persona rules 9+9a to require KB hit or explicit "no info" instead of general knowledge fallback. Recommend a focused V-32.29 round to fix this.

- **KB coverage quality (independent of V-23c)**: All 63 venues have ≥1 real URL source (tier-1 guide.michelin.com / BVHTTDL + 40+ tier-2 Vietnamese food sites). 0 entries with NULL source. 0 entries with FB/IG-only sources. Audit verified per AGENTS.md.

---

`;

const filePath = path.join(__dirname, '..', 'docs', 'v2', 'FINDINGS.md');
const existing = fs.readFileSync(filePath, 'utf8');
fs.writeFileSync(filePath, existing + entry, 'utf8');
console.log(`Appended ${entry.length} chars to FINDINGS.md (total now ${existing.length + entry.length} chars)`);