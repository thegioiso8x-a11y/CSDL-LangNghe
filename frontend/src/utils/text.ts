/** Chuẩn hóa text để tìm kiếm không phân biệt hoa/thường và dấu tiếng Việt (kể cả đ/Đ). */
export const normalizeSearchText = (value: string): string =>
  value
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'd')
    .toLowerCase()
    .trim()
