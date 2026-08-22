import { Platform } from 'react-native';

// In development (__DEV__), fallback to localhost/LAN IP; in production build/APK, use Render
export const API_BASE_URL = __DEV__
  ? (Platform.OS === 'web' ? 'http://localhost:5000' : 'http://192.168.1.5:5000')
  : 'https://namma-kalugumalai-api.onrender.com';

export interface PostQueryParams {
  search?: string;
  category?: string;
  hasProductsOnly?: boolean;
  maxPrice?: number;
  sortBy?: string;
  page?: number;
  limit?: number;
}

export const ENDPOINTS = {
  // Auth
  SEND_OTP: `${API_BASE_URL}/api/auth/send-otp`,
  VERIFY_OTP: `${API_BASE_URL}/api/auth/verify-otp`,

  // Posts & Feed
  GET_POSTS: (params?: PostQueryParams) => {
    const query = new URLSearchParams();
    if (params?.search) query.append('search', params.search);
    if (params?.category) query.append('category', params.category);
    if (params?.hasProductsOnly) query.append('hasProductsOnly', 'true');
    if (params?.maxPrice) query.append('maxPrice', params.maxPrice.toString());
    if (params?.sortBy) query.append('sortBy', params.sortBy);
    if (params?.page) query.append('page', params.page.toString());
    if (params?.limit) query.append('limit', params.limit.toString());
    const qs = query.toString();
    return `${API_BASE_URL}/api/posts${qs ? `?${qs}` : ''}`;
  },
  GET_POST_BY_ID: (id: string) => `${API_BASE_URL}/api/posts/${id}`,
  CREATE_POST: `${API_BASE_URL}/api/posts`,
  DELETE_POST: (id: string) => `${API_BASE_URL}/api/posts/${id}`,
  LIKE_POST: (id: string) => `${API_BASE_URL}/api/posts/${id}/like`,

  // Categories
  GET_CATEGORIES: `${API_BASE_URL}/api/categories`,

  // Orders & UPI
  CREATE_ORDER: `${API_BASE_URL}/api/orders`,
  GET_ORDERS: (phone?: string) => `${API_BASE_URL}/api/orders${phone ? `?phone=${encodeURIComponent(phone)}` : ''}`,
  UPDATE_ORDER_STATUS: (id: string) => `${API_BASE_URL}/api/orders/${id}/status`,

  // Media
  UPLOAD_MEDIA: `${API_BASE_URL}/api/media/upload`,
};