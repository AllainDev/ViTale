import { useState } from 'react';
import { adminFetch, adminErrorText, AdminApiError } from '../lib/adminApi';

export function useR2Upload() {
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const uploadFile = async (file: File): Promise<string | null> => {
    setUploading(true);
    setError(null);

    try {
      // 1. Get presigned URL from backend
      const { presignedUrl, publicUrl } = await adminFetch<{ presignedUrl: string; publicUrl: string }>(
        `/admin/upload-presigned-url?fileName=${encodeURIComponent(file.name)}&contentType=${encodeURIComponent(file.type)}`
      );

      // 2. Upload directly to Cloudflare R2 (fetch thường — KHÔNG gửi cookie/header admin sang R2)
      const uploadRes = await fetch(presignedUrl, {
        method: 'PUT',
        body: file,
        headers: {
          'Content-Type': file.type,
        },
      });

      if (!uploadRes.ok) {
        throw new Error('Failed to upload file to R2');
      }

      return publicUrl;
    } catch (err) {
      console.error(err);
      setError(err instanceof AdminApiError ? adminErrorText(err) : (err instanceof Error ? err.message : 'Upload failed'));
      return null;
    } finally {
      setUploading(false);
    }
  };

  return { uploadFile, uploading, error };
}
