import AsyncStorage from '@react-native-async-storage/async-storage';
import { ENDPOINTS } from '../config/api';

const LIKED_KEY = '@nammak_liked_posts';

export const getPersistedLikedPosts = async (): Promise<string[]> => {
  try {
    const raw = await AsyncStorage.getItem(LIKED_KEY);
    return raw ? JSON.parse(raw) : [];
  } catch {
    return [];
  }
};

export const persistPostLike = async (postId: string, currentLikedIds: string[]): Promise<{ updatedIds: string[]; likesCount: number }> => {
  const isLiked = currentLikedIds.includes(postId);
  const res = await fetch(ENDPOINTS.LIKE_POST(postId), { method: 'POST' });
  const data = await res.json();

  let updatedIds: string[];
  if (isLiked) {
    updatedIds = currentLikedIds.filter((id) => id !== postId);
  } else {
    updatedIds = [...currentLikedIds, postId];
  }

  await AsyncStorage.setItem(LIKED_KEY, JSON.stringify(updatedIds));
  return { updatedIds, likesCount: data.likesCount };
};