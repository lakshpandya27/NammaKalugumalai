import { Platform, Linking, Alert } from 'react-native';

const DEV_IP = '10.255.115.141';
const PORT = '5000';

export const API_BASE_URL = Platform.select({
  web: `http://localhost:${PORT}`,
  android: `http://${DEV_IP}:${PORT}`,
  ios: `http://${DEV_IP}:${PORT}`,
  default: `http://${DEV_IP}:${PORT}`,
});

export const MERCHANT_UPI_ID = 'lakshmanapandian777-1@oksbi';
export const MERCHANT_WHATSAPP = '919345867601';

export interface PostQueryParams {
  page?: number;
  limit?: number;
  search?: string;
  category?: string;
}

export const ENDPOINTS = {
  SEND_OTP: `${API_BASE_URL}/api/auth/send-otp`,
  VERIFY_OTP: `${API_BASE_URL}/api/auth/verify-otp`,
  GET_CATEGORIES: `${API_BASE_URL}/api/categories`,
  GET_POSTS: (params?: PostQueryParams) => {
    if (!params) return `${API_BASE_URL}/api/posts`;
    const q = new URLSearchParams();
    if (params.page) q.append('page', params.page.toString());
    if (params.limit) q.append('limit', params.limit.toString());
    if (params.search) q.append('search', params.search);
    if (params.category && params.category !== 'All' && params.category !== 'அனைத்தும்') {
      q.append('category', params.category);
    }
    const qs = q.toString();
    return qs ? `${API_BASE_URL}/api/posts?${qs}` : `${API_BASE_URL}/api/posts`;
  },
  CREATE_POST: `${API_BASE_URL}/api/posts`,
  DELETE_POST: (id: string) => `${API_BASE_URL}/api/posts/${id}`,
  LIKE_POST: (id: string) => `${API_BASE_URL}/api/posts/${id}/like`,
  ADD_COMMENT: (id: string) => `${API_BASE_URL}/api/posts/${id}/comment`,
  CREATE_ORDER: `${API_BASE_URL}/api/orders`,
  GET_ORDERS: (status?: string) => status ? `${API_BASE_URL}/api/orders?status=${status}` : `${API_BASE_URL}/api/orders`,
  UPDATE_ORDER_STATUS: (id: string) => `${API_BASE_URL}/api/orders/${id}/status`,
  MEDIA_URL: (path: string) => {
    if (!path) return 'https://images.unsplash.com/photo-1602810318383-e386cc2a3ccf?w=600';
    if (path.startsWith('http')) return path;
    const clean = path.startsWith('/') ? path : `/${path}`;
    return `${API_BASE_URL}${clean}`;
  }
};