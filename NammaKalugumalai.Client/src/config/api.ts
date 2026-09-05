import { Platform } from 'react-native';

const PROD_URL = 'https://namma-kalugumalai-api.onrender.com';
const DEV_URL = 'http://10.243.60.141:5000';

// In Production APK / Release builds, __DEV__ is false -> uses Render PROD_URL
export const API_BASE_URL = __DEV__ ? DEV_URL : PROD_URL;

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
  SEND_OTP: `${API_BASE_URL}/api/auth/send-otp`,
  VERIFY_OTP: `${API_BASE_URL}/api/auth/verify-otp`,
  GET_POSTS: (params?: PostQueryParams) => {
    const query = new URLSearchParams();
    if (params?.search) query.append('search', params.search);
    if (params?.category) query.append('category', params.category);
    if (params?.hasProductsOnly) query.append('hasProductsOnly', 'true');
    if (params?.maxPrice !== undefined && params?.maxPrice !== null) query.append('maxPrice', params.maxPrice.toString());
    if (params?.sortBy) query.append('sortBy', params.sortBy);
    if (params?.page !== undefined && params?.page !== null) query.append('page', params.page.toString());
    if (params?.limit !== undefined && params?.limit !== null) query.append('limit', params.limit.toString());
    const qs = query.toString();
    return `${API_BASE_URL}/api/posts${qs ? `?${qs}` : ''}`;
  },
  GET_POST_BY_ID: (id: string) => `${API_BASE_URL}/api/posts/${id}`,
  CREATE_POST: `${API_BASE_URL}/api/posts`,
  DELETE_POST: (id: string) => `${API_BASE_URL}/api/posts/${id}`,
  LIKE_POST: (id: string) => `${API_BASE_URL}/api/posts/${id}/like`,
  GET_CATEGORIES: `${API_BASE_URL}/api/categories`,
  CREATE_ORDER: `${API_BASE_URL}/api/orders`,
  GET_ORDERS: (phone?: string) => `${API_BASE_URL}/api/orders${phone ? `?phone=${encodeURIComponent(phone)}` : ''}`,
  UPDATE_ORDER_STATUS: (id: string) => `${API_BASE_URL}/api/orders/${id}/status`,
  UPLOAD_MEDIA: `${API_BASE_URL}/api/media/upload`,
};

export const getFullMediaUrl = (path?: string) => {
  if (!path) return '';
  if (path.startsWith('http://') || path.startsWith('https://')) return path;
  return `${API_BASE_URL}${path.startsWith('/') ? '' : '/'}${path}`;
};