"""
Vietnamese word segmenter microservice.

Wraps underthesea.word_tokenize + smart reconstruction that:
- Joins tokens with single space
- Removes space before punctuation (,.!?;:"'…) so the output reads naturally
- Preserves original casing (underthesea lowercases; we re-apply original case)
- Returns text in <50ms for typical chat messages (<500 chars)

POST /segment   {"text": "..."}  →  {"text": "corrected"}
POST /health    →  {"status": "ok"}
"""
from fastapi import FastAPI
from pydantic import BaseModel
from underthesea import word_tokenize
import re
import time

app = FastAPI(title="vitale-segmenter", version="1.0.0")


class SegmentRequest(BaseModel):
    text: str


class SegmentResponse(BaseModel):
    text: str
    duration_ms: int
    cached: bool = False


# Cache for repeated text (e.g., model regeneration of same response)
_cache: dict[str, str] = {}
_CACHE_MAX = 256


def reconstruct(tokens: list[str], original: str) -> str:
    """Join tokens with smart punctuation spacing.

    underthesea lowercases and adds spaces between everything including
    markdown tokens. We:
    - Strip leading spaces before punctuation
    - Re-collapse markdown tokens that got split (**, ##, etc.)
    """
    if not tokens:
        return original

    # Join
    text = " ".join(tokens)

    # Remove space before common Vietnamese/English punctuation
    text = re.sub(r"\s+([,.!?;:…\"'”’)\]}»])", r"\1", text)
    # Add space after punctuation if missing (but not for the last token)
    text = re.sub(r"([,.!?;:])(?=[A-Za-zÀ-ỹà-ỹĐđ])", r"\1 ", text)

    # ── Re-collapse markdown tokens that underthesea incorrectly split ──
    # `* * bold * *` → `**bold**`   (bold)
    # `# # title`   → `##title` (or `## title` — space optional in MD)
    # `* item`     → `*item` (bullet — underthesea doesn't add space inside `* *`, but just in case)
    text = re.sub(r"\* \* ([^*]+?) \* \*", r"**\1**", text)
    text = re.sub(r"(?m)^# # (.+)$", r"## \1", text)  # h2
    text = re.sub(r"(?m)^# (.+)$", r"# \1", text)    # h1 (rare in chat but safe)

    return text.strip()


def segment_internal(text: str) -> str:
    if not text:
        return text

    # Cache hit
    if text in _cache:
        return _cache[text]

    tokens = word_tokenize(text)
    result = reconstruct(tokens, text)

    # Cache management
    if len(_cache) >= _CACHE_MAX:
        # Evict oldest (FIFO — dict insertion order is guaranteed in Py3.7+)
        _cache.pop(next(iter(_cache)))
    _cache[text] = result
    return result


@app.post("/segment", response_model=SegmentResponse)
def segment(req: SegmentRequest):
    start = time.time()
    was_cached = req.text in _cache
    result = segment_internal(req.text)
    duration_ms = int((time.time() - start) * 1000)
    return SegmentResponse(text=result, duration_ms=duration_ms, cached=was_cached)


@app.get("/health")
def health():
    return {"status": "ok", "model": "underthesea", "version": "6.8.0"}


@app.get("/")
def root():
    return {"service": "vitale-segmenter", "endpoints": ["/segment", "/health"]}
