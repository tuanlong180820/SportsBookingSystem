// Production: Vercel routes /api/* to the ASP.NET Core service on the same origin.
// Local Docker: set VITE_API_URL=http://localhost:8080/api in docker-compose build args.
const API_BASE = (import.meta.env.VITE_API_URL || "/api").replace(/\/$/, "");

export async function api(path, { token, ...options } = {}) {
  const headers = { ...(options.headers || {}) };
  if (options.body && typeof options.body !== "string") {
    headers["Content-Type"] = "application/json";
    options.body = JSON.stringify(options.body);
  }
  if (token) headers.Authorization = `Bearer ${token}`;

  const response = await fetch(`${API_BASE}${path}`, { ...options, headers });
  const text = await response.text();
  let data = null;
  try { data = text ? JSON.parse(text) : null; } catch { data = text; }

  if (!response.ok) {
    throw new Error(data?.message || data?.title || `Yêu cầu thất bại (${response.status})`);
  }
  return data;
}

export const money = (value) =>
  new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND", maximumFractionDigits: 0 })
    .format(Number(value || 0));

export const dateText = (value) =>
  value ? new Date(`${value}T00:00:00`).toLocaleDateString("vi-VN") : "";

export const courtTypeText = (type) => ({
  Football: "Bóng đá",
  Badminton: "Cầu lông",
  Tennis: "Tennis"
}[type] || type);

export const statusText = (status) => ({
  HELD: "Đang giữ chỗ",
  CONFIRMED: "Đã xác nhận",
  EXPIRED: "Đã hết hạn",
  CANCELLED: "Đã hủy",
  FAILED: "Thất bại"
}[status] || status);
