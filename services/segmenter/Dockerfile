FROM python:3.11-slim

WORKDIR /app

# Install build deps for underthesea (C++ compiler, etc.)
RUN apt-get update && apt-get install -y --no-install-recommends \
    build-essential \
    && rm -rf /var/lib/apt/lists/*

# Install Python deps
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

# underthesea downloads its model on first use. Pre-download to avoid
# 30s+ cold start on first request.
RUN python -c "from underthesea import word_tokenize; word_tokenize('Xin chào Việt Nam.')"

COPY app.py .

EXPOSE 5001

# Single worker — underthesea is not thread-safe; multiple workers would
# need separate processes anyway. Adequate for our chat workload.
CMD ["uvicorn", "app:app", "--host", "0.0.0.0", "--port", "5001", "--workers", "1"]
