import * as SecureStore from 'expo-secure-store';
import { Platform } from 'react-native';
import AsyncStorage from '@react-native-async-storage/async-storage';
import { UserProfileDto } from '../types';

const USER_SESSION_KEY = 'namma_kalugumalai_session_user';

export const saveUserSession = async (user: UserProfileDto): Promise<void> => {
  try {
    const jsonValue = JSON.stringify(user);
    if (Platform.OS === 'web') {
      await AsyncStorage.setItem(USER_SESSION_KEY, jsonValue);
    } else {
      await SecureStore.setItemAsync(USER_SESSION_KEY, jsonValue);
    }
  } catch (e) {
    console.warn('Failed to save user session:', e);
  }
};

export const getUserSession = async (): Promise<UserProfileDto | null> => {
  try {
    let data: string | null = null;
    if (Platform.OS === 'web') {
      data = await AsyncStorage.getItem(USER_SESSION_KEY);
    } else {
      data = await SecureStore.getItemAsync(USER_SESSION_KEY);
    }
    return data ? JSON.parse(data) : null;
  } catch (e) {
    console.warn('Failed to read user session:', e);
    return null;
  }
};

export const clearUserSession = async (): Promise<void> => {
  try {
    if (Platform.OS === 'web') {
      await AsyncStorage.removeItem(USER_SESSION_KEY);
    } else {
      await SecureStore.deleteItemAsync(USER_SESSION_KEY);
    }
  } catch (e) {
    console.warn('Failed to clear user session:', e);
  }
};