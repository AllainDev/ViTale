// V21: tiện ích tên tỉnh theo ngôn ngữ — bỏ tiền tố "TP." ở bản EN.
export function displayProvinceName(name: string, lang: string): string {
  return lang === 'vi' ? name : name.replace(/^TP\.\s*/, '');
}