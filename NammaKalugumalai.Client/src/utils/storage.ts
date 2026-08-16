import AsyncStorage from '@react-native-async-storage/async-storage';
import { UserProfileDto } from '../types';

const USER_SESSION_KEY = '@namma_kalugumalai_session_user';

export const saveUserSession = async (user: UserProfileDto): Promise<void> => {
  await AsyncStorage.setItem(USER_SESSION_KEY, JSON.stringify(user));
};

export const getUserSession = async (): Promise<UserProfileDto | null> => {
  const data = await AsyncStorage.getItem(USER_SESSION_KEY);
  return data ? JSON.parse(data) : null;
};

export const clearUserSession = async (): Promise<void> => {
  await AsyncStorage.removeItem(USER_SESSION_KEY);
};
