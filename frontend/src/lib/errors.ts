/**
 * Lấy `message` từ giá trị bị throw mà KHÔNG cần `catch (err: any)`.
 * Giữ nguyên hành vi cũ `err.message`: đọc được cả Error lẫn object thường có
 * thuộc tính message (một số API client throw object, không phải Error).
 */
export function getErrorMessage(err: unknown): string | undefined {
  if (typeof err === 'object' && err !== null && 'message' in err) {
    const m = (err as { message: unknown }).message;
    return typeof m === 'string' ? m : undefined;
  }
  return undefined;
}
